import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { OperationCreateRequest, OperationDto, OperationMenuOption, OperationUpdateRequest } from '../models/operations.models';

/** HTTP calls of the Operations Master screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class OperationsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/operations`;

  list(): Observable<OperationDto[]> {
    return this.http.get<OperationDto[]>(this.url);
  }

  get(operId: number): Observable<OperationDto> {
    return this.http.get<OperationDto>(`${this.url}/${encodeURIComponent(operId)}`, { context: handledErrors() });
  }

  create(body: OperationCreateRequest): Observable<OperationDto> {
    return this.http.post<OperationDto>(this.url, body, { context: handledErrors() });
  }

  update(operId: number, body: OperationUpdateRequest): Observable<OperationDto> {
    return this.http.put<OperationDto>(`${this.url}/${encodeURIComponent(operId)}`, body, { context: handledErrors() });
  }

  delete(operId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(operId)}`, { context: handledErrors() });
  }

  menus(): Observable<OperationMenuOption[]> {
    return this.http.get<OperationMenuOption[]>(`${this.url}/lookups/menus`);
  }
}
