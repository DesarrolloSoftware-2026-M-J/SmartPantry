import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, RouterLink, convertToParamMap } from '@angular/router';
import { LocalizationPipe } from '@abp/ng.core';
import { ToasterService } from '@abp/ng.theme.shared';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import {
  ProductLookupResultDto,
  ProductLookupService,
  ProductLookupStatus,
} from '../proxy/product-lookup';
import { ProductSaveService } from '../proxy/product-save';
import { ProductDetailComponent } from './product-detail.component';
import { PreferenceAlertComponent } from '../preference-alert/preference-alert.component';
import { PreferenceAlertStatus } from '../proxy/preference-alerts';

// Reemplaza al pipe de localizacion: devuelve la clave tal cual, asi no depende del backend.
@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown, ..._args: unknown[]): string {
    return String(value);
  }
}

const makeProduct = (overrides: Partial<ProductLookupResultDto> = {}): ProductLookupResultDto => ({
  status: ProductLookupStatus.Found,
  barcode: '3017620422003',
  name: 'Nutella',
  brand: 'Ferrero',
  imageUrl: 'https://example.com/n.jpg',
  categories: ['en:spreads'],
  ingredients: ['en:sugar', 'en:palm-oil'],
  allergens: ['en:milk', 'en:nuts'],
  nutriScore: 'E',
  nova: 4,
  source: 'OpenFoodFacts',
  ...overrides,
});

