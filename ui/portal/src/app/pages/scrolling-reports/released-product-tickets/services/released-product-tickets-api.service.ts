import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { backgroundRequest, handledErrors } from '../../../../core/http/http-context';
import { ScrollingReportOptions, ScrollingReportRows } from '../../shared/scrolling-report.models';
import { After5PmTicket, PickingTicket, ReleasedProductTicket } from '../models/released-product-tickets.models';

/** HTTP calls of the Released Product Tickets screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ReleasedProductTicketsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/scrolling-reports/released-product-tickets`;

  options(): Observable<ScrollingReportOptions> {
    return this.http.get<ScrollingReportOptions>(`${this.url}/options`, { context: handledErrors() });
  }

  /** An automatic refresh runs in the background (no loading bar). */
  get(warehouseId: number, automatic = false): Observable<ScrollingReportRows<ReleasedProductTicket>> {
    const context = automatic ? backgroundRequest(handledErrors()) : handledErrors();
    return this.http.get<ScrollingReportRows<ReleasedProductTicket>>(this.url, { params: new HttpParams().set('warehouseId', warehouseId), context });
  }

  /** Sets every released ticket of the warehouse to Picked and returns their picking tickets (none when nothing is released). */
  printPickingTickets(warehouseId: number): Observable<PickingTicket[]> {
    return this.http.post<PickingTicket[]>(`${this.url}/picking-tickets`, { warehouseId }, { context: handledErrors() });
  }

  reprint(warehouseId: number, ticketNumber: number): Observable<PickingTicket[]> {
    return this.http.get<PickingTicket[]>(`${this.url}/picking-tickets/${ticketNumber}`, {
      params: new HttpParams().set('warehouseId', warehouseId),
      context: handledErrors(),
    });
  }

  after5PmReport(warehouseId: number): Observable<After5PmTicket[]> {
    return this.http.get<After5PmTicket[]>(`${this.url}/after-5pm`, { params: new HttpParams().set('warehouseId', warehouseId), context: handledErrors() });
  }
}
