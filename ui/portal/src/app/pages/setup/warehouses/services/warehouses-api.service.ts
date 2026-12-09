import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  CountryLookup,
  EmployeeLookup,
  ParentWarehouseLookup,
  StateLookup,
  SubWarehouseDto,
  WarehouseCreateRequest,
  WarehouseDto,
  WarehouseListQuery,
  WarehouseUpdateRequest,
} from '../models/warehouses.models';

/** HTTP calls of the Warehouse screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class WarehousesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/warehouses`;

  list(query: WarehouseListQuery): Observable<PagedResult<WarehouseDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedResult<WarehouseDto>>(this.url, { params });
  }

  get(whseId: number): Observable<WarehouseDto> {
    return this.http.get<WarehouseDto>(`${this.url}/${encodeURIComponent(whseId)}`, { context: handledErrors() });
  }

  create(body: WarehouseCreateRequest): Observable<WarehouseDto> {
    return this.http.post<WarehouseDto>(this.url, body, { context: handledErrors() });
  }

  update(whseId: number, body: WarehouseUpdateRequest): Observable<WarehouseDto> {
    return this.http.put<WarehouseDto>(`${this.url}/${encodeURIComponent(whseId)}`, body, { context: handledErrors() });
  }

  subWarehouses(whseId: number): Observable<SubWarehouseDto[]> {
    return this.http.get<SubWarehouseDto[]>(`${this.url}/${encodeURIComponent(whseId)}/sub-warehouses`);
  }

  parentWarehouses(): Observable<ParentWarehouseLookup[]> {
    return this.http.get<ParentWarehouseLookup[]>(`${this.url}/lookups/parent-warehouses`);
  }

  employees(): Observable<EmployeeLookup[]> {
    return this.http.get<EmployeeLookup[]>(`${this.url}/lookups/employees`);
  }

  countries(): Observable<CountryLookup[]> {
    return this.http.get<CountryLookup[]>(`${this.url}/lookups/countries`);
  }

  states(country: string): Observable<StateLookup[]> {
    return this.http.get<StateLookup[]>(`${this.url}/lookups/states`, { params: new HttpParams().set('country', country) });
  }
}
