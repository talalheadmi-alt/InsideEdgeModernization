import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import {
  AddTemplateRequest,
  PagedTechnicians,
  RecurrenceLookup,
  ShiftParameter,
  ShiftParameterRequest,
  ShiftTemplateDetails,
  ShiftTemplateRow,
  ShiftTemplateRowRequest,
  TechnicianListQuery,
  TechnicianSearchResult,
} from '../models/shift-templates.models';

/** HTTP calls of the Shift Template screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ShiftTemplatesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/shift-templates`;

  technicians(query: TechnicianListQuery): Observable<PagedTechnicians> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.employeeId !== undefined) params = params.set('employeeId', query.employeeId);
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    return this.http.get<PagedTechnicians>(`${this.url}/technicians`, { params, context: handledErrors() });
  }

  searchByLastName(lastName: string): Observable<TechnicianSearchResult[]> {
    return this.http.get<TechnicianSearchResult[]>(`${this.url}/technicians/search`, { params: new HttpParams().set('lastName', lastName.trim()), context: handledErrors() });
  }

  details(employeeId: number): Observable<ShiftTemplateDetails> {
    return this.http.get<ShiftTemplateDetails>(`${this.technician(employeeId)}`, { context: handledErrors() });
  }

  createParameter(employeeId: number, body: ShiftParameterRequest): Observable<ShiftParameter> {
    return this.http.post<ShiftParameter>(`${this.technician(employeeId)}/parameter`, body, { context: handledErrors() });
  }

  updateParameter(employeeId: number, body: ShiftParameterRequest): Observable<ShiftParameter> {
    return this.http.put<ShiftParameter>(`${this.technician(employeeId)}/parameter`, body, { context: handledErrors() });
  }

  createTemplate(employeeId: number, body: ShiftTemplateRowRequest): Observable<ShiftTemplateRow> {
    return this.http.post<ShiftTemplateRow>(`${this.technician(employeeId)}/templates`, body, { context: handledErrors() });
  }

  updateTemplate(employeeId: number, templateId: number, body: ShiftTemplateRowRequest): Observable<ShiftTemplateRow> {
    return this.http.put<ShiftTemplateRow>(`${this.technician(employeeId)}/templates/${encodeURIComponent(templateId)}`, body, { context: handledErrors() });
  }

  addTemplate(employeeId: number, body: AddTemplateRequest): Observable<ShiftTemplateDetails> {
    return this.http.post<ShiftTemplateDetails>(`${this.technician(employeeId)}/add-template`, body, { context: handledErrors() });
  }

  recurrences(): Observable<RecurrenceLookup[]> {
    return this.http.get<RecurrenceLookup[]>(`${this.url}/lookups/recurrences`);
  }

  private technician(employeeId: number): string {
    return `${this.url}/technicians/${encodeURIComponent(employeeId)}`;
  }
}
