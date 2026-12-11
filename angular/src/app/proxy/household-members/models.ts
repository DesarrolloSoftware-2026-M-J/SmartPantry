import type { EntityDto } from '@abp/ng.core';

export interface CreateUpdateHouseholdMemberDto {
  name?: string;
  allergens?: string[] | null;
  ingredients?: string[] | null;
}

export interface HouseholdMemberDto extends EntityDto<string> {
  name?: string;
  allergens?: string[];
  ingredients?: string[];
}
