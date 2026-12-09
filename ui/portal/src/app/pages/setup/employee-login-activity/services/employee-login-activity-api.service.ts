import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import {
  ActivityTypeLookup,
  EmployeeSearchResult,
  LoginActivityEmployee,
  LoginActivityQuery,
  PagedLoginActivity,
  ResetPasswordResult,
} from '../models/employee-login-activity.models';

/** HTTP calls of the Employee Login Activity screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class EmployeeLoginActivityApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/employee-login-activity`;

  search(query: LoginActivityQuery): Observable<PagedLoginActivity> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.employeeId !== undefined) params = params.set('employeeId', query.employeeId);
    if (query.activityType) params = params.set('activityType', query.activityType);
    if (query.startDate) params = params.set('startDate', query.startDate);
    if (query.endDate) params = params.set('endDate', query.endDate);
    return this.http.get<PagedLoginActivity>(this.url, { params, context: handledErrors() });
  }

  searchEmployees(lastName: string): Observable<EmployeeSearchResult[]> {
    return this.http.get<EmployeeSearchResult[]>(`${this.url}/employees/search`, { params: new HttpParams().set('lastName', lastName.trim()), context: handledErrors() });
  }

  employee(employeeId: number): Observable<LoginActivityEmployee> {
    return this.http.get<LoginActivityEmployee>(`${this.url}/employees/${encodeURIComponent(employeeId)}`, { context: handledErrors() });
  }

  /** Sets a temporary password and mails it to the employee. The response never has the password. */
  resetPassword(employeeId: number): Observable<ResetPasswordResult> {
    return this.http.post<ResetPasswordResult>(`${this.url}/employees/${encodeURIComponent(employeeId)}/reset-password`, null, { context: handledErrors() });
  }

  activityTypes(): Observable<ActivityTypeLookup[]> {
    return this.http.get<ActivityTypeLookup[]>(`${this.url}/lookups/activity-types`);
  }
}
