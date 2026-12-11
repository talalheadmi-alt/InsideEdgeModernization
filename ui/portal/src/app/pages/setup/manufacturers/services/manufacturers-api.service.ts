import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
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
export class ManufacturersApiService extends PagedEntityApiService<{
  dto: ManufacturerDto;
  key: number;
  create: ManufacturerCreateRequest;
  update: ManufacturerUpdateRequest;
  query: ManufacturerListQuery;
}> {
  constructor() {
    super('manufacturers');
  }

  /** An exact Manuf ID replaces the text search. */
  protected override listParams(query: ManufacturerListQuery): HttpParams {
    if (query.manufId === undefined) return super.listParams(query);
    return super.listParams({ ...query, search: undefined }).set('manufId', query.manufId);
  }

  countries(): Observable<ManufacturerCountryLookup[]> {
    return this.http.get<ManufacturerCountryLookup[]>(`${this.url}/lookups/countries`);
  }

  states(country: string): Observable<ManufacturerStateLookup[]> {
    return this.http.get<ManufacturerStateLookup[]>(`${this.url}/lookups/states`, { params: new HttpParams().set('country', country) });
  }
}
