import { HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../../core/http/http-context';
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
export class ClientReceivingApiService extends PagedEntityApiService<{
  dto: ClientReceivingReportDto;
  key: number;
  create: ClientReceivingReportRequest;
  update: ClientReceivingReportUpdateRequest;
  query: ClientReceivingListQuery;
}> {
  constructor() {
    super('automated-reports/client-receiving');
  }

  /** Legacy Delete button: removes the row. The row version goes in If-Match. */
  delete(recordId: number, rowVersion: string): Observable<void> {
    const headers = new HttpHeaders({ 'If-Match': `"${rowVersion}"` });
    return this.http.delete<void>(this.itemUrl(recordId), { headers, context: handledErrors() });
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
