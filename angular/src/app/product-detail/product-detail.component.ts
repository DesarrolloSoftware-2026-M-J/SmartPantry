import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { LocalizationPipe } from '@abp/ng.core';
import { ToasterService } from '@abp/ng.theme.shared';
import { finalize } from 'rxjs';
import { ALLERGEN_OPTIONS } from '../preferences/preferences.constants';
import { ProductSaveService } from '../proxy/product-save';
import {
  ProductLookupResultDto,
  ProductLookupService,
  ProductLookupStatus,
} from '../proxy/product-lookup';
import { PreferenceAlertComponent } from '../preference-alert/preference-alert.component';

@Component({
  selector: 'app-product-detail',
  standalone: true,
  imports: [LocalizationPipe, RouterLink, ReactiveFormsModule, PreferenceAlertComponent],
  templateUrl: './product-detail.component.html',
  styleUrl: './product-detail.component.scss',
})
export class ProductDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly lookupService = inject(ProductLookupService);
  private readonly productSaveService = inject(ProductSaveService);
  private readonly toaster = inject(ToasterService);
  private readonly fb = inject(FormBuilder);

  readonly Status = ProductLookupStatus;

  barcode = '';
  loading = signal(true);
  status = signal<ProductLookupStatus | null>(null);
  product = signal<ProductLookupResultDto | null>(null);

  showSaveForm = signal(false);
  saving = signal(false);
  saved = signal(false);
  saveError = signal<string | null>(null);

  saveForm = this.fb.group({
    quantity: this.fb.control<number | null>(null, [Validators.min(0.001)]),
    unit: this.fb.control<string>('', [Validators.maxLength(32)]),
    expirationDate: this.fb.control<string | null>(null),
  });

  ngOnInit(): void {
    this.barcode = this.route.snapshot.paramMap.get('barcode') ?? '';
    this.load();
  }

  load(): void {
    // Misma regla que la API: 8 a 14 dígitos. Si no cumple, no hace falta consultar.
    if (!/^\d{8,14}$/.test(this.barcode)) {
      this.product.set(null);
      this.status.set(ProductLookupStatus.NotFound);
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.lookupService
      .getByBarcode({ barcode: this.barcode }, { skipHandleError: true })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: result => {
          this.product.set(result);
          this.status.set(result.status ?? null);
        },
        error: () => {
          this.product.set(null);
          this.status.set(ProductLookupStatus.ServiceUnavailable);
        },
      });
  }

  openSaveForm(): void {
    this.saved.set(false);
    this.saveError.set(null);
    this.saveForm.reset({ quantity: null, unit: '', expirationDate: null });
    this.showSaveForm.set(true);
  }

  cancelSave(): void {
    this.showSaveForm.set(false);
  }

  saveAndAdd(): void {
    if (this.saving()) {
      return;
    }
    if (this.saveForm.invalid) {
      this.saveForm.markAllAsTouched();
      return;
    }

    const value = this.saveForm.getRawValue();
    this.saving.set(true);
    this.saveError.set(null);

    this.productSaveService
      .saveAndAddToPantry(
        {
          barcode: this.barcode,
          quantity: value.quantity ?? undefined,
          unit: value.unit?.trim() || undefined,
          expirationDate: value.expirationDate || undefined,
        },
        { skipHandleError: true },
      )
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toaster.success('::ProductSave:Saved');
          this.saved.set(true);
          this.showSaveForm.set(false);
        },
        error: (err: HttpErrorResponse) => this.onSaveError(err),
      });
  }

  private onSaveError(err: HttpErrorResponse): void {
    const apiError = err?.error?.error;
    const details = (apiError?.validationErrors ?? [])
      .map((e: { message: string }) => e.message)
      .join(' ');
    this.saveError.set(details || apiError?.message || '');
  }

  allergenLabelKey(tag: string): string | undefined {
    return ALLERGEN_OPTIONS.find(option => option.value === tag)?.labelKey;
  }

  // "en:palm-oil" se muestra como "Palm oil".
  humanize(tag: string): string {
    const text = tag.replace(/^[a-z]{2,3}:/, '').replace(/-/g, ' ').trim();
    return text.charAt(0).toUpperCase() + text.slice(1);
  }
}
