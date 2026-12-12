import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PayrollExportData, PayrollFile, PayrollPeriod } from '../models/payroll-export.models';

/** HTTP calls of the Payroll Export screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class PayrollExportApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/utilities/payroll-export`;

  years(): Observable<number[]> {
    return this.http.get<number[]>(`${this.url}/years`);
  }

  periods(year: number): Observable<PayrollPeriod[]> {
    return this.http.get<PayrollPeriod[]>(`${this.url}/periods`, { params: new HttpParams().set('year', year) });
  }

  data(payrollDate: string): Observable<PayrollExportData> {
    return this.http.get<PayrollExportData>(`${this.url}/data`, { params: new HttpParams().set('payrollDate', payrollDate), context: handledErrors() });
  }

  /** The ADP file EPIQG6{week}.csv of the locked payroll. */
  file(payrollDate: string): Observable<PayrollFile> {
    return this.http
      .get(`${this.url}/file`, { params: new HttpParams().set('payrollDate', payrollDate), responseType: 'blob', observe: 'response', context: handledErrors() })
      .pipe(map((response) => ({ fileName: fileNameOf(response.headers.get('content-disposition')) ?? 'payroll.csv', content: response.body ?? new Blob() })));
  }
}

/** The file name of a Content-Disposition header ("attachment; filename=EPIQG607.csv"). */
export function fileNameOf(disposition: string | null): string | null {
  const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition ?? '');
  return match ? decodeURIComponent(match[1]) : null;
}
