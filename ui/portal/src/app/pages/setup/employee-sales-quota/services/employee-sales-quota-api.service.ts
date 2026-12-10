import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { DefaultQuotaPercentage, EmployeeSalesQuota, EmployeeSearchResult, SaveEmployeeSalesQuotaRequest } from '../models/employee-sales-quota.models';

/** HTTP calls of the Employee Sales Quota screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class EmployeeSalesQuotaApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/employee-sales-quota`;

  searchByLastName(lastName: string): Observable<EmployeeSearchResult[]> {
    return this.http.get<EmployeeSearchResult[]>(`${this.url}/employees/search`, {
      params: new HttpParams().set('lastName', lastName.trim()),
      context: handledErrors(),
    });
  }

  get(employeeId: number): Observable<EmployeeSalesQuota> {
    return this.http.get<EmployeeSalesQuota>(`${this.url}/employees/${encodeURIComponent(employeeId)}`, { context: handledErrors() });
  }

  save(employeeId: number, body: SaveEmployeeSalesQuotaRequest): Observable<EmployeeSalesQuota> {
    return this.http.put<EmployeeSalesQuota>(`${this.url}/employees/${encodeURIComponent(employeeId)}`, body, { context: handledErrors() });
  }

  defaultPercentages(): Observable<DefaultQuotaPercentage[]> {
    return this.http.get<DefaultQuotaPercentage[]>(`${this.url}/lookups/default-percentages`);
  }
}
