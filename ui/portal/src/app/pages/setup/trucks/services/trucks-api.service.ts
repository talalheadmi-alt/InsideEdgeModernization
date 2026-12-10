import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  TruckCreateRequest,
  TruckDto,
  TruckEmployeeOption,
  TruckHistoryDto,
  TruckListQuery,
  TruckMaintenanceDto,
  TruckMaintenanceSaveRequest,
  TruckOptions,
  TruckUpdateRequest,
} from '../models/trucks.models';

/** HTTP calls of the Trucks screen and its popups. The only place that builds their URLs. */
@Injectable({ providedIn: 'root' })
export class TrucksApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/trucks`;

  /** The list shows its own errors (an invalid search is a 400 with the reason). */
  list(query: TruckListQuery): Observable<PagedResult<TruckDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.searchBy && query.search?.trim()) params = params.set('searchBy', query.searchBy).set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedResult<TruckDto>>(this.url, { params, context: handledErrors() });
  }

  get(truckId: number): Observable<TruckDto> {
    return this.http.get<TruckDto>(`${this.url}/${encodeURIComponent(truckId)}`, { context: handledErrors() });
  }

  create(body: TruckCreateRequest): Observable<TruckDto> {
    return this.http.post<TruckDto>(this.url, body, { context: handledErrors() });
  }

  update(truckId: number, body: TruckUpdateRequest): Observable<TruckDto> {
    return this.http.put<TruckDto>(`${this.url}/${encodeURIComponent(truckId)}`, body, { context: handledErrors() });
  }

  options(): Observable<TruckOptions> {
    return this.http.get<TruckOptions>(`${this.url}/options`);
  }

  history(truckId: number): Observable<TruckHistoryDto[]> {
    return this.http.get<TruckHistoryDto[]>(`${this.url}/${encodeURIComponent(truckId)}/history`, { context: handledErrors() });
  }

  /** Active employees whose last name, first name or id starts with the text (at most 50). */
  employees(search: string): Observable<TruckEmployeeOption[]> {
    const params = search.trim() ? new HttpParams().set('search', search.trim()) : new HttpParams();
    return this.http.get<TruckEmployeeOption[]>(`${this.url}/lookups/employees`, { params, context: handledErrors() });
  }

  /** One employee, active or not. */
  employee(employeeId: number): Observable<TruckEmployeeOption> {
    return this.http.get<TruckEmployeeOption>(`${this.url}/lookups/employees/${encodeURIComponent(employeeId)}`, { context: handledErrors() });
  }

  maintenance(truckId: number): Observable<TruckMaintenanceDto[]> {
    return this.http.get<TruckMaintenanceDto[]>(`${this.url}/${encodeURIComponent(truckId)}/maintenance`, { context: handledErrors() });
  }

  createMaintenance(truckId: number, body: TruckMaintenanceSaveRequest): Observable<TruckMaintenanceDto> {
    return this.http.post<TruckMaintenanceDto>(`${this.url}/${encodeURIComponent(truckId)}/maintenance`, body, { context: handledErrors() });
  }

  /** maintenanceDate is the record's key exactly as read. */
  updateMaintenance(truckId: number, maintenanceDate: string, body: TruckMaintenanceSaveRequest): Observable<TruckMaintenanceDto> {
    return this.http.put<TruckMaintenanceDto>(this.maintenanceUrl(truckId, maintenanceDate), body, { context: handledErrors() });
  }

  deleteMaintenance(truckId: number, maintenanceDate: string, rowVersion: string): Observable<void> {
    return this.http.delete<void>(this.maintenanceUrl(truckId, maintenanceDate), {
      headers: new HttpHeaders({ 'If-Match': rowVersion }),
      context: handledErrors(),
    });
  }

  private maintenanceUrl(truckId: number, maintenanceDate: string): string {
    return `${this.url}/${encodeURIComponent(truckId)}/maintenance/${encodeURIComponent(maintenanceDate)}`;
  }
}
