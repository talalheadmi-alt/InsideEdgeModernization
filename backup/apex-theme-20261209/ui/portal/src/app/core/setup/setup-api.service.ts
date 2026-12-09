import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, effect, inject } from '@angular/core';
import { Observable, catchError, shareReplay, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { API_BASE_URL } from '../config/api.config';
import { handledErrors } from '../http/http-context';
import { encodeRoute, keyPath } from './setup-keys';
import { LookupItem, LookupQuery, PagedResult, SetupListQuery, SetupRecord, SetupTableSchema } from './setup.models';

/** HTTP calls for the setup tables. The only place that builds their URLs. */
@Injectable({ providedIn: 'root' })
export class SetupApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);
  private readonly schemas = new Map<string, Observable<SetupTableSchema>>();

  constructor() {
    // Schemas carry the user's permission: forget them when the user changes or signs out.
    const auth = inject(AuthService);
    effect(() => {
      auth.user()?.employeeId;
      this.clearCache();
    });
  }

  /** The table's fields and allowed actions (cached per signed-in user). Errors are handled by the caller. */
  schema(route: string): Observable<SetupTableSchema> {
    const key = route.toLowerCase();
    let cached = this.schemas.get(key);
    if (!cached) {
      cached = this.http
        .get<SetupTableSchema>(`${this.baseUrl}/setup/tables/${encodeRoute(route)}`, { context: handledErrors() })
        .pipe(
          catchError((error: unknown) => {
            this.schemas.delete(key);
            return throwError(() => error);
          }),
          shareReplay({ bufferSize: 1, refCount: false }),
        );
      this.schemas.set(key, cached);
    }
    return cached;
  }

  clearCache(): void {
    this.schemas.clear();
  }

  list(route: string, query: SetupListQuery): Observable<PagedResult<SetupRecord>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedResult<SetupRecord>>(`${this.baseUrl}/${encodeRoute(route)}`, { params });
  }

  get(schema: SetupTableSchema, keyValues: unknown[], options: { handleErrors?: boolean } = {}): Observable<SetupRecord> {
    return this.http.get<SetupRecord>(this.recordUrl(schema, keyValues), options.handleErrors ? { context: handledErrors() } : {});
  }

  create(schema: SetupTableSchema, body: Record<string, unknown>): Observable<SetupRecord> {
    return this.http.post<SetupRecord>(`${this.baseUrl}/${encodeRoute(schema.route)}`, body, { context: handledErrors() });
  }

  update(schema: SetupTableSchema, keyValues: unknown[], body: Record<string, unknown>): Observable<SetupRecord> {
    return this.http.put<SetupRecord>(this.recordUrl(schema, keyValues), body, { context: handledErrors() });
  }

  delete(schema: SetupTableSchema, keyValues: unknown[], rowVersion: string): Observable<void> {
    const headers = new HttpHeaders({ 'If-Match': `"${rowVersion}"` });
    return this.http.delete<void>(this.recordUrl(schema, keyValues), { headers, context: handledErrors() });
  }

  lookups(route: string, query: LookupQuery = {}): Observable<LookupItem[]> {
    let params = new HttpParams();
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.value !== undefined && query.value !== null && query.value !== '') params = params.set('value', String(query.value));
    if (query.take) params = params.set('take', query.take);
    return this.http.get<LookupItem[]>(`${this.baseUrl}/setup/lookups/${encodeRoute(route)}`, { params });
  }

  private recordUrl(schema: SetupTableSchema, keyValues: unknown[]): string {
    return `${this.baseUrl}/${encodeRoute(schema.route)}/${keyPath(schema, keyValues)}`;
  }
}
