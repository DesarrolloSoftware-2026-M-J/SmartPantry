import type { CreateUpdateHouseholdMemberDto, HouseholdMemberDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import type { ListResultDto } from '@abp/ng.core';
import { Injectable, inject } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class HouseholdMemberService {
  private restService = inject(RestService);
  apiName = 'Default';
  

  create = (input: CreateUpdateHouseholdMemberDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, HouseholdMemberDto>({
      method: 'POST',
      headers: { Accept: 'application/json' },
      url: '/api/app/household-member',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: `/api/app/household-member/${id}`,
    },
    { apiName: this.apiName,...config });
  

  get = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, HouseholdMemberDto>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: `/api/app/household-member/${id}`,
    },
    { apiName: this.apiName,...config });
  

  getList = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ListResultDto<HouseholdMemberDto>>({
      method: 'GET',
      headers: { Accept: 'application/json' },
      url: '/api/app/household-member',
    },
    { apiName: this.apiName,...config });
  

  update = (id: string, input: CreateUpdateHouseholdMemberDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, HouseholdMemberDto>({
      method: 'PUT',
      headers: { Accept: 'application/json' },
      url: `/api/app/household-member/${id}`,
      body: input,
    },
    { apiName: this.apiName,...config });
}