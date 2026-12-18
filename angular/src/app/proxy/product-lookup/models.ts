import type { ProductLookupStatus } from './product-lookup-status.enum';
import type { HouseholdAlertDto, PreferenceAlertDto } from '../preference-alerts/models';
import type { PagedResultRequestDto } from '@abp/ng.core';

export interface BarcodeLookupInputDto {
  barcode: string;
}

export interface ProductLookupResultDto {
  status?: ProductLookupStatus;
  barcode?: string;
  name?: string | null;
  brand?: string | null;
  imageUrl?: string | null;
  categories?: string[];
  ingredients?: string[];
  allergens?: string[];
  nutriScore?: string | null;
  nova?: number | null;
  source?: string | null;
  preferenceAlert?: PreferenceAlertDto | null;
  householdAlerts?: HouseholdAlertDto[];
}

export interface ProductSearchInputDto extends PagedResultRequestDto {
  text: string;
}

export interface ProductSearchItemDto {
  barcode?: string;
  name?: string | null;
  brand?: string | null;
  imageUrl?: string | null;
}

export interface ProductSearchResultDto {
  status?: ProductLookupStatus;
  totalCount?: number;
  items?: ProductSearchItemDto[];
}
