import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../core/http/http-context';
import {
  LaborCodeCreateRequest,
  LaborCodeDto,
  LaborCodeListItem,
  LaborCodeListQuery,
  LaborCodeOption,
  LaborCodeScreenOptions,
  LaborCodeUpdateRequest,
  LaborRateClientOption,
  LaborRateContractOption,
  LaborRateCopyRequest,
  LaborRateCopyResult,
  LaborRateSaveRequest,
  LaborRateSaveResult,
  LaborRateSheet,
  LaborTaxCodeOption,
} from '../models/labor-codes.models';

/**
 * HTTP calls of the Labor Codes screen and its popups. The only place that builds their URLs. Labor codes can contain
 * '/', so one code is sent as the laborCd query value.
 */
@Injectable({ providedIn: 'root' })
export class LaborCodesApiService extends PagedEntityApiService<{
  dto: LaborCodeDto;
  key: string;
  create: LaborCodeCreateRequest;
  update: LaborCodeUpdateRequest;
  listItem: LaborCodeListItem;
  query: LaborCodeListQuery;
}> {
  constructor() {
    super('labor-codes');
  }

  /** Search By Class sends the class code; every other Search By sends the text. */
  protected override listParams(query: LaborCodeListQuery): HttpParams {
    const byClass = query.searchBy === 'class';
    const params = super.listParams({ ...query, search: byClass ? undefined : query.search }).set('searchBy', query.searchBy);
    return byClass && query.laborClassCd?.trim() ? params.set('laborClassCd', query.laborClassCd.trim()) : params;
  }

  override get(laborCd: string): Observable<LaborCodeDto> {
    return this.http.get<LaborCodeDto>(`${this.url}/by-code`, { params: new HttpParams().set('laborCd', laborCd), context: handledErrors() });
  }

  override update(laborCd: string, body: LaborCodeUpdateRequest): Observable<LaborCodeDto> {
    return this.http.put<LaborCodeDto>(`${this.url}/by-code`, body, { params: new HttpParams().set('laborCd', laborCd), context: handledErrors() });
  }

  options(): Observable<LaborCodeScreenOptions> {
    return this.http.get<LaborCodeScreenOptions>(`${this.url}/options`);
  }

  laborTypes(): Observable<LaborCodeOption[]> {
    return this.http.get<LaborCodeOption[]>(`${this.url}/lookups/labor-types`);
  }

  laborClasses(): Observable<LaborCodeOption[]> {
    return this.http.get<LaborCodeOption[]>(`${this.url}/lookups/labor-classes`);
  }

  taxCodes(): Observable<LaborTaxCodeOption[]> {
    return this.http.get<LaborTaxCodeOption[]>(`${this.url}/lookups/tax-codes`);
  }

  /** The labor rates of one client contract (at most 192 cells). */
  rates(clientId: number, contractCd: string): Observable<LaborRateSheet> {
    return this.http.get<LaborRateSheet>(`${this.url}/rates`, {
      params: new HttpParams().set('clientId', clientId).set('contractCd', contractCd),
      context: handledErrors(),
    });
  }

  saveRates(body: LaborRateSaveRequest): Observable<LaborRateSaveResult> {
    return this.http.put<LaborRateSaveResult>(`${this.url}/rates`, body, { context: handledErrors() });
  }

  copyRates(body: LaborRateCopyRequest): Observable<LaborRateCopyResult> {
    return this.http.post<LaborRateCopyResult>(`${this.url}/rates/copy`, body, { context: handledErrors() });
  }

  /** Clients with contracts, by id or the first letters of the name (at most 50). */
  rateClients(search: string): Observable<LaborRateClientOption[]> {
    return this.http.get<LaborRateClientOption[]>(`${this.url}/rates/lookups/clients`, { params: new HttpParams().set('search', search.trim()) });
  }

  rateContracts(clientId: number): Observable<LaborRateContractOption[]> {
    return this.http.get<LaborRateContractOption[]>(`${this.url}/rates/lookups/contracts`, { params: new HttpParams().set('clientId', clientId) });
  }
}
