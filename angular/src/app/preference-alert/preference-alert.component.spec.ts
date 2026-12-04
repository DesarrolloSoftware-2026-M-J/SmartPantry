import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationPipe } from '@abp/ng.core';
import { PreferenceAlertDto, PreferenceAlertStatus } from '../proxy/preference-alerts';
import { PreferenceAlertComponent } from './preference-alert.component';

// Devuelve la clave tal cual, así no depende del backend.
@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown, ..._args: unknown[]): string {
    return String(value);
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
});
