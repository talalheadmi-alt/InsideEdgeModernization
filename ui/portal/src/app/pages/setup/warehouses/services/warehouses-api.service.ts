import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import {
  CountryLookup,
  EmployeeLookup,
  ParentWarehouseLookup,
  StateLookup,
  SubWarehouseDto,
  WarehouseCreateRequest,
  WarehouseDto,
  WarehouseListQuery,
  WarehouseUpdateRequest,
} from '../models/warehouses.models';

/** HTTP calls of the Warehouse screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class WarehousesApiService extends PagedEntityApiService<{
  dto: WarehouseDto;
  key: number;
  create: WarehouseCreateRequest;
  update: WarehouseUpdateRequest;
  query: WarehouseListQuery;
}> {
  constructor() {
    super('warehouses');
  }

  subWarehouses(whseId: number): Observable<SubWarehouseDto[]> {
    return this.http.get<SubWarehouseDto[]>(`${this.itemUrl(whseId)}/sub-warehouses`);
  }

  parentWarehouses(): Observable<ParentWarehouseLookup[]> {
    return this.http.get<ParentWarehouseLookup[]>(`${this.url}/lookups/parent-warehouses`);
  }

  employees(): Observable<EmployeeLookup[]> {
    return this.http.get<EmployeeLookup[]>(`${this.url}/lookups/employees`);
  }

  countries(): Observable<CountryLookup[]> {
    return this.http.get<CountryLookup[]>(`${this.url}/lookups/countries`);
  }

  states(country: string): Observable<StateLookup[]> {
    return this.http.get<StateLookup[]>(`${this.url}/lookups/states`, { params: new HttpParams().set('country', country) });
  }
}
