// Deben coincidir con UserPreferenceConsts del backend (Domain.Shared).
export const MAX_ITEM_LENGTH = 64;
export const MAX_ITEMS_PER_LIST = 50;

export interface AllergenOption {
  value: string;
  labelKey: string;
}

// PROVISORIO: lista fija de alérgenos con las etiquetas de Open Food Facts.
// Hay que acordarla con Juli (issue 2) y verificarla contra una respuesta real.
export const ALLERGEN_OPTIONS: AllergenOption[] = [
  { value: 'en:gluten', labelKey: '::Preferences:Allergen:Gluten' },
  { value: 'en:milk', labelKey: '::Preferences:Allergen:Milk' },
  { value: 'en:eggs', labelKey: '::Preferences:Allergen:Eggs' },
  { value: 'en:nuts', labelKey: '::Preferences:Allergen:Nuts' },
  { value: 'en:peanuts', labelKey: '::Preferences:Allergen:Peanuts' },
  { value: 'en:soybeans', labelKey: '::Preferences:Allergen:Soy' },
  { value: 'en:fish', labelKey: '::Preferences:Allergen:Fish' },
  { value: 'en:crustaceans', labelKey: '::Preferences:Allergen:Crustaceans' },
  { value: 'en:molluscs', labelKey: '::Preferences:Allergen:Molluscs' },
  { value: 'en:celery', labelKey: '::Preferences:Allergen:Celery' },
  { value: 'en:mustard', labelKey: '::Preferences:Allergen:Mustard' },
  { value: 'en:sesame-seeds', labelKey: '::Preferences:Allergen:Sesame' },
  { value: 'en:sulphur-dioxide-and-sulphites', labelKey: '::Preferences:Allergen:Sulphites' },
  { value: 'en:lupin', labelKey: '::Preferences:Allergen:Lupin' },
];