describe('ProductDetailComponent', () => {
  let fixture: ComponentFixture<ProductDetailComponent>;

  const service = { getByBarcode: vi.fn() };
  const saveService = { saveAndAddToPantry: vi.fn() };
  const toaster = { success: vi.fn(), warn: vi.fn(), error: vi.fn() };

  beforeEach(() => {
    vi.resetAllMocks();
  });
  describe('advertencias por preferencias', () => {
    it('muestra siempre el aviso de que no es consejo médico', () => {
      service.getByBarcode.mockReturnValue(of(makeProduct()));
      render('3017620422003');

      expect(text()).toContain('::PreferenceAlert:Disclaimer');
    });

    it('muestra la alerta cuando el producto contiene algo vigilado', () => {
      service.getByBarcode.mockReturnValue(
        of(
          makeProduct({
            preferenceAlert: {
              status: PreferenceAlertStatus.Match,
              matchedAllergens: ['en:milk'],
              matchedIngredients: [],
              showAlerts: true,
            },
          }),
        ),
      );
      render('3017620422003');

      expect(html().querySelector('.alert-danger.preference-alert')).not.toBeNull();
    });

    it('muestra "no verificable" si faltan datos', () => {
      service.getByBarcode.mockReturnValue(
        of(
          makeProduct({
            ingredients: [],
            allergens: [],
            preferenceAlert: {
              status: PreferenceAlertStatus.NotVerifiable,
              matchedAllergens: [],
              matchedIngredients: [],
              showAlerts: true,
            },
          }),
        ),
      );
      render('3017620422003');

      expect(text()).toContain('::PreferenceAlert:NotVerifiable');
    });

    it('con las alertas desactivadas no muestra la alerta pero sí el aviso', () => {
      service.getByBarcode.mockReturnValue(
        of(
          makeProduct({
            preferenceAlert: {
              status: PreferenceAlertStatus.Match,
              matchedAllergens: ['en:milk'],
              matchedIngredients: [],
              showAlerts: false,
            },
          }),
        ),
      );
      render('3017620422003');

      expect(html().querySelector('.preference-alert')).toBeNull();
      expect(text()).toContain('::PreferenceAlert:Disclaimer');
    });
  });

  function render(barcode: string): void {
    TestBed.configureTestingModule({
      imports: [ProductDetailComponent],
      providers: [
        { provide: ProductLookupService, useValue: service },
        { provide: ProductSaveService, useValue: saveService },
        { provide: ToasterService, useValue: toaster },
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ barcode }) } },
        },
      ],
    });
    TestBed.overrideComponent(ProductDetailComponent, {
      remove: { imports: [LocalizationPipe, RouterLink] },
      add: { imports: [FakeLocalizationPipe] },
    });
    TestBed.overrideComponent(PreferenceAlertComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
    fixture = TestBed.createComponent(ProductDetailComponent);
    fixture.detectChanges();
  }

  const html = () => fixture.nativeElement as HTMLElement;
  const text = () => html().textContent ?? '';

  it('muestra el estado de carga mientras espera al backend', () => {
    service.getByBarcode.mockReturnValue(new Subject());
    render('3017620422003');

    expect(html().querySelector('.spinner-border')).not.toBeNull();
  });

  it('muestra todos los datos del producto y su origen', () => {
    service.getByBarcode.mockReturnValue(of(makeProduct()));
    render('3017620422003');

    expect(text()).toContain('Nutella');
    expect(text()).toContain('Ferrero');
    expect(text()).toContain('::Preferences:Allergen:Milk');
    expect(text()).toContain('::ProductDetail:SourceOpenFoodFacts');
    expect(html().querySelectorAll('.badge.bg-warning').length).toBe(2);
    expect(service.getByBarcode).toHaveBeenCalledWith(
      { barcode: '3017620422003' },
      { skipHandleError: true },
    );
  });

  it('dice explicitamente cada dato que no viene', () => {
    service.getByBarcode.mockReturnValue(
      of(
        makeProduct({
          brand: null,
          categories: [],
          ingredients: [],
          allergens: [],
          nutriScore: null,
          nova: null,
        }),
      ),
    );
    render('3017620422003');

    const missing = text().split('::ProductDetail:NotAvailable').length - 1;
    expect(missing).toBeGreaterThanOrEqual(6);
    expect(html().querySelectorAll('.badge.bg-warning').length).toBe(0);
  });

  it('muestra el estado no encontrado', () => {
    service.getByBarcode.mockReturnValue(
      of({ status: ProductLookupStatus.NotFound, barcode: '0000000000000' }),
    );
    render('0000000000000');

    expect(html().querySelector('.alert-info')).not.toBeNull();
  });

  it('no consulta al backend si el codigo no es valido', () => {
    render('abc');

    expect(service.getByBarcode).not.toHaveBeenCalled();
    expect(html().querySelector('.alert-info')).not.toBeNull();
  });

  it('muestra el error y permite reintentar', () => {
    service.getByBarcode.mockReturnValue(throwError(() => new Error('falla')));
    render('3017620422003');
    expect(html().querySelector('.alert-danger')).not.toBeNull();

    service.getByBarcode.mockReturnValue(of(makeProduct()));
    const retry = Array.from(html().querySelectorAll('button')).find(b =>
      b.textContent?.includes('::ProductDetail:Retry'),
    );
    retry!.click();
    fixture.detectChanges();

    expect(html().querySelector('.alert-danger')).toBeNull();
    expect(text()).toContain('Nutella');
  });

  describe('guardar y agregar a la despensa', () => {
    const openSaveForm = () => {
      const button = Array.from(html().querySelectorAll('button')).find(b =>
        b.textContent?.includes('::ProductSave:Submit'),
      );
      button!.click();
      fixture.detectChanges();
    };

    it('muestra el boton solo cuando el producto existe', () => {
      service.getByBarcode.mockReturnValue(
        of({ status: ProductLookupStatus.NotFound, barcode: '0000000000000' }),
      );
      render('0000000000000');

      expect(text()).not.toContain('::ProductSave:Submit');
    });

    it('guarda con los datos del formulario y avisa', () => {
      service.getByBarcode.mockReturnValue(of(makeProduct()));
      saveService.saveAndAddToPantry.mockReturnValue(of({}));
      render('3017620422003');
      openSaveForm();

      fixture.componentInstance.saveForm.setValue({
        quantity: 2,
        unit: ' litros ',
        expirationDate: '2026-12-31',
      });
      fixture.componentInstance.saveAndAdd();
      fixture.detectChanges();

      expect(saveService.saveAndAddToPantry).toHaveBeenCalledWith(
        { barcode: '3017620422003', quantity: 2, unit: 'litros', expirationDate: '2026-12-31' },
        { skipHandleError: true },
      );
      expect(toaster.success).toHaveBeenCalledWith('::ProductSave:Saved');
      expect(html().querySelector('.alert-success')).not.toBeNull();
    });

    it('manda solo el codigo cuando los campos opcionales estan vacios', () => {
      service.getByBarcode.mockReturnValue(of(makeProduct()));
      saveService.saveAndAddToPantry.mockReturnValue(of({}));
      render('3017620422003');
      openSaveForm();

      fixture.componentInstance.saveAndAdd();

      expect(saveService.saveAndAddToPantry).toHaveBeenCalledWith(
        {
          barcode: '3017620422003',
          quantity: undefined,
          unit: undefined,
          expirationDate: undefined,
        },
        { skipHandleError: true },
      );
    });

    it('no envia si la cantidad es cero o negativa', () => {
      service.getByBarcode.mockReturnValue(of(makeProduct()));
      render('3017620422003');
      openSaveForm();

      fixture.componentInstance.saveForm.patchValue({ quantity: 0 });
      fixture.componentInstance.saveAndAdd();
      fixture.componentInstance.saveForm.patchValue({ quantity: -1 });
      fixture.componentInstance.saveAndAdd();
      fixture.detectChanges();

      expect(saveService.saveAndAddToPantry).not.toHaveBeenCalled();
      expect(text()).toContain('::ProductSave:QuantityInvalid');
    });

    it('muestra el mensaje del servidor si el guardado falla', () => {
      service.getByBarcode.mockReturnValue(of(makeProduct()));
      saveService.saveAndAddToPantry.mockReturnValue(
        throwError(() => ({
          status: 403,
          error: { error: { message: 'No encontramos ese producto en el catálogo.' } },
        })),
      );
      render('3017620422003');
      openSaveForm();

      fixture.componentInstance.saveAndAdd();
      fixture.detectChanges();

      expect(html().querySelector('.alert-danger')?.textContent).toContain(
        'No encontramos ese producto en el catálogo.',
      );
      expect(toaster.success).not.toHaveBeenCalled();
    });
  });
});
