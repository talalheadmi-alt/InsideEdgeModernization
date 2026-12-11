import { HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../core/http/http-context';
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
export class VendorsApiService extends PagedEntityApiService<{
  dto: VendorDto;
  key: number;
  create: VendorCreateRequest;
  update: VendorUpdateRequest;
  query: VendorListQuery;
}> {
  constructor() {
    super('vendors');
  }

  /** An exact Vendor ID replaces the text search. */
  protected override listParams(query: VendorListQuery): HttpParams {
    if (query.vndrId === undefined) return super.listParams(query);
    return super.listParams({ ...query, search: undefined }).set('vndrId', query.vndrId);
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
    return this.http.get<VendorEmployeeDto[]>(`${this.itemUrl(vndrId)}/employees`, { context: handledErrors() });
  }

  employeeCandidates(): Observable<VendorEmployeeCandidate[]> {
    return this.http.get<VendorEmployeeCandidate[]>(`${this.url}/lookups/employees`);
  }

  addEmployee(vndrId: number, empId: number): Observable<VendorEmployeeDto> {
    return this.http.post<VendorEmployeeDto>(`${this.itemUrl(vndrId)}/employees`, { empId }, { context: handledErrors() });
  }

  removeEmployee(vndrId: number, empId: number, rowVersion: string): Observable<void> {
    return this.http.delete<void>(`${this.itemUrl(vndrId)}/employees/${encodeURIComponent(empId)}`, {
      headers: new HttpHeaders({ 'If-Match': rowVersion }),
      context: handledErrors(),
    });
  }

  contacts(vndrId: number): Observable<VendorContactSummary[]> {
    return this.http.get<VendorContactSummary[]>(`${this.itemUrl(vndrId)}/contacts`, { context: handledErrors() });
  }

  contact(vndrId: number, contactId: number): Observable<VendorContactDto> {
    return this.http.get<VendorContactDto>(`${this.itemUrl(vndrId)}/contacts/${encodeURIComponent(contactId)}`, {
      context: handledErrors(),
    });
  }

  contactTypes(): Observable<VendorCodeOption[]> {
    return this.http.get<VendorCodeOption[]>(`${this.url}/lookups/contact-types`);
  }

  createContact(vndrId: number, body: VendorContactSaveRequest): Observable<VendorContactDto> {
    return this.http.post<VendorContactDto>(`${this.itemUrl(vndrId)}/contacts`, body, { context: handledErrors() });
  }

  updateContact(vndrId: number, contactId: number, body: VendorContactSaveRequest): Observable<VendorContactDto> {
    return this.http.put<VendorContactDto>(`${this.itemUrl(vndrId)}/contacts/${encodeURIComponent(contactId)}`, body, {
      context: handledErrors(),
    });
  }

  deleteContact(vndrId: number, contactId: number): Observable<void> {
    return this.http.delete<void>(`${this.itemUrl(vndrId)}/contacts/${encodeURIComponent(contactId)}`, {
      context: handledErrors(),
    });
  }
}
