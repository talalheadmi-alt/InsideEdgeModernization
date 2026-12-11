import { HttpClient, HttpParams } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { PagedResult, SetupListQuery } from '../setup/setup.models';
import { handledErrors } from './http-context';

/** The types of one API resource. */
export interface EntityTypes {
  /** What get and update return (and create, unless `created` is given). */
  dto: unknown;
  /** The record key: a number or a string, or an object when the service overrides `itemUrl`. */
  key: unknown;
  /** The POST body. */
  create: unknown;
  /** The PUT body. */
  update: unknown;
  /** What create returns, when it is not the dto. */
  created?: unknown;
}

/** The types of a resource with a paged list. */
export interface PagedEntityTypes extends EntityTypes {
  /** A row of the list, when it is not the dto. */
  listItem?: unknown;
  /** The list query, when it has more than {@link SetupListQuery}. */
  query?: SetupListQuery;
}

type Created<T extends EntityTypes> = T extends { created: infer C } ? C : T['dto'];
type ListItem<T extends PagedEntityTypes> = T extends { listItem: infer I } ? I : T['dto'];
type ListQuery<T extends PagedEntityTypes> = T extends { query: infer Q extends SetupListQuery } ? Q : SetupListQuery;

/**
 * Typed get/create/update of one API resource (`/api/<resource>`), errors handled by the page.
 * A screen's service extends it and adds its own calls (lookups, sub-records, delete where legacy had one),
 * or overrides a call whose endpoint differs.
 */
export abstract class EntityApiService<T extends EntityTypes> {
  protected readonly http = inject(HttpClient);
  /** The resource URL, e.g. `/api/trucks`. */
  protected readonly url: string;

  /** The resource comes through the constructor: a subclass field would not be set yet when this runs. */
  protected constructor(resource: string) {
    this.url = `${inject(API_BASE_URL)}/${resource}`;
  }

  get(key: T['key']): Observable<T['dto']> {
    return this.http.get<T['dto']>(this.itemUrl(key), { context: handledErrors() });
  }

  create(body: T['create']): Observable<Created<T>> {
    return this.http.post<Created<T>>(this.url, body, { context: handledErrors() });
  }

  update(key: T['key'], body: T['update']): Observable<T['dto']> {
    return this.http.put<T['dto']>(this.itemUrl(key), body, { context: handledErrors() });
  }

  /** The URL of one record, e.g. `/api/trucks/12`. Override it for a composite key. */
  protected itemUrl(key: T['key']): string {
    return `${this.url}/${encodeURIComponent(String(key))}`;
  }
}

/** An {@link EntityApiService} whose list is paged, searched, sorted and filtered to active rows. */
export abstract class PagedEntityApiService<T extends PagedEntityTypes> extends EntityApiService<T> {
  /** Set to true when the list page shows its own errors (for example a 400 for an invalid search). */
  protected readonly listHandlesErrors: boolean = false;

  list(query: ListQuery<T>): Observable<PagedResult<ListItem<T>>> {
    const params = this.listParams(query);
    return this.http.get<PagedResult<ListItem<T>>>(this.url, this.listHandlesErrors ? { params, context: handledErrors() } : { params });
  }

  /** Override to add or replace query parameters. */
  protected listParams(query: ListQuery<T>): HttpParams {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return params;
  }
}
