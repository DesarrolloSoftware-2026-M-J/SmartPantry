import { mapEnumToOptions } from '@abp/ng.core';

export enum PreferenceAlertStatus {
  Match = 1,
  NotVerifiable = 2,
  NoMatchFound = 3,
}

export const preferenceAlertStatusOptions = mapEnumToOptions(PreferenceAlertStatus);
