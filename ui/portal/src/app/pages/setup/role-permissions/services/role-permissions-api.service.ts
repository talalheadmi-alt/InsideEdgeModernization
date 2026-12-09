import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { RoleOption, RolePermissionChange, RolePermissions, SaveRolePermissionsResult } from '../models/role-permissions.models';

/** HTTP calls of the Role Permissions screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class RolePermissionsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/role-permissions`;

  roles(): Observable<RoleOption[]> {
    return this.http.get<RoleOption[]>(`${this.url}/roles`);
  }

  get(roleId: number): Observable<RolePermissions> {
    return this.http.get<RolePermissions>(`${this.url}/${encodeURIComponent(roleId)}`, { context: handledErrors() });
  }

  save(roleId: number, changes: RolePermissionChange[]): Observable<SaveRolePermissionsResult> {
    return this.http.put<SaveRolePermissionsResult>(`${this.url}/${encodeURIComponent(roleId)}`, { changes }, { context: handledErrors() });
  }
}
