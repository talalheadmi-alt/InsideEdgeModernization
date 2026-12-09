import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { CodeOption, RoleEmployeeFilterBy, RoleEmployees, RoleOption, SaveRoleEmployeesRequest, SaveRoleEmployeesResult } from '../models/role-employee-association.models';

/** HTTP calls of the Employee Role Association screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class RoleEmployeeAssociationApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/role-employee-association`;

  roles(): Observable<RoleOption[]> {
    return this.http.get<RoleOption[]>(`${this.url}/roles`);
  }

  employees(roleId: number, filterBy: RoleEmployeeFilterBy, code: string): Observable<RoleEmployees> {
    let params = new HttpParams();
    if (filterBy && code) params = params.set('filterBy', filterBy).set('code', code);
    return this.http.get<RoleEmployees>(`${this.url}/${encodeURIComponent(roleId)}/employees`, { params, context: handledErrors() });
  }

  save(roleId: number, body: SaveRoleEmployeesRequest): Observable<SaveRoleEmployeesResult> {
    return this.http.put<SaveRoleEmployeesResult>(`${this.url}/${encodeURIComponent(roleId)}/employees`, body, { context: handledErrors() });
  }

  employeeTypes(): Observable<CodeOption[]> {
    return this.http.get<CodeOption[]>(`${this.url}/lookups/employee-types`);
  }

  employeeTitles(): Observable<CodeOption[]> {
    return this.http.get<CodeOption[]>(`${this.url}/lookups/employee-titles`);
  }
}
