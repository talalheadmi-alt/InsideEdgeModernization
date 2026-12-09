import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { CherwellClientOption, ClientSiteLookupsDto, SaveClientSiteLookupsRequest } from '../models/client-site-lookups.models';

/** HTTP calls of the Client Site Lookups screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ClientSiteLookupsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/client-site-lookups`;

  clients(): Observable<CherwellClientOption[]> {
    return this.http.get<CherwellClientOption[]>(`${this.url}/clients`);
  }

  get(clientId: number, clientUid: string): Observable<ClientSiteLookupsDto> {
    return this.http.get<ClientSiteLookupsDto>(this.clientUrl(clientId, clientUid), { context: handledErrors() });
  }

  save(clientId: number, clientUid: string, body: SaveClientSiteLookupsRequest): Observable<ClientSiteLookupsDto> {
    return this.http.put<ClientSiteLookupsDto>(this.clientUrl(clientId, clientUid), body, { context: handledErrors() });
  }

  private clientUrl(clientId: number, clientUid: string): string {
    return `${this.url}/${encodeURIComponent(clientId)}/${encodeURIComponent(clientUid)}`;
  }
}
