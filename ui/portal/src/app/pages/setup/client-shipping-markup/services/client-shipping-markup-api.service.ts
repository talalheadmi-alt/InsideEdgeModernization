import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  ClientShippingMarkupCreateRequest,
  ClientShippingMarkupDto,
  ClientShippingMarkupKey,
  ClientShippingMarkupListQuery,
  ClientShippingMarkupUpdateRequest,
  ShipMarkupClientLookup,
  ShipMarkupContractLookup,
  ShipMarkupMethodLookup,
} from '../models/client-shipping-markup.models';

/** HTTP calls of the Client Shipping Markup screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ClientShippingMarkupApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/client-shipping-markup`;

  list(query: ClientShippingMarkupListQuery): Observable<PagedResult<ClientShippingMarkupDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    return this.http.get<PagedResult<ClientShippingMarkupDto>>(this.url, { params });
  }

  /** /{clientId}/{shipCd}/{contractCd?}: the contract is left out for "every contract". */
  recordUrl(key: ClientShippingMarkupKey): string {
    const contract = key.contractCd?.trim() ? `/${encodeURIComponent(key.contractCd.trim())}` : '';
    return `${this.url}/${encodeURIComponent(key.clientId)}/${encodeURIComponent(key.shipCd.trim())}${contract}`;
  }

  get(key: ClientShippingMarkupKey): Observable<ClientShippingMarkupDto> {
    return this.http.get<ClientShippingMarkupDto>(this.recordUrl(key), { context: handledErrors() });
  }

  create(body: ClientShippingMarkupCreateRequest): Observable<ClientShippingMarkupDto> {
    return this.http.post<ClientShippingMarkupDto>(this.url, body, { context: handledErrors() });
  }

  update(key: ClientShippingMarkupKey, body: ClientShippingMarkupUpdateRequest): Observable<ClientShippingMarkupDto> {
    return this.http.put<ClientShippingMarkupDto>(this.recordUrl(key), body, { context: handledErrors() });
  }

  clients(): Observable<ShipMarkupClientLookup[]> {
    return this.http.get<ShipMarkupClientLookup[]>(`${this.url}/lookups/clients`);
  }

  contracts(clientId?: number): Observable<ShipMarkupContractLookup[]> {
    const params = clientId === undefined ? new HttpParams() : new HttpParams().set('clientId', clientId);
    return this.http.get<ShipMarkupContractLookup[]>(`${this.url}/lookups/contracts`, { params });
  }

  shipMethods(): Observable<ShipMarkupMethodLookup[]> {
    return this.http.get<ShipMarkupMethodLookup[]>(`${this.url}/lookups/ship-methods`);
  }
}
