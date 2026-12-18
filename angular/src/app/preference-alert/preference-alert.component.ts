import { Component, computed, input } from '@angular/core';
import { LocalizationPipe } from '@abp/ng.core';
import { ALLERGEN_OPTIONS } from '../preferences/preferences.constants';
import { toSpanishIngredient } from '../preferences/ingredient-dictionary';
import {
  HouseholdAlertDto,
  PreferenceAlertDto,
  PreferenceAlertStatus,
} from '../proxy/preference-alerts';

@Component({
  selector: 'app-preference-alert',
  standalone: true,
  imports: [LocalizationPipe],
  templateUrl: './preference-alert.component.html',
})
export class PreferenceAlertComponent {
  alert = input<PreferenceAlertDto | null | undefined>(null);
  // Versión compacta (una insignia) para las filas de "Mi despensa".
  compact = input(false);
  // Alertas por integrante del hogar (una línea por perfil). Vacío si no hay perfiles.
  householdAlerts = input<HouseholdAlertDto[] | null | undefined>([]);

  private readonly visibleHousehold = computed(() =>
    (this.householdAlerts() ?? []).filter(a => a.showAlerts),
  );
  householdMatches = computed(() =>
    this.visibleHousehold().filter(a => a.status === PreferenceAlertStatus.Match),
  );
  householdNotVerifiable = computed(() =>
    this.visibleHousehold().filter(a => a.status === PreferenceAlertStatus.NotVerifiable),
  );
  householdNoMatch = computed(() =>
    this.visibleHousehold().filter(a => a.status === PreferenceAlertStatus.NoMatchFound),
  );

  readonly Status = PreferenceAlertStatus;

  allergenLabelKey(tag: string): string | undefined {
    return ALLERGEN_OPTIONS.find(option => option.value === tag)?.labelKey;
  }

  // "en:skimmed-milk-powder" se muestra como "Skimmed milk powder".
  humanize(tag: string): string {
    const text = tag.replace(/^[a-z]{2,3}:/, '').replace(/-/g, ' ').trim();
    return text.charAt(0).toUpperCase() + text.slice(1);
  }

  // Con la interfaz en español, "en:added-sugar" se muestra como "Azúcar añadido".
  // Lo que no está en el diccionario (o en otro idioma) se muestra como antes.
  ingredientLabel(tag: string, language: string): string {
    if (language === 'es') {
      const spanish = toSpanishIngredient(tag);
      if (spanish) {
        return spanish.charAt(0).toUpperCase() + spanish.slice(1);
      }
    }
    return this.humanize(tag);
  }
}
