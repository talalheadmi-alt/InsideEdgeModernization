import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  VendorCodeOption,
  VendorContactDto,
  VendorContactSaveRequest,
  VendorContactSummary,
  VendorCountryLookup,
  VendorCreateRequest,
  VendorDto,
  VendorEmployeeCandidate,
  VendorEmployeeDto,
  VendorEmployeeMatch,
  VendorListQuery,
  VendorOptions,
  VendorStateLookup,
  VendorUpdateRequest,
} from '../models/vendors.models';

/** HTTP calls of the Vendor screen and its popups. The only place that builds their URLs. */
@Injectable({ providedIn: 'root' })
export class VendorsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/vendors`;

  list(query: VendorListQuery): Observable<PagedResult<VendorDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.vndrId !== undefined) params = params.set('vndrId', query.vndrId);
    else if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedResult<VendorDto>>(this.url, { params });
  }

  get(vndrId: number): Observable<VendorDto> {
    return this.http.get<VendorDto>(`${this.url}/${encodeURIComponent(vndrId)}`, { context: handledErrors() });
  }

  create(body: VendorCreateRequest): Observable<VendorDto> {
    return this.http.post<VendorDto>(this.url, body, { context: handledErrors() });
  }

  update(vndrId: number, body: VendorUpdateRequest): Observable<VendorDto> {
    return this.http.put<VendorDto>(`${this.url}/${encodeURIComponent(vndrId)}`, body, { context: handledErrors() });
  }

  options(): Observable<VendorOptions> {
    return this.http.get<VendorOptions>(`${this.url}/options`);
  }

  vendorTypes(): Observable<VendorCodeOption[]> {
    return this.http.get<VendorCodeOption[]>(`${this.url}/lookups/vendor-types`);
  }

  terms(): Observable<VendorCodeOption[]> {
    return this.http.get<VendorCodeOption[]>(`${this.url}/lookups/terms`);
  }

  countries(): Observable<VendorCountryLookup[]> {
    return this.http.get<VendorCountryLookup[]>(`${this.url}/lookups/countries`);
  }

  states(country: string): Observable<VendorStateLookup[]> {
    return this.http.get<VendorStateLookup[]>(`${this.url}/lookups/states`, { params: new HttpParams().set('country', country) });
  }

  /** Legacy search by Employee ID or by the first letters of an employee's last name. */
  findByEmployee(search: { empId?: number; lastName?: string }): Observable<VendorEmployeeMatch[]> {
    let params = new HttpParams();
    if (search.empId !== undefined) params = params.set('empId', search.empId);
    else if (search.lastName?.trim()) params = params.set('lastName', search.lastName.trim());
    return this.http.get<VendorEmployeeMatch[]>(`${this.url}/lookups/by-employee`, { params, context: handledErrors() });
  }

  employees(vndrId: number): Observable<VendorEmployeeDto[]> {
    return this.http.get<VendorEmployeeDto[]>(`${this.url}/${encodeURIComponent(vndrId)}/employees`, { context: handledErrors() });
  }

  employeeCandidates(): Observable<VendorEmployeeCandidate[]> {
    return this.http.get<VendorEmployeeCandidate[]>(`${this.url}/lookups/employees`);
  }

  addEmployee(vndrId: number, empId: number): Observable<VendorEmployeeDto> {
    return this.http.post<VendorEmployeeDto>(`${this.url}/${encodeURIComponent(vndrId)}/employees`, { empId }, { context: handledErrors() });
  }

  removeEmployee(vndrId: number, empId: number, rowVersion: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(vndrId)}/employees/${encodeURIComponent(empId)}`, {
      headers: new HttpHeaders({ 'If-Match': rowVersion }),
      context: handledErrors(),
    });
  }

  contacts(vndrId: number): Observable<VendorContactSummary[]> {
    return this.http.get<VendorContactSummary[]>(`${this.url}/${encodeURIComponent(vndrId)}/contacts`, { context: handledErrors() });
  }

  contact(vndrId: number, contactId: number): Observable<VendorContactDto> {
    return this.http.get<VendorContactDto>(`${this.url}/${encodeURIComponent(vndrId)}/contacts/${encodeURIComponent(contactId)}`, {
      context: handledErrors(),
    });
  }

  contactTypes(): Observable<VendorCodeOption[]> {
    return this.http.get<VendorCodeOption[]>(`${this.url}/lookups/contact-types`);
  }

  createContact(vndrId: number, body: VendorContactSaveRequest): Observable<VendorContactDto> {
    return this.http.post<VendorContactDto>(`${this.url}/${encodeURIComponent(vndrId)}/contacts`, body, { context: handledErrors() });
  }

  updateContact(vndrId: number, contactId: number, body: VendorContactSaveRequest): Observable<VendorContactDto> {
    return this.http.put<VendorContactDto>(`${this.url}/${encodeURIComponent(vndrId)}/contacts/${encodeURIComponent(contactId)}`, body, {
      context: handledErrors(),
    });
  }

  deleteContact(vndrId: number, contactId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(vndrId)}/contacts/${encodeURIComponent(contactId)}`, {
      context: handledErrors(),
    });
  }
}
