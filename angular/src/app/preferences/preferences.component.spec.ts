import { HttpErrorResponse } from '@angular/common/http';
import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationPipe } from '@abp/ng.core';
import { ToasterService } from '@abp/ng.theme.shared';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { UserPreferenceDto, UserPreferenceService } from '../proxy/user-preferences';
import { PreferencesComponent } from './preferences.component';
import { MAX_ITEMS_PER_LIST } from './preferences.constants';

// Reemplaza al pipe de localización: devuelve la clave tal cual, así no depende del backend.
@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown): string {
    return String(value);
  }
}

const makePreferences = (overrides: Partial<UserPreferenceDto> = {}): UserPreferenceDto => ({
  allergens: [],
  ingredients: [],
  showAlerts: true,
  ...overrides,
});

describe('PreferencesComponent', () => {
  let fixture: ComponentFixture<PreferencesComponent>;
  let component: PreferencesComponent;

  const service = {
    get: vi.fn(),
    update: vi.fn(),
  };
  const toaster = { success: vi.fn(), warn: vi.fn(), error: vi.fn() };

  beforeEach(() => {
    vi.resetAllMocks();

    TestBed.configureTestingModule({
      imports: [PreferencesComponent],
      providers: [
        { provide: UserPreferenceService, useValue: service },
        { provide: ToasterService, useValue: toaster },
      ],
    });
    TestBed.overrideComponent(PreferencesComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
  });

  function render(): void {
    fixture = TestBed.createComponent(PreferencesComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  const html = () => fixture.nativeElement as HTMLElement;

  const buttonByKey = (key: string): HTMLButtonElement | undefined =>
    Array.from(html().querySelectorAll('button')).find(b => b.textContent?.includes(key));

  it('muestra el estado de carga mientras espera al backend', () => {
    service.get.mockReturnValue(new Subject());
    render();

    expect(html().querySelector('.spinner-border')).not.toBeNull();
    expect(html().querySelector('form')).toBeNull();
  });

  it('muestra el error y permite reintentar', () => {
    service.get.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));
    render();

    expect(html().querySelector('.alert-danger')).not.toBeNull();
    expect(html().querySelector('form')).toBeNull();

    service.get.mockReturnValue(of(makePreferences()));
    buttonByKey('::Preferences:Retry')!.click();
    fixture.detectChanges();

    expect(html().querySelector('.alert-danger')).toBeNull();
    expect(html().querySelector('form')).not.toBeNull();
  });

  it('sin preferencias guardadas muestra los valores por defecto', () => {
    service.get.mockReturnValue(of(makePreferences()));
    render();

    const showAlerts = html().querySelector('#showAlerts') as HTMLInputElement;
    expect(showAlerts.checked).toBe(true);
    expect(html().querySelectorAll('input[id^="allergen-"]:checked').length).toBe(0);
    expect(html().textContent).toContain('::Preferences:NoIngredients');
  });

  it('muestra lo que estaba guardado', () => {
    service.get.mockReturnValue(
      of(
        makePreferences({
          allergens: ['en:milk', 'en:gluten'],
          ingredients: ['azúcar'],
          showAlerts: false,
        }),
      ),
    );
    render();

    expect((html().querySelector('#showAlerts') as HTMLInputElement).checked).toBe(false);
    expect(html().querySelectorAll('input[id^="allergen-"]:checked').length).toBe(2);
    expect(html().textContent).toContain('azúcar');
  });

  it('normaliza los ingredientes y no agrega repetidos ni vacíos', () => {
    service.get.mockReturnValue(of(makePreferences()));
    render();

    component.newIngredient.setValue('  Azúcar ');
    component.addIngredient();
    component.newIngredient.setValue('AZÚCAR');
    component.addIngredient();
    component.newIngredient.setValue('   ');
    component.addIngredient();

    expect(component.form.controls.ingredients.value).toEqual(['azúcar']);
  });

  it('no deja agregar más ingredientes que el máximo y avisa', () => {
    const full = Array.from({ length: MAX_ITEMS_PER_LIST }, (_, i) => `item${i}`);
    service.get.mockReturnValue(of(makePreferences({ ingredients: full })));
    render();

    component.newIngredient.setValue('uno más');
    component.addIngredient();
    fixture.detectChanges();

    expect(component.form.controls.ingredients.value.length).toBe(MAX_ITEMS_PER_LIST);
    expect(html().textContent).toContain('::Preferences:TooManyIngredients');
  });

  it('quita un ingrediente', () => {
    service.get.mockReturnValue(of(makePreferences({ ingredients: ['azúcar', 'sal'] })));
    render();

    component.removeIngredient('azúcar');

    expect(component.form.controls.ingredients.value).toEqual(['sal']);
  });

  it('envía los cambios al guardar y avisa que se guardó', () => {
    service.get.mockReturnValue(of(makePreferences()));
    service.update.mockReturnValue(
      of(makePreferences({ allergens: ['en:milk'], ingredients: ['azúcar'], showAlerts: false })),
    );
    render();

    component.toggleAllergen('en:milk', true);
    component.newIngredient.setValue('azúcar');
    component.addIngredient();
    component.form.controls.showAlerts.setValue(false);
    component.save();

    expect(service.update).toHaveBeenCalledWith(
      { allergens: ['en:milk'], ingredients: ['azúcar'], showAlerts: false },
      { skipHandleError: true },
    );
    expect(toaster.success).toHaveBeenCalledWith('::Preferences:Saved');
  });

  it('deshabilita el botón de guardar mientras la petición está en curso', () => {
    const pending = new Subject<UserPreferenceDto>();
    service.get.mockReturnValue(of(makePreferences()));
    service.update.mockReturnValue(pending);
    render();

    component.save();
    fixture.detectChanges();
    expect(buttonByKey('::Preferences:Save')!.disabled).toBe(true);

    pending.next(makePreferences());
    pending.complete();
    fixture.detectChanges();
    expect(buttonByKey('::Preferences:Save')!.disabled).toBe(false);
  });

  it('muestra el mensaje del servidor si rechaza los datos (400) y conserva lo ingresado', () => {
    service.get.mockReturnValue(of(makePreferences()));
    service.update.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { error: { message: 'Cada elemento puede tener como máximo 64 caracteres.' } },
          }),
      ),
    );
    render();

    component.toggleAllergen('en:milk', true);
    component.save();

    expect(toaster.error).toHaveBeenCalledWith(
      'Cada elemento puede tener como máximo 64 caracteres.',
    );
    expect(component.form.controls.allergens.value).toEqual(['en:milk']);
  });

  it('muestra un mensaje genérico si falla el guardado por otro motivo', () => {
    service.get.mockReturnValue(of(makePreferences()));
    service.update.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));
    render();

    component.save();

    expect(toaster.error).toHaveBeenCalledWith('::Preferences:SaveError');
  });

  describe('sugerencias de ingredientes', () => {
    it('el campo de ingrediente está enlazado a la lista de sugerencias', () => {
      service.get.mockReturnValue(of(makePreferences()));
      render();

      const input = html().querySelector('#newIngredient') as HTMLInputElement;
      expect(input.getAttribute('list')).toBe('ingredient-suggestions');
      expect(html().querySelector('datalist#ingredient-suggestions')).not.toBeNull();
    });

    it('ofrece los términos del diccionario en español y en inglés', () => {
      service.get.mockReturnValue(of(makePreferences()));
      render();

      const values = Array.from(
        html().querySelectorAll('#ingredient-suggestions option'),
      ).map(option => (option as HTMLOptionElement).value);

      expect(values.length).toBeGreaterThanOrEqual(100);
      expect(values).toContain('leche');
      expect(values).toContain('milk');
      expect(values).toContain('maní');
      expect(new Set(values).size).toBe(values.length);
    });

    it('el texto libre sigue permitido: se puede agregar algo que no está en las sugerencias', () => {
      service.get.mockReturnValue(of(makePreferences()));
      render();

      component.newIngredient.setValue('Jengibre');
      component.addIngredient();

      expect(component.form.controls.ingredients.value).toEqual(['jengibre']);
    });

    it('un término sugerido se agrega como cualquier otro', () => {
      service.get.mockReturnValue(of(makePreferences()));
      render();

      component.newIngredient.setValue('Maní');
      component.addIngredient();

      expect(component.form.controls.ingredients.value).toEqual(['maní']);
    });
  });
});
