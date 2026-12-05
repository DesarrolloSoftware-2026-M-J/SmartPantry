import { HttpErrorResponse } from '@angular/common/http';
import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationPipe } from '@abp/ng.core';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { ExternalCallType } from '../proxy/external-calls/external-call-type.enum';
import { MetricsService } from '../proxy/metrics/metrics.service';
import { IntegrationMetricsDto } from '../proxy/metrics/models';
import { MetricsComponent } from './metrics.component';

@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown): string {
    return String(value);
  }
}

const makeMetrics = (overrides: Partial<IntegrationMetricsDto> = {}): IntegrationMetricsDto => ({
  totalCalls: 3,
  errorCalls: 1,
  averageDurationMs: 200,
  byType: [
    { callType: ExternalCallType.Barcode, totalCalls: 2, errorCalls: 1, averageDurationMs: 200 },
    { callType: ExternalCallType.Text, totalCalls: 1, errorCalls: 0, averageDurationMs: 200 },
  ],
  ...overrides,
});

describe('MetricsComponent', () => {
  let fixture: ComponentFixture<MetricsComponent>;
  const service = { getIntegrationMetrics: vi.fn() };

  beforeEach(() => {
    vi.resetAllMocks();
    TestBed.configureTestingModule({
      imports: [MetricsComponent],
      providers: [{ provide: MetricsService, useValue: service }],
    });
    TestBed.overrideComponent(MetricsComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
  });

  function render(): void {
    fixture = TestBed.createComponent(MetricsComponent);
    fixture.detectChanges();
  }

  const html = () => fixture.nativeElement as HTMLElement;

  it('muestra el estado de carga mientras espera', () => {
    service.getIntegrationMetrics.mockReturnValue(new Subject());
    render();

    expect(html().querySelector('.spinner-border')).not.toBeNull();
    expect(html().querySelector('.metrics-empty')).toBeNull();
  });

  it('muestra el error y permite reintentar', () => {
    service.getIntegrationMetrics.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500 })),
    );
    render();
    expect(html().querySelector('.alert-danger')).not.toBeNull();

    service.getIntegrationMetrics.mockReturnValue(of(makeMetrics()));
    (html().querySelector('.alert-danger button') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(html().querySelector('.alert-danger')).toBeNull();
    expect(html().querySelector('.metric-total')).not.toBeNull();
  });

  it('sin llamadas muestra el estado vacío', () => {
    service.getIntegrationMetrics.mockReturnValue(
      of(makeMetrics({ totalCalls: 0, errorCalls: 0, averageDurationMs: null })),
    );
    render();

    expect(html().querySelector('.metrics-empty')).not.toBeNull();
    expect(html().querySelector('.metric-total')).toBeNull();
  });

  it('con datos muestra totales y una fila por tipo', () => {
    service.getIntegrationMetrics.mockReturnValue(of(makeMetrics()));
    render();

    expect(html().querySelector('.metric-total')!.textContent).toContain('3');
    expect(html().querySelector('.metric-errors')!.textContent).toContain('1');
    expect(html().querySelector('.metric-average')!.textContent).toContain('200');
    expect(html().querySelectorAll('.type-row').length).toBe(2);
    expect(html().textContent).toContain('::Metrics:TypeBarcode');
    expect(html().textContent).toContain('::Metrics:TypeText');
  });

  it('un tipo sin llamadas muestra "no disponible" y no un 0 inventado', () => {
    service.getIntegrationMetrics.mockReturnValue(
      of(
        makeMetrics({
          byType: [
            { callType: ExternalCallType.Barcode, totalCalls: 3, errorCalls: 1, averageDurationMs: 200 },
            { callType: ExternalCallType.Text, totalCalls: 0, errorCalls: 0, averageDurationMs: null },
          ],
        }),
      ),
    );
    render();

    const rows = html().querySelectorAll('.type-row');
    expect(rows[1].textContent).toContain('::Metrics:NotAvailable');
  });
});
