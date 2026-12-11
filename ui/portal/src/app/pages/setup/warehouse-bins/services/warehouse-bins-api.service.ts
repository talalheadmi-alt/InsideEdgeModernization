import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import {
  BinLocationLookup,
  WarehouseLookup,
  WhseBinCreateRequest,
  WhseBinDto,
  WhseBinKey,
  WhseBinListQuery,
  WhseBinUpdateRequest,
} from '../models/warehouse-bins.models';

/** HTTP calls of the Warehouse Bin screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class WarehouseBinsApiService extends PagedEntityApiService<{
  dto: WhseBinDto;
  key: WhseBinKey;
  create: WhseBinCreateRequest;
  update: WhseBinUpdateRequest;
  query: WhseBinListQuery;
}> {
  constructor() {
    super('warehouse-bins');
  }

  protected override listParams(query: WhseBinListQuery): HttpParams {
    let params = super.listParams(query);
    if (query.whseId !== undefined) params = params.set('whseId', query.whseId);
    if (query.rack) params = params.set('rack', query.rack);
    return params;
  }

  warehouses(): Observable<WarehouseLookup[]> {
    return this.http.get<WarehouseLookup[]>(`${this.url}/lookups/warehouses`);
  }

  racks(): Observable<string[]> {
    return this.http.get<string[]>(`${this.url}/lookups/racks`);
  }

  uprights(): Observable<number[]> {
    return this.http.get<number[]>(`${this.url}/lookups/uprights`);
  }

  shelves(): Observable<string[]> {
    return this.http.get<string[]>(`${this.url}/lookups/shelves`);
  }

  /** Valid bin locations of one rack and upright (the full table has 13.5k rows, so both are required). */
  binLocations(rack: string, upright: number): Observable<BinLocationLookup[]> {
    const params = new HttpParams().set('rack', rack).set('upright', upright);
    return this.http.get<BinLocationLookup[]>(`${this.url}/lookups/bin-locations`, { params });
  }

  /** /{whseId}/{rack}/{upright}/{shelf}. */
  protected override itemUrl(key: WhseBinKey): string {
    return [key.whseId, key.rack, key.upright, key.shelf].map((segment) => encodeURIComponent(String(segment).trim())).reduce((url, segment) => `${url}/${segment}`, this.url);
  }
}
