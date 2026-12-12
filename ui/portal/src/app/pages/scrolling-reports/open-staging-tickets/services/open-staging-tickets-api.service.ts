import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { backgroundRequest, handledErrors } from '../../../../core/http/http-context';
import { ScrollingReportOptions, ScrollingReportRows } from '../../shared/scrolling-report.models';
import { OpenStagingTicket } from '../models/open-staging-tickets.models';

/** HTTP calls of the Open Staging Tickets screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class OpenStagingTicketsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/scrolling-reports/open-staging-tickets`;

  options(): Observable<ScrollingReportOptions> {
    return this.http.get<ScrollingReportOptions>(`${this.url}/options`, { context: handledErrors() });
  }

  /** An automatic refresh runs in the background (no loading bar). */
  get(warehouseId: number, automatic = false): Observable<ScrollingReportRows<OpenStagingTicket>> {
    const context = automatic ? backgroundRequest(handledErrors()) : handledErrors();
    return this.http.get<ScrollingReportRows<OpenStagingTicket>>(this.url, { params: new HttpParams().set('warehouseId', warehouseId), context });
  }
}
