import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { RoleCreateRequest, RoleDto, RoleUpdateRequest } from '../models/roles.models';

/** HTTP calls of the Role Master screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class RolesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/roles`;

  list(): Observable<RoleDto[]> {
    return this.http.get<RoleDto[]>(this.url);
  }

  get(roleId: number): Observable<RoleDto> {
    return this.http.get<RoleDto>(`${this.url}/${encodeURIComponent(roleId)}`, { context: handledErrors() });
  }

  create(body: RoleCreateRequest): Observable<RoleDto> {
    return this.http.post<RoleDto>(this.url, body, { context: handledErrors() });
  }

  update(roleId: number, body: RoleUpdateRequest): Observable<RoleDto> {
    return this.http.put<RoleDto>(`${this.url}/${encodeURIComponent(roleId)}`, body, { context: handledErrors() });
  }

  delete(roleId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(roleId)}`, { context: handledErrors() });
  }
}
