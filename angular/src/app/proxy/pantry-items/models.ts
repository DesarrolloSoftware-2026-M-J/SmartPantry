import type { EntityDto, PagedAndSortedResultRequestDto } from '@abp/ng.core';
import type { PantryItemStatus } from './pantry-item-status.enum';
import type { PreferenceAlertDto } from '../preference-alerts/models';

export interface CreatePantryItemDto {
  productId: string;
  expirationDate?: string | null;
  quantity?: number | null;
  unit?: string | null;
}

export interface GetPantryItemListDto extends PagedAndSortedResultRequestDto {
  status?: PantryItemStatus | null;
}

export interface PantryItemDto extends EntityDto<string> {
  ownerId?: string;
  productId?: string;
  productName?: string;
  productBrand?: string | null;
  status?: PantryItemStatus;
  expirationDate?: string | null;
  quantity?: number | null;
  unit?: string | null;
  daysUntilExpiration?: number | null;
  isExpiringSoon?: boolean;
  note?: string | null;
  preferenceAlert?: PreferenceAlertDto | null;
}

export interface SetPantryItemNoteDto {
  note?: string | null;
}

export interface UpdatePantryItemDto {
  expirationDate?: string | null;
  quantity?: number | null;
  unit?: string | null;
}
