import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LocalizationPipe } from '@abp/ng.core';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { ProductLookupService, ProductLookupStatus } from '../proxy/product-lookup';
import { ProductSearchComponent } from './product-search.component';

// Reemplaza al pipe de localizacion: devuelve la clave tal cual, asi no depende del backend.
@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown, ..._args: unknown[]): string {
    return String(value);
  }
}

const found = (totalCount = 25) => ({
  status: ProductLookupStatus.Found,
  totalCount,
  items: [
    { barcode: '7790001000011', name: 'Arroz largo fino', brand: 'Gallo', imageUrl: null },
    { barcode: '7790002000022', name: null, brand: null, imageUrl: null },
  ],
});

describe('ProductSearchComponent', () => {
  let fixture: ComponentFixture<ProductSearchComponent>;
  let component: ProductSearchComponent;

  const service = { getByText: vi.fn(), getByBarcode: vi.fn() };

  beforeEach(() => {
    vi.resetAllMocks();

    TestBed.configureTestingModule({
      imports: [ProductSearchComponent],
      providers: [provideRouter([]), { provide: ProductLookupService, useValue: service }],
    });
    TestBed.overrideComponent(ProductSearchComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
    fixture = TestBed.createComponent(ProductSearchComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  const html = () => fixture.nativeElement as HTMLElement;
  const text = () => html().textContent ?? '';

  function searchByText(value: string): void {
    component.textForm.controls.text.setValue(value);
    component.searchText();
    fixture.detectChanges();
  }

  it('muestra el estado de carga mientras busca', () => {
    service.getByText.mockReturnValue(new Subject());
    searchByText('arroz');

    expect(html().querySelector('.spinner-border')).not.toBeNull();
  });

  it('busca por nombre y muestra los resultados', () => {
    service.getByText.mockReturnValue(of(found()));
    searchByText('arroz');

    expect(html().querySelectorAll('.list-group-item').length).toBe(2);
    expect(text()).toContain('Arroz largo fino');
    expect(text()).toContain('::ProductSearch:NotAvailable');
    expect(service.getByText).toHaveBeenCalledWith(
      { text: 'arroz', skipCount: 0, maxResultCount: 10 },
      { skipHandleError: true },
    );
  });

  it('no busca si el texto es demasiado corto', () => {
    searchByText('a');

    expect(service.getByText).not.toHaveBeenCalled();
  });

  it('muestra el estado no encontrado', () => {
    service.getByText.mockReturnValue(
      of({ status: ProductLookupStatus.NotFound, totalCount: 0, items: [] }),
    );
    searchByText('zzzzzz');

    expect(html().querySelector('.alert-info')).not.toBeNull();
    expect(html().querySelectorAll('.list-group-item').length).toBe(0);
  });

  it('muestra el aviso de limite de consultas', () => {
    service.getByText.mockReturnValue(
      of({ status: ProductLookupStatus.RateLimited, totalCount: 0, items: [] }),
    );
    searchByText('arroz');

    expect(html().querySelector('.alert-warning')).not.toBeNull();
  });

  it('muestra el error y permite reintentar', () => {
    service.getByText.mockReturnValue(throwError(() => new Error('falla')));
    searchByText('arroz');
    expect(html().querySelector('.alert-danger')).not.toBeNull();

    service.getByText.mockReturnValue(of(found()));
    const retry = Array.from(html().querySelectorAll('button')).find(b =>
      b.textContent?.includes('::ProductSearch:Retry'),
    );
    retry!.click();
    fixture.detectChanges();

    expect(html().querySelector('.alert-danger')).toBeNull();
    expect(html().querySelectorAll('.list-group-item').length).toBe(2);
  });

  it('pide la pagina siguiente con el salto correcto', () => {
    service.getByText.mockReturnValue(of(found(25)));
    searchByText('arroz');
    expect(component.totalPages()).toBe(3);

    component.goToPage(1);
    fixture.detectChanges();

    expect(service.getByText).toHaveBeenLastCalledWith(
      { text: 'arroz', skipCount: 10, maxResultCount: 10 },
      { skipHandleError: true },
    );
  });

  it('busca por codigo de barras y muestra el producto', () => {
    service.getByBarcode.mockReturnValue(
      of({
        status: ProductLookupStatus.Found,
        barcode: '7790895000997',
        name: 'Coca-Cola',
        brand: 'Coca-Cola',
        imageUrl: null,
      }),
    );
    component.setMode('barcode');
    fixture.detectChanges();

    component.barcodeForm.controls.barcode.setValue('7790895000997');
    component.searchBarcode();
    fixture.detectChanges();

    expect(html().querySelector('.card')).not.toBeNull();
    expect(text()).toContain('Coca-Cola');
    expect(service.getByBarcode).toHaveBeenCalledWith(
      { barcode: '7790895000997' },
      { skipHandleError: true },
    );
  });
});
