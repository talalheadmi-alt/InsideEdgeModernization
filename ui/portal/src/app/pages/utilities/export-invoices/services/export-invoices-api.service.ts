import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { ExportInvoicesRequest, UtilityMessage } from '../models/export-invoices.models';

/** HTTP calls of the Export Invoices screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ExportInvoicesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/utilities/export-invoices`;

  /** Runs usp_util_gl_export_gl_data and usp_util_gl_export_notifications. */
  export(body: ExportInvoicesRequest): Observable<UtilityMessage> {
    return this.http.post<UtilityMessage>(this.url, body, { context: handledErrors() });
  }
}
