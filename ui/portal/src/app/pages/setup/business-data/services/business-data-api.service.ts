import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { BusinessDataRoot, BusinessDataRootDetail, BusinessDataRow, SaveBusinessDataRootRequest } from '../models/business-data.models';

/** HTTP calls of the Business Data Maintenance screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class BusinessDataApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/business-data`;

  roots(): Observable<BusinessDataRoot[]> {
    return this.http.get<BusinessDataRoot[]>(this.url, { context: handledErrors() });
  }

  root(name: string): Observable<BusinessDataRootDetail> {
    return this.http.get<BusinessDataRootDetail>(this.rootUrl(name), { context: handledErrors() });
  }

  save(name: string, rows: BusinessDataRow[]): Observable<BusinessDataRootDetail> {
    const body: SaveBusinessDataRootRequest = { rows };
    return this.http.put<BusinessDataRootDetail>(this.rootUrl(name), body, { context: handledErrors() });
  }

  private rootUrl(name: string): string {
    return `${this.url}/${encodeURIComponent(name)}`;
  }
}
