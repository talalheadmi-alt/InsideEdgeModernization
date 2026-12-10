import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import {
  AssignUnassignedRequest,
  AssignZipCodesRequest,
  AssignedZipCode,
  EraseZipCodesRequest,
  GridQuery,
  Paged,
  ReassignZipCodesRequest,
  SearchZipCodesRequest,
  StateOption,
  TechnicianOption,
  UnassignedQuery,
  UnassignedZipCode,
  ZipAssignmentOptions,
  ZipAssignmentSaveResult,
  ZipCodeCandidate,
  ZipCountry,
} from '../models/zip-code-assignment.models';

/** HTTP calls of the Zip Code Assignment screen and its Unassigned Zip popup. The only place that builds their URLs. */
@Injectable({ providedIn: 'root' })
export class ZipCodeAssignmentApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/zip-code-assignment`;

  options(): Observable<ZipAssignmentOptions> {
    return this.http.get<ZipAssignmentOptions>(`${this.url}/options`, { context: handledErrors() });
  }

  states(country: ZipCountry): Observable<StateOption[]> {
    return this.http.get<StateOption[]>(`${this.url}/lookups/states`, { params: new HttpParams().set('country', country), context: handledErrors() });
  }

  areaCodes(country: ZipCountry, state: string): Observable<string[]> {
    return this.http.get<string[]>(`${this.url}/lookups/area-codes`, { params: new HttpParams().set('country', country).set('state', state), context: handledErrors() });
  }

  counties(state: string): Observable<string[]> {
    return this.http.get<string[]>(`${this.url}/lookups/counties`, { params: new HttpParams().set('state', state), context: handledErrors() });
  }

  cities(country: ZipCountry, state: string): Observable<string[]> {
    return this.http.get<string[]>(`${this.url}/lookups/cities`, { params: new HttpParams().set('country', country).set('state', state), context: handledErrors() });
  }

  technicians(search: string): Observable<TechnicianOption[]> {
    return this.http.get<TechnicianOption[]>(`${this.url}/technicians`, { params: new HttpParams().set('search', search.trim()), context: handledErrors() });
  }

  technician(employeeId: number): Observable<TechnicianOption> {
    return this.http.get<TechnicianOption>(`${this.url}/technicians/${encodeURIComponent(employeeId)}`, { context: handledErrors() });
  }

  assigned(employeeId: number, country: ZipCountry, query: GridQuery): Observable<Paged<AssignedZipCode>> {
    let params = new HttpParams().set('country', country).set('page', query.page).set('pageSize', query.pageSize);
    if (query.sort) params = params.set('sort', query.sort);
    if (query.descending) params = params.set('descending', true);
    return this.http.get<Paged<AssignedZipCode>>(`${this.url}/technicians/${encodeURIComponent(employeeId)}/zip-codes`, { params, context: handledErrors() });
  }

  search(body: SearchZipCodesRequest): Observable<Paged<ZipCodeCandidate>> {
    return this.http.post<Paged<ZipCodeCandidate>>(`${this.url}/zip-codes/search`, body, { context: handledErrors() });
  }

  assign(employeeId: number, body: AssignZipCodesRequest): Observable<ZipAssignmentSaveResult> {
    return this.http.post<ZipAssignmentSaveResult>(`${this.url}/technicians/${encodeURIComponent(employeeId)}/zip-codes/assign`, body, { context: handledErrors() });
  }

  reassign(employeeId: number, body: ReassignZipCodesRequest): Observable<ZipAssignmentSaveResult> {
    return this.http.post<ZipAssignmentSaveResult>(`${this.url}/technicians/${encodeURIComponent(employeeId)}/zip-codes/reassign`, body, { context: handledErrors() });
  }

  erase(employeeId: number, body: EraseZipCodesRequest): Observable<ZipAssignmentSaveResult> {
    return this.http.post<ZipAssignmentSaveResult>(`${this.url}/technicians/${encodeURIComponent(employeeId)}/zip-codes/erase`, body, { context: handledErrors() });
  }

  unassigned(query: UnassignedQuery): Observable<Paged<UnassignedZipCode>> {
    let params = new HttpParams().set('country', query.country).set('page', query.page).set('pageSize', query.pageSize);
    if (query.column && query.column !== 'all') {
      params = params.set('column', query.column);
      if (query.operator) params = params.set('operator', query.operator);
      if (query.value !== undefined) params = params.set('value', query.value);
    }
    return this.http.get<Paged<UnassignedZipCode>>(`${this.url}/unassigned`, { params, context: handledErrors() });
  }

  assignUnassigned(body: AssignUnassignedRequest): Observable<ZipAssignmentSaveResult> {
    return this.http.post<ZipAssignmentSaveResult>(`${this.url}/unassigned/assign`, body, { context: handledErrors() });
  }
}
