import type { BarcodeLookupInputDto, ProductLookupResultDto, ProductSearchInputDto, ProductSearchResultDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ProductLookupService {
  private restService = inject(RestService);
  apiName = 'Default';
  

  getByBarcode = (input: BarcodeLookupInputDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ProductLookupResultDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/product-lookup/by-barcode',
      params: { barcode: input.barcode },
    },
    { apiName: this.apiName,...config });
  

  getByText = (input: ProductSearchInputDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ProductSearchResultDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/product-lookup/by-text',
      params: { text: input.text, skipCount: input.skipCount, maxResultCount: input.maxResultCount },
    },
    { apiName: this.apiName,...config });
}