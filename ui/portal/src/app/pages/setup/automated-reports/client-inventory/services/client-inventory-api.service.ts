import { HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../../core/http/http-context';
import { ReportClientOption, ReportCodeOption, ReportContractOption, ReportLookupOption, ReportOptions, SerialAttributeOption } from '../../shared/automated-report.shared';
import {
  ClientInventoryListQuery,
  ClientInventoryReportDto,
  ClientInventoryReportRequest,
  ClientInventoryReportUpdateRequest,
} from '../models/client-inventory.models';

/** HTTP calls of the Client Inventory Report screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ClientInventoryApiService extends PagedEntityApiService<{
  dto: ClientInventoryReportDto;
  key: number;
  create: ClientInventoryReportRequest;
  update: ClientInventoryReportUpdateRequest;
  query: ClientInventoryListQuery;
}> {
  constructor() {
    super('automated-reports/client-inventory');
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

  serialAttributes(): Observable<SerialAttributeOption[]> {
    return this.http.get<SerialAttributeOption[]>(`${this.url}/lookups/serial-attributes`);
  }

  reportTypes(): Observable<ReportLookupOption[]> {
    return this.http.get<ReportLookupOption[]>(`${this.url}/lookups/report-types`);
  }

  shortageTypes(): Observable<ReportLookupOption[]> {
    return this.http.get<ReportLookupOption[]>(`${this.url}/lookups/shortage-types`);
  }

  frequencies(): Observable<ReportCodeOption[]> {
    return this.http.get<ReportCodeOption[]>(`${this.url}/lookups/frequencies`);
  }

  formats(): Observable<ReportCodeOption[]> {
    return this.http.get<ReportCodeOption[]>(`${this.url}/lookups/formats`);
  }
}
