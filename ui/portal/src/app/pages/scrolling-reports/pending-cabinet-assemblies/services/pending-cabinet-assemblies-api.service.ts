import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { backgroundRequest, handledErrors } from '../../../../core/http/http-context';
import { ScrollingReportOptions, ScrollingReportRows } from '../../shared/scrolling-report.models';
import { CabinetContract, CabinetProduct, CabinetSearch, PendingCabinetAssembly } from '../models/pending-cabinet-assemblies.models';

/** HTTP calls of the Pending Cabinet Assemblies screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class PendingCabinetAssembliesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/scrolling-reports/pending-cabinet-assemblies`;

  options(): Observable<ScrollingReportOptions> {
    return this.http.get<ScrollingReportOptions>(`${this.url}/options`, { context: handledErrors() });
  }

  contracts(clientId: number): Observable<CabinetContract[]> {
    return this.http.get<CabinetContract[]>(`${this.url}/contracts`, { params: new HttpParams().set('clientId', clientId), context: handledErrors() });
  }

  /** An automatic refresh runs in the background (no loading bar). */
  search(search: CabinetSearch, automatic = false): Observable<ScrollingReportRows<PendingCabinetAssembly>> {
    let params = new HttpParams().set('warehouseId', search.warehouseId);
    if (search.clientId) params = params.set('clientId', search.clientId);
    if (search.contractCode) params = params.set('contractCode', search.contractCode);
    const context = automatic ? backgroundRequest(handledErrors()) : handledErrors();
    return this.http.get<ScrollingReportRows<PendingCabinetAssembly>>(this.url, { params, context });
  }

  products(ticketNumber: number): Observable<CabinetProduct[]> {
    return this.http.get<CabinetProduct[]>(`${this.url}/products/${ticketNumber}`, { context: handledErrors() });
  }
}
