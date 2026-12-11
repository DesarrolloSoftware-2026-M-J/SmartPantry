import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationPipe } from '@abp/ng.core';
import {
  HouseholdAlertDto,
  PreferenceAlertDto,
  PreferenceAlertStatus,
} from '../proxy/preference-alerts';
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

  describe('alertas por integrante del hogar', () => {
    const makeHousehold = (overrides: Partial<HouseholdAlertDto> = {}): HouseholdAlertDto => ({
      profileName: 'Lucas',
      status: PreferenceAlertStatus.Match,
      matchedAllergens: ['en:gluten'],
      matchedIngredients: [],
      showAlerts: true,
      ...overrides,
    });

    function renderHousehold(
      household: HouseholdAlertDto[],
      compact = false,
      alert: PreferenceAlertDto | null = null,
    ): void {
      fixture.componentRef.setInput('alert', alert);
      fixture.componentRef.setInput('householdAlerts', household);
      fixture.componentRef.setInput('compact', compact);
      fixture.detectChanges();
    }

    it('muestra una línea por perfil con coincidencia', () => {
      renderHousehold([
        makeHousehold({ profileName: 'Lucas', matchedAllergens: ['en:gluten'] }),
        makeHousehold({ profileName: 'Ana', matchedAllergens: ['en:milk'] }),
      ]);

      const lines = html().querySelectorAll('.household-alert[data-status="match"] li');
      expect(lines.length).toBe(2);
      expect(lines[0].textContent).toContain('Lucas:');
      expect(lines[0].textContent).toContain('::HouseholdAlert:Contains');
      expect(lines[0].textContent).toContain('::Preferences:Allergen:Gluten');
      expect(lines[1].textContent).toContain('Ana:');
      expect(lines[1].textContent).toContain('::Preferences:Allergen:Milk');
    });

    it('marca solo a quien vigila lo que contiene el producto', () => {
      renderHousehold([
        makeHousehold({ profileName: 'Lucas' }),
        makeHousehold({
          profileName: 'Ana',
          status: PreferenceAlertStatus.NoMatchFound,
          matchedAllergens: [],
        }),
      ]);

      const danger = html().querySelector('.alert-danger.household-alert')!;
      expect(danger.textContent).toContain('Lucas');
      expect(danger.textContent).not.toContain('Ana');

      const noMatch = html().querySelector('.household-alert[data-status="no-match"]')!;
      expect(noMatch.textContent).toContain('Ana:');
      expect(noMatch.textContent).toContain('::PreferenceAlert:NoMatchFound');
    });

    it('avisa "no verificable" por perfil, nunca "sin coincidencias"', () => {
      renderHousehold([
        makeHousehold({
          profileName: 'Lucas',
          status: PreferenceAlertStatus.NotVerifiable,
          matchedAllergens: [],
        }),
      ]);

      const warning = html().querySelector('.alert-warning.household-alert')!;
      expect(warning.textContent).toContain('Lucas:');
      expect(warning.textContent).toContain('::HouseholdAlert:NotVerifiable');
      expect(text()).not.toContain('::PreferenceAlert:NoMatchFound');
    });

    it('no muestra nada de los perfiles si las alertas están desactivadas', () => {
      renderHousehold([makeHousehold({ showAlerts: false })]);

      expect(html().querySelector('.household-alert')).toBeNull();
      expect(text().trim()).toBe('');
    });

    it('sin perfiles y sin alerta no muestra nada', () => {
      renderHousehold([]);

      expect(html().querySelector('.household-alert')).toBeNull();
      expect(html().querySelector('.preference-alert')).toBeNull();
    });

    it('convive con la alerta de "Yo"', () => {
      renderHousehold([makeHousehold()], false, makeAlert());

      expect(html().querySelector('.preference-alert')).not.toBeNull();
      expect(html().querySelector('.household-alert')).not.toBeNull();
    });

    it('muestra los perfiles aunque "Yo" no vigile nada', () => {
      renderHousehold([makeHousehold()], false, null);

      expect(html().querySelector('.preference-alert')).toBeNull();
      expect(html().querySelector('.household-alert[data-status="match"]')).not.toBeNull();
    });

    it('en modo compacto muestra coincidencias y no verificables, sin las líneas sin coincidencia', () => {
      renderHousehold(
        [
          makeHousehold({ profileName: 'Lucas' }),
          makeHousehold({
            profileName: 'Beto',
            status: PreferenceAlertStatus.NotVerifiable,
            matchedAllergens: [],
          }),
          makeHousehold({
            profileName: 'Ana',
            status: PreferenceAlertStatus.NoMatchFound,
            matchedAllergens: [],
          }),
        ],
        true,
      );

      expect(html().querySelector('.alert')).toBeNull();
      expect(html().querySelector('small[data-status="match"]')!.textContent).toContain('Lucas:');
      expect(html().querySelector('.badge.bg-warning')!.textContent).toContain('Beto:');
      expect(text()).not.toContain('Ana');
    });

    it('con la interfaz en español traduce los ingredientes coincidentes del perfil', () => {
      fakeLanguage = 'es';
      renderHousehold([
        makeHousehold({ matchedAllergens: [], matchedIngredients: ['en:added-sugar'] }),
      ]);

      expect(text()).toContain('Azúcar añadido');
      expect(text()).not.toContain('Added sugar');
    });
  });
});
