import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { SiteUtilityData, SiteUtilityLookups, SiteUtilityRow } from '../models/site-utility.models';

/** HTTP calls of the Site Utility screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class SiteUtilityApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/utilities/site-utility`;

  lookups(): Observable<SiteUtilityLookups> {
    return this.http.get<SiteUtilityLookups>(`${this.url}/lookups`);
  }

  get(clientId: number, clientUid: string): Observable<SiteUtilityData> {
    return this.http.get<SiteUtilityData>(this.clientUrl(clientId, clientUid), { context: handledErrors() });
  }

  /** An active site that belongs to no client (legacy Enter Site ID dialog). */
  siteToAdd(siteId: number): Observable<SiteUtilityRow> {
    return this.http.get<SiteUtilityRow>(`${this.url}/sites/${encodeURIComponent(siteId)}`, { context: handledErrors() });
  }

  save(clientId: number, clientUid: string, sites: SiteUtilityRow[]): Observable<SiteUtilityData> {
    return this.http.put<SiteUtilityData>(this.clientUrl(clientId, clientUid), { sites }, { context: handledErrors() });
  }

  private clientUrl(clientId: number, clientUid: string): string {
    return `${this.url}/${encodeURIComponent(clientId)}/${encodeURIComponent(clientUid)}`;
  }
}
