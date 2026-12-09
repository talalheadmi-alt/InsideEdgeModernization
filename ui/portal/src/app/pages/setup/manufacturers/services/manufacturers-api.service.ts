import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  ManufacturerCountryLookup,
  ManufacturerCreateRequest,
  ManufacturerDto,
  ManufacturerListQuery,
  ManufacturerStateLookup,
  ManufacturerUpdateRequest,
} from '../models/manufacturers.models';

/** HTTP calls of the Manufacturer screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class ManufacturersApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/manufacturers`;

  list(query: ManufacturerListQuery): Observable<PagedResult<ManufacturerDto>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.manufId !== undefined) params = params.set('manufId', query.manufId);
    else if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedResult<ManufacturerDto>>(this.url, { params });
  }

  get(manufId: number): Observable<ManufacturerDto> {
    return this.http.get<ManufacturerDto>(`${this.url}/${encodeURIComponent(manufId)}`, { context: handledErrors() });
  }

  create(body: ManufacturerCreateRequest): Observable<ManufacturerDto> {
    return this.http.post<ManufacturerDto>(this.url, body, { context: handledErrors() });
  }

  update(manufId: number, body: ManufacturerUpdateRequest): Observable<ManufacturerDto> {
    return this.http.put<ManufacturerDto>(`${this.url}/${encodeURIComponent(manufId)}`, body, { context: handledErrors() });
  }

  countries(): Observable<ManufacturerCountryLookup[]> {
    return this.http.get<ManufacturerCountryLookup[]>(`${this.url}/lookups/countries`);
  }

  states(country: string): Observable<ManufacturerStateLookup[]> {
    return this.http.get<ManufacturerStateLookup[]>(`${this.url}/lookups/states`, { params: new HttpParams().set('country', country) });
  }
}
