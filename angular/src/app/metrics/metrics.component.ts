import { Component, OnInit, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { LocalizationPipe } from '@abp/ng.core';
import { finalize } from 'rxjs';
import { ExternalCallType } from '../proxy/external-calls/external-call-type.enum';
import { ExternalCallTypeMetricsDto, IntegrationMetricsDto } from '../proxy/metrics/models';
import { MetricsService } from '../proxy/metrics/metrics.service';

@Component({
  selector: 'app-metrics',
  standalone: true,
  imports: [LocalizationPipe, DecimalPipe],
  templateUrl: './metrics.component.html',
})
export class MetricsComponent implements OnInit {
  private readonly metricsService = inject(MetricsService);

  loading = signal(true);
  error = signal(false);
  metrics = signal<IntegrationMetricsDto | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.metricsService
      .getIntegrationMetrics({ skipHandleError: true })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: result => this.metrics.set(result),
        error: () => this.error.set(true),
      });
  }

  isEmpty(): boolean {
    return (this.metrics()?.totalCalls ?? 0) === 0;
  }

  typeLabelKey(row: ExternalCallTypeMetricsDto): string {
    return row.callType === ExternalCallType.Barcode
      ? '::Metrics:TypeBarcode'
      : '::Metrics:TypeText';
  }
}
