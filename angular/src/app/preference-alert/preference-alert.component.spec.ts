import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationPipe } from '@abp/ng.core';
import { PreferenceAlertDto, PreferenceAlertStatus } from '../proxy/preference-alerts';
import { PreferenceAlertComponent } from './preference-alert.component';

// En la app real el idioma lo da el texto PreferenceAlert:IngredientLanguage ("es" o "en").
let fakeLanguage = 'en';

// Devuelve la clave tal cual (así no depende del backend), salvo la del idioma de ingredientes.
@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown, ..._args: unknown[]): string {
    return value === '::PreferenceAlert:IngredientLanguage' ? fakeLanguage : String(value);
  }
}

const makeAlert = (overrides: Partial<PreferenceAlertDto> = {}): PreferenceAlertDto => ({
  status: PreferenceAlertStatus.Match,
  matchedAllergens: ['en:milk'],
  matchedIngredients: [],
  showAlerts: true,
  ...overrides,
});

describe('PreferenceAlertComponent', () => {
  let fixture: ComponentFixture<PreferenceAlertComponent>;

  beforeEach(() => {
    fakeLanguage = 'en';
    TestBed.configureTestingModule({ imports: [PreferenceAlertComponent] });
    TestBed.overrideComponent(PreferenceAlertComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
    fixture = TestBed.createComponent(PreferenceAlertComponent);
  });

  function render(alert: PreferenceAlertDto | null, compact = false): void {
    fixture.componentRef.setInput('alert', alert);
    fixture.componentRef.setInput('compact', compact);
    fixture.detectChanges();
  }

  const html = () => fixture.nativeElement as HTMLElement;
  const text = () => html().textContent ?? '';

  it('muestra una alerta roja con lo que coincide', () => {
    render(makeAlert({ matchedIngredients: ['en:skimmed-milk-powder'] }));

    expect(html().querySelector('.alert-danger')).not.toBeNull();
    expect(text()).toContain('::PreferenceAlert:Match');
    expect(text()).toContain('::Preferences:Allergen:Milk');
    expect(text()).toContain('Skimmed milk powder');
  });

  it('muestra "no verificable" cuando faltan datos, nunca "sin coincidencias"', () => {
    render(makeAlert({ status: PreferenceAlertStatus.NotVerifiable, matchedAllergens: [] }));

    expect(html().querySelector('.alert-warning')).not.toBeNull();
    expect(text()).toContain('::PreferenceAlert:NotVerifiable');
    expect(text()).not.toContain('::PreferenceAlert:NoMatchFound');
  });

  it('muestra el texto discreto cuando no hay coincidencias', () => {
    render(makeAlert({ status: PreferenceAlertStatus.NoMatchFound, matchedAllergens: [] }));

    expect(html().querySelector('.alert')).toBeNull();
    expect(text()).toContain('::PreferenceAlert:NoMatchFound');
  });

  it('no muestra nada si las alertas están desactivadas', () => {
    render(makeAlert({ showAlerts: false }));

    expect(html().querySelector('.preference-alert')).toBeNull();
    expect(text().trim()).toBe('');
  });

  it('no muestra nada si no hay alerta', () => {
    render(null);

    expect(html().querySelector('.preference-alert')).toBeNull();
  });

  it('en modo compacto usa insignias en vez de alertas', () => {
    render(makeAlert(), true);
    expect(html().querySelector('.alert')).toBeNull();
    expect(html().querySelector('.badge.bg-danger.preference-alert')).not.toBeNull();

    render(makeAlert({ status: PreferenceAlertStatus.NotVerifiable, matchedAllergens: [] }), true);
    expect(html().querySelector('.badge.bg-warning.preference-alert')).not.toBeNull();
  });

  describe('ingredientes coincidentes según el idioma', () => {
    const sugar = () =>
      makeAlert({ matchedAllergens: [], matchedIngredients: ['en:sugar', 'en:added-sugar'] });

    it('con la interfaz en español los muestra en español', () => {
      fakeLanguage = 'es';
      render(sugar());

      expect(text()).toContain('Azúcar añadido');
      expect(text()).toContain('Azúcar');
      expect(text()).not.toContain('Added sugar');
    });

    it('con la interfaz en inglés los deja como antes', () => {
      fakeLanguage = 'en';
      render(sugar());

      expect(text()).toContain('Added sugar');
      expect(text()).not.toContain('Azúcar');
    });

    it('en español, lo que no está en el diccionario se muestra como antes', () => {
      fakeLanguage = 'es';
      render(makeAlert({ matchedAllergens: [], matchedIngredients: ['en:hazelnut-paste'] }));

      expect(text()).toContain('Hazelnut paste');
    });

    it('en español traduce las etiquetas compuestas que sí están en el diccionario', () => {
      fakeLanguage = 'es';
      render(makeAlert({ matchedAllergens: [], matchedIngredients: ['en:skimmed-milk-powder'] }));

      expect(text()).toContain('Leche en polvo');
      expect(text()).not.toContain('Skimmed milk powder');
    });

    it('también traduce en el modo compacto', () => {
      fakeLanguage = 'es';
      render(makeAlert({ matchedAllergens: [], matchedIngredients: ['en:sugar'] }), true);

      expect(text()).toContain('Azúcar');
    });

    it('ingredientLabel traduce solo en español y respeta la etiqueta desconocida', () => {
      render(makeAlert());
      const component = fixture.componentInstance;

      expect(component.ingredientLabel('en:milk', 'es')).toBe('Leche');
      expect(component.ingredientLabel('en:milk', 'en')).toBe('Milk');
      expect(component.ingredientLabel('en:ginger', 'es')).toBe('Ginger');
    });
  });
});
