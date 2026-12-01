import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, RouterLink, convertToParamMap } from '@angular/router';
import { LocalizationPipe } from '@abp/ng.core';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import {
  ProductLookupResultDto,
  ProductLookupService,
  ProductLookupStatus,
} from '../proxy/product-lookup';
import { ProductDetailComponent } from './product-detail.component';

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

  beforeEach(() => {
    vi.resetAllMocks();
  });

  function render(barcode: string): void {
    TestBed.configureTestingModule({
      imports: [ProductDetailComponent],
      providers: [
        { provide: ProductLookupService, useValue: service },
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
});
