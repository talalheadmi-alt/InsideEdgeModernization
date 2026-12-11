import { HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../core/http/http-context';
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
export class TrucksApiService extends PagedEntityApiService<{
  dto: TruckDto;
  key: number;
  create: TruckCreateRequest;
  update: TruckUpdateRequest;
  query: TruckListQuery;
}> {
  /** The list shows its own errors (an invalid search is a 400 with the reason). */
  protected override readonly listHandlesErrors = true;

  constructor() {
    super('trucks');
  }

  /** The search is sent only with the column it searches. */
  protected override listParams(query: TruckListQuery): HttpParams {
    const params = super.listParams({ ...query, search: undefined });
    return query.searchBy && query.search?.trim() ? params.set('searchBy', query.searchBy).set('search', query.search.trim()) : params;
  }

  options(): Observable<TruckOptions> {
    return this.http.get<TruckOptions>(`${this.url}/options`);
  }

  history(truckId: number): Observable<TruckHistoryDto[]> {
    return this.http.get<TruckHistoryDto[]>(`${this.itemUrl(truckId)}/history`, { context: handledErrors() });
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
    return this.http.get<TruckMaintenanceDto[]>(`${this.itemUrl(truckId)}/maintenance`, { context: handledErrors() });
  }

  createMaintenance(truckId: number, body: TruckMaintenanceSaveRequest): Observable<TruckMaintenanceDto> {
    return this.http.post<TruckMaintenanceDto>(`${this.itemUrl(truckId)}/maintenance`, body, { context: handledErrors() });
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
    return `${this.itemUrl(truckId)}/maintenance/${encodeURIComponent(maintenanceDate)}`;
  }
}
