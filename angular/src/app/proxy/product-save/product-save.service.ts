import type { SaveAndAddProductInputDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';
import type { PantryItemDto } from '../pantry-items/models';

@Injectable({
  providedIn: 'root',
})
export class ProductSaveService {
  private restService = inject(RestService);
  apiName = 'Default';
  

  saveAndAddToPantry = (input: SaveAndAddProductInputDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, PantryItemDto>({
      method: 'POST',
      headers: { Accept: 'application/json' },
      url: '/api/app/product-save/save-and-add-to-pantry',
      body: input,
    },
    { apiName: this.apiName,...config });
}