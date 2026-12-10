import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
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
export class LaborCodesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/labor-codes`;

  list(query: LaborCodeListQuery): Observable<PagedResult<LaborCodeListItem>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize).set('searchBy', query.searchBy);
    if (query.searchBy === 'class') {
      if (query.laborClassCd?.trim()) params = params.set('laborClassCd', query.laborClassCd.trim());
    } else if (query.search?.trim()) {
      params = params.set('search', query.search.trim());
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    return this.http.get<PagedResult<LaborCodeListItem>>(this.url, { params });
  }

  get(laborCd: string): Observable<LaborCodeDto> {
    return this.http.get<LaborCodeDto>(`${this.url}/by-code`, { params: new HttpParams().set('laborCd', laborCd), context: handledErrors() });
  }

  create(body: LaborCodeCreateRequest): Observable<LaborCodeDto> {
    return this.http.post<LaborCodeDto>(this.url, body, { context: handledErrors() });
  }

  update(laborCd: string, body: LaborCodeUpdateRequest): Observable<LaborCodeDto> {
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
