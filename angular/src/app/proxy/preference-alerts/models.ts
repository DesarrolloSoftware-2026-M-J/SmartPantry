import type { PreferenceAlertStatus } from './preference-alert-status.enum';

export interface PreferenceAlertDto {
  status?: PreferenceAlertStatus;
  matchedAllergens?: string[];
  matchedIngredients?: string[];
  showAlerts?: boolean;
}
