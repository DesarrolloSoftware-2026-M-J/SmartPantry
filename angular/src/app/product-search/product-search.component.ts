import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { LocalizationPipe } from '@abp/ng.core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import {
  ProductLookupResultDto,
  ProductLookupService,
  ProductLookupStatus,
  ProductSearchItemDto,
} from '../proxy/product-lookup';

type SearchMode = 'text' | 'barcode';

@Component({
  selector: 'app-product-search',
  standalone: true,
  imports: [LocalizationPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './product-search.component.html',
  styleUrl: './product-search.component.scss',
})
export class ProductSearchComponent {
  private readonly lookupService = inject(ProductLookupService);
  private readonly fb = inject(FormBuilder);

  readonly Status = ProductLookupStatus;
  readonly pageSize = 10;

  mode = signal<SearchMode>('text');
  loading = signal(false);
  status = signal<ProductLookupStatus | null>(null); // null = todavía no se buscó nada
  items = signal<ProductSearchItemDto[]>([]);
  totalCount = signal(0);
  page = signal(0);
  barcodeResult = signal<ProductLookupResultDto | null>(null);

  private lastText = '';
  private lastBarcode = '';

  textForm = this.fb.group({
    text: this.fb.control<string>('', [
      Validators.required,
      Validators.minLength(2),
      Validators.maxLength(100),
    ]),
  });

  barcodeForm = this.fb.group({
    barcode: this.fb.control<string>('', [Validators.required, Validators.pattern(/^\d{8,14}$/)]),
  });

  totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize)));

  setMode(mode: SearchMode): void {
    this.mode.set(mode);
    this.status.set(null);
    this.items.set([]);
    this.totalCount.set(0);
    this.page.set(0);
    this.barcodeResult.set(null);
  }

  searchText(): void {
    const text = (this.textForm.controls.text.value ?? '').trim();
    if (this.textForm.invalid || text.length < 2) {
      this.textForm.markAllAsTouched();
      return;
    }
    this.lastText = text;
    this.page.set(0);
    this.loadPage();
  }

  goToPage(page: number): void {
    this.page.set(page);
    this.loadPage();
  }

  searchBarcode(): void {
    if (this.barcodeForm.invalid) {
      this.barcodeForm.markAllAsTouched();
      return;
    }
    this.lastBarcode = (this.barcodeForm.controls.barcode.value ?? '').trim();
    this.loadBarcode();
  }

  retry(): void {
    if (this.mode() === 'text') {
      this.loadPage();
    } else {
      this.loadBarcode();
    }
  }

  private loadPage(): void {
    this.loading.set(true);
    this.lookupService
      .getByText(
        {
          text: this.lastText,
          skipCount: this.page() * this.pageSize,
          maxResultCount: this.pageSize,
        },
        { skipHandleError: true },
      )
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: result => {
          this.status.set(result.status ?? null);
          this.items.set(result.items ?? []);
          this.totalCount.set(result.totalCount ?? 0);
        },
        error: () => {
          this.items.set([]);
          this.totalCount.set(0);
          this.status.set(ProductLookupStatus.ServiceUnavailable);
        },
      });
  }

  private loadBarcode(): void {
    this.loading.set(true);
    this.lookupService
      .getByBarcode({ barcode: this.lastBarcode }, { skipHandleError: true })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: result => {
          this.barcodeResult.set(result);
          this.status.set(result.status ?? null);
        },
        error: () => {
          this.barcodeResult.set(null);
          this.status.set(ProductLookupStatus.ServiceUnavailable);
        },
      });
  }
}
