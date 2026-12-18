import type { PreferenceAlertStatus } from './preference-alert-status.enum';

export interface HouseholdAlertDto extends PreferenceAlertDto {
  profileName?: string;
}

export interface PreferenceAlertDto {
  status?: PreferenceAlertStatus;
  matchedAllergens?: string[];
  matchedIngredients?: string[];
  showAlerts?: boolean;
}
