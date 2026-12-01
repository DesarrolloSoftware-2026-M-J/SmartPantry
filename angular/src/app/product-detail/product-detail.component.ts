import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { LocalizationPipe } from '@abp/ng.core';
import { finalize } from 'rxjs';
import { ALLERGEN_OPTIONS } from '../preferences/preferences.constants';
import {
  ProductLookupResultDto,
  ProductLookupService,
  ProductLookupStatus,
} from '../proxy/product-lookup';

@Component({
  selector: 'app-product-detail',
  standalone: true,
  imports: [LocalizationPipe, RouterLink],
  templateUrl: './product-detail.component.html',
  styleUrl: './product-detail.component.scss',
})
export class ProductDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly lookupService = inject(ProductLookupService);

  readonly Status = ProductLookupStatus;

  barcode = '';
  loading = signal(true);
  status = signal<ProductLookupStatus | null>(null);
  product = signal<ProductLookupResultDto | null>(null);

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

  // Alérgenos conocidos: se muestran con el texto localizado de las preferencias.
  allergenLabelKey(tag: string): string | undefined {
    return ALLERGEN_OPTIONS.find(option => option.value === tag)?.labelKey;
  }

  // "en:palm-oil" se muestra como "Palm oil".
  humanize(tag: string): string {
    const text = tag.replace(/^[a-z]{2,3}:/, '').replace(/-/g, ' ').trim();
    return text.charAt(0).toUpperCase() + text.slice(1);
  }
}
