import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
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
export class ClientShippingMarkupApiService extends PagedEntityApiService<{
  dto: ClientShippingMarkupDto;
  key: ClientShippingMarkupKey;
  create: ClientShippingMarkupCreateRequest;
  update: ClientShippingMarkupUpdateRequest;
  query: ClientShippingMarkupListQuery;
}> {
  constructor() {
    super('client-shipping-markup');
  }

  /** /{clientId}/{shipCd}/{contractCd?}: the contract is left out for "every contract". */
  protected override itemUrl(key: ClientShippingMarkupKey): string {
    const contract = key.contractCd?.trim() ? `/${encodeURIComponent(key.contractCd.trim())}` : '';
    return `${this.url}/${encodeURIComponent(key.clientId)}/${encodeURIComponent(key.shipCd.trim())}${contract}`;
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
