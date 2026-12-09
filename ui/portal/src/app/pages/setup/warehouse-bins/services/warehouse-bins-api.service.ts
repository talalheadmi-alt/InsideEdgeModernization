import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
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
export class WarehouseBinsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/warehouse-bins`;

  list(query: WhseBinListQuery): Observable<PagedResult<WhseBinDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    if (query.whseId !== undefined) params = params.set('whseId', query.whseId);
    if (query.rack) params = params.set('rack', query.rack);
    return this.http.get<PagedResult<WhseBinDto>>(this.url, { params });
  }

  get(key: WhseBinKey): Observable<WhseBinDto> {
    return this.http.get<WhseBinDto>(this.recordUrl(key), { context: handledErrors() });
  }

  create(body: WhseBinCreateRequest): Observable<WhseBinDto> {
    return this.http.post<WhseBinDto>(this.url, body, { context: handledErrors() });
  }

  update(key: WhseBinKey, body: WhseBinUpdateRequest): Observable<WhseBinDto> {
    return this.http.put<WhseBinDto>(this.recordUrl(key), body, { context: handledErrors() });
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

  private recordUrl(key: WhseBinKey): string {
    return [key.whseId, key.rack, key.upright, key.shelf].map((segment) => encodeURIComponent(String(segment).trim())).reduce((url, segment) => `${url}/${segment}`, this.url);
  }
}
