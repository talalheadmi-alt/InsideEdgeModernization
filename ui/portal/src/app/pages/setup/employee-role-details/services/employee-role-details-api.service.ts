import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { CopyEmployeeRolesResult, EmployeeRoles, EmployeeSearchResult, RoleMenuNode } from '../models/employee-role-details.models';

/** HTTP calls of the Employee Role Details screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class EmployeeRoleDetailsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/employee-role-details`;

  searchEmployees(lastName: string): Observable<EmployeeSearchResult[]> {
    return this.http.get<EmployeeSearchResult[]>(`${this.url}/employees/search`, { params: new HttpParams().set('lastName', lastName.trim()), context: handledErrors() });
  }

  employee(employeeId: number): Observable<EmployeeRoles> {
    return this.http.get<EmployeeRoles>(`${this.url}/employees/${encodeURIComponent(employeeId)}`, { context: handledErrors() });
  }

  roleMenus(roleId: number): Observable<RoleMenuNode[]> {
    return this.http.get<RoleMenuNode[]>(`${this.url}/roles/${encodeURIComponent(roleId)}/menus`, { context: handledErrors() });
  }

  copyRoles(fromEmployeeId: number, toEmployeeId: number): Observable<CopyEmployeeRolesResult> {
    return this.http.post<CopyEmployeeRolesResult>(`${this.url}/copy`, { fromEmployeeId, toEmployeeId }, { context: handledErrors() });
  }
}
