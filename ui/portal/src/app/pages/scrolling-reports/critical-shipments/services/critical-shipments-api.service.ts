import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { backgroundRequest, handledErrors } from '../../../../core/http/http-context';
import { ScrollingReportOptions } from '../../shared/scrolling-report.models';
import { CriticalShipments } from '../models/critical-shipments.models';

/** HTTP calls of the Critical Shipments screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class CriticalShipmentsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/scrolling-reports/critical-shipments`;

  options(): Observable<ScrollingReportOptions> {
    return this.http.get<ScrollingReportOptions>(`${this.url}/options`, { context: handledErrors() });
  }

  /** An automatic refresh runs in the background (no loading bar). */
  get(warehouseId: number, automatic = false): Observable<CriticalShipments> {
    const context = automatic ? backgroundRequest(handledErrors()) : handledErrors();
    return this.http.get<CriticalShipments>(this.url, { params: new HttpParams().set('warehouseId', warehouseId), context });
  }
}
