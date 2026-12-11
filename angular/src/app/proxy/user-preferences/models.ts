
export interface UpdateUserPreferenceDto {
  allergens?: string[] | null;
  ingredients?: string[] | null;
  showAlerts?: boolean;
}

export interface UserPreferenceDto {
  allergens?: string[];
  ingredients?: string[];
  showAlerts?: boolean;
}
