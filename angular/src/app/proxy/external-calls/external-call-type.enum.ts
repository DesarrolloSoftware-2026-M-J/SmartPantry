import { mapEnumToOptions } from '@abp/ng.core';

export enum ExternalCallType {
  Barcode = 1,
  Text = 2,
}

export const externalCallTypeOptions = mapEnumToOptions(ExternalCallType);
