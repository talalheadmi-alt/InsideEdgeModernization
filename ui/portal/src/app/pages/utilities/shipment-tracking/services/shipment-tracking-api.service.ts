import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { ShipmentTrackingRow, ShipmentTrackingSearch, TrackingKey, UpdateTrackingResult } from '../models/shipment-tracking.models';

/** HTTP calls of the Shipment Tracking screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ShipmentTrackingApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/utilities/shipment-tracking`;

  search(search: ShipmentTrackingSearch): Observable<ShipmentTrackingRow[]> {
    let params = new HttpParams().set('carrier', search.carrier).set('fromDate', search.fromDate).set('toDate', search.toDate);
    if (search.ticketNumber) params = params.set('ticketNumber', search.ticketNumber);
    if (search.clientId) params = params.set('clientId', search.clientId);
    if (search.contractCode) params = params.set('contractCode', search.contractCode);
    return this.http.get<ShipmentTrackingRow[]>(this.url, { params, context: handledErrors() });
  }

  /** Tracks the selected shipments with the carrier, saves the replies and returns the grid again. */
  update(search: ShipmentTrackingSearch, selected: TrackingKey[]): Observable<UpdateTrackingResult> {
    return this.http.post<UpdateTrackingResult>(`${this.url}/update`, { search, selected }, { context: handledErrors() });
  }
}
