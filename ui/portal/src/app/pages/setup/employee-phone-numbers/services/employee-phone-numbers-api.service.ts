import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import {
  CarrierLookup,
  EmployeeListQuery,
  EmployeePhone,
  EmployeePhoneRequest,
  EmployeePhones,
  EmployeeSearchResult,
  EmployeeTypeLookup,
  PagedEmployees,
  PhoneTypeLookup,
  RegionLookup,
  UpdateEmployeePhoneRequest,
} from '../models/employee-phone-numbers.models';

/** HTTP calls of the Employee Phone Numbers screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class EmployeePhoneNumbersApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/employee-phone-numbers`;

  employees(query: EmployeeListQuery): Observable<PagedEmployees> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.employeeId !== undefined) params = params.set('employeeId', query.employeeId);
    if (query.employeeType) params = params.set('employeeType', query.employeeType);
    if (query.region !== undefined) params = params.set('region', query.region);
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedEmployees>(this.url, { params, context: handledErrors() });
  }

  searchByLastName(lastName: string): Observable<EmployeeSearchResult[]> {
    return this.http.get<EmployeeSearchResult[]>(`${this.url}/employees/search`, { params: new HttpParams().set('lastName', lastName.trim()), context: handledErrors() });
  }

  phones(employeeId: number): Observable<EmployeePhones> {
    return this.http.get<EmployeePhones>(`${this.url}/${encodeURIComponent(employeeId)}/phones`, { context: handledErrors() });
  }

  create(employeeId: number, body: EmployeePhoneRequest): Observable<EmployeePhone> {
    return this.http.post<EmployeePhone>(`${this.url}/${encodeURIComponent(employeeId)}/phones`, body, { context: handledErrors() });
  }

  update(employeeId: number, phoneId: number, body: UpdateEmployeePhoneRequest): Observable<EmployeePhone> {
    return this.http.put<EmployeePhone>(`${this.url}/${encodeURIComponent(employeeId)}/phones/${encodeURIComponent(phoneId)}`, body, { context: handledErrors() });
  }

  delete(employeeId: number, phoneId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(employeeId)}/phones/${encodeURIComponent(phoneId)}`, { context: handledErrors() });
  }

  employeeTypes(): Observable<EmployeeTypeLookup[]> {
    return this.http.get<EmployeeTypeLookup[]>(`${this.url}/lookups/employee-types`);
  }

  regions(): Observable<RegionLookup[]> {
    return this.http.get<RegionLookup[]>(`${this.url}/lookups/regions`);
  }

  phoneTypes(): Observable<PhoneTypeLookup[]> {
    return this.http.get<PhoneTypeLookup[]>(`${this.url}/lookups/phone-types`);
  }

  carriers(): Observable<CarrierLookup[]> {
    return this.http.get<CarrierLookup[]>(`${this.url}/lookups/carriers`);
  }
}
