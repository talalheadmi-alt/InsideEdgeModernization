import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { CommissionEmployee, CommissionEmployeeMatch, CommissionRange, RunCommissionRequest, RunCommissionResult } from '../models/sales-commission.models';

/** HTTP calls of the Calculate Sales Commission screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class SalesCommissionApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/utilities/sales-commission`;

  searchEmployees(lastName: string): Observable<CommissionEmployeeMatch[]> {
    return this.http.get<CommissionEmployeeMatch[]>(`${this.url}/employees/search`, { params: new HttpParams().set('lastName', lastName.trim()), context: handledErrors() });
  }

  employee(employeeId: number): Observable<CommissionEmployee> {
    return this.http.get<CommissionEmployee>(`${this.url}/employees/${encodeURIComponent(employeeId)}`, { context: handledErrors() });
  }

  /** The months Run will calculate (from the month to the first open period, or December). */
  range(year: number, month: number): Observable<CommissionRange> {
    return this.http.get<CommissionRange>(`${this.url}/range`, { params: new HttpParams().set('year', year).set('month', month), context: handledErrors() });
  }

  run(body: RunCommissionRequest): Observable<RunCommissionResult> {
    return this.http.post<RunCommissionResult>(`${this.url}/run`, body, { context: handledErrors() });
  }
}
