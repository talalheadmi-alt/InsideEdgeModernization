import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../../core/config/api.config';
import { handledErrors } from '../../../../../core/http/http-context';
import { PagedResult } from '../../../../../core/setup/setup.models';
import { ReportClientOption, ReportCodeOption, ReportContractOption, ReportLookupOption, ReportOptions, SerialAttributeOption } from '../../shared/automated-report.shared';
import {
  ClientReceivingListQuery,
  ClientReceivingReportDto,
  ClientReceivingReportRequest,
  ClientReceivingReportUpdateRequest,
  ReportSubclientOption,
} from '../models/client-receiving.models';

/** HTTP calls of the Client Receiving Report screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ClientReceivingApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/automated-reports/client-receiving`;

  list(query: ClientReceivingListQuery): Observable<PagedResult<ClientReceivingReportDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedResult<ClientReceivingReportDto>>(this.url, { params });
  }

  get(recordId: number): Observable<ClientReceivingReportDto> {
    return this.http.get<ClientReceivingReportDto>(`${this.url}/${encodeURIComponent(recordId)}`, { context: handledErrors() });
  }

  create(body: ClientReceivingReportRequest): Observable<ClientReceivingReportDto> {
    return this.http.post<ClientReceivingReportDto>(this.url, body, { context: handledErrors() });
  }

  update(recordId: number, body: ClientReceivingReportUpdateRequest): Observable<ClientReceivingReportDto> {
    return this.http.put<ClientReceivingReportDto>(`${this.url}/${encodeURIComponent(recordId)}`, body, { context: handledErrors() });
  }

  /** Legacy Delete button: removes the row. The row version goes in If-Match. */
  delete(recordId: number, rowVersion: string): Observable<void> {
    const headers = new HttpHeaders({ 'If-Match': `"${rowVersion}"` });
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(recordId)}`, { headers, context: handledErrors() });
  }

  options(): Observable<ReportOptions> {
    return this.http.get<ReportOptions>(`${this.url}/lookups/options`);
  }

  clients(): Observable<ReportClientOption[]> {
    return this.http.get<ReportClientOption[]>(`${this.url}/lookups/clients`);
  }

  contracts(clientId: number): Observable<ReportContractOption[]> {
    return this.http.get<ReportContractOption[]>(`${this.url}/lookups/contracts`, { params: new HttpParams().set('clientId', clientId) });
  }

  subclients(clientId: number): Observable<ReportSubclientOption[]> {
    return this.http.get<ReportSubclientOption[]>(`${this.url}/lookups/subclients`, { params: new HttpParams().set('clientId', clientId) });
  }

  serialAttributes(): Observable<SerialAttributeOption[]> {
    return this.http.get<SerialAttributeOption[]>(`${this.url}/lookups/serial-attributes`);
  }

  reportTypes(): Observable<ReportLookupOption[]> {
    return this.http.get<ReportLookupOption[]>(`${this.url}/lookups/report-types`);
  }

  frequencies(): Observable<ReportCodeOption[]> {
    return this.http.get<ReportCodeOption[]>(`${this.url}/lookups/frequencies`);
  }

  formats(): Observable<ReportCodeOption[]> {
    return this.http.get<ReportCodeOption[]>(`${this.url}/lookups/formats`);
  }
}
