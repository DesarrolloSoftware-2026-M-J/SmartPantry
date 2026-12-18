import type { ExternalCallType } from '../external-calls/external-call-type.enum';

export interface ExternalCallMetricsDto {
  totalCalls?: number;
  errorCalls?: number;
  averageDurationMs?: number | null;
}

export interface ExternalCallTypeMetricsDto extends ExternalCallMetricsDto {
  callType?: ExternalCallType;
}

export interface IntegrationMetricsDto extends ExternalCallMetricsDto {
  byType?: ExternalCallTypeMetricsDto[];
}
