import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/config/api.config';
import { backgroundRequest, handledErrors } from '../../../core/http/http-context';
import { DashboardActivity, DashboardRange, DashboardSummary } from '../models/dashboard.models';

/** HTTP calls of the home dashboard. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class DashboardApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/dashboard`;

  /** An automatic refresh runs in the background (no loading bar). */
  summary(automatic = false): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(this.url, { context: this.context(automatic) });
  }

  /** No range: the server's default (the last 12 months). */
  activity(range: DashboardRange | null, automatic = false): Observable<DashboardActivity> {
    const params = range ? new HttpParams().set('from', range.from).set('to', range.to) : undefined;
    return this.http.get<DashboardActivity>(`${this.url}/activity`, { params, context: this.context(automatic) });
  }

  private context(automatic: boolean) {
    return automatic ? backgroundRequest(handledErrors()) : handledErrors();
  }
}
