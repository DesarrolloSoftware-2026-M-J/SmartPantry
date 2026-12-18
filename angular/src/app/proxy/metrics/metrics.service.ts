import type { IntegrationMetricsDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class MetricsService {
  private restService = inject(RestService);
  apiName = 'Default';
  

  getIntegrationMetrics = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, IntegrationMetricsDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/metrics/integration-metrics',
    },
    { apiName: this.apiName,...config });
}