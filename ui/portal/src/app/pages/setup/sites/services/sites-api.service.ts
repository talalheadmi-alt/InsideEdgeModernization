import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  SiteClientCodes,
  SiteClientOption,
  SiteCodeOption,
  SiteCommentDto,
  SiteCommentSaveRequest,
  SiteContactDto,
  SiteContactSaveRequest,
  SiteContactSummary,
  SiteCountryLookup,
  SiteDto,
  SiteHistoryEntry,
  SiteOptions,
  SiteSaveRequest,
  SiteSearchQuery,
  SiteSummaryDto,
  SiteUpdateRequest,
  SiteZipLookup,
} from '../models/sites.models';

/** HTTP calls of the Sites screen and its Site Contacts, Site Comments and Site History popups. The only place that builds their URLs. */
@Injectable({ providedIn: 'root' })
export class SitesApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/sites`;

  /** One page of the sites a legacy Search By option finds. The page shows the errors itself. */
  search(query: SiteSearchQuery): Observable<PagedResult<SiteSummaryDto>> {
    let params = new HttpParams().set('searchBy', query.searchBy).set('search', query.search.trim()).set('page', query.page).set('pageSize', query.pageSize);
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    return this.http.get<PagedResult<SiteSummaryDto>>(this.url, { params, context: handledErrors() });
  }

  get(siteId: number): Observable<SiteDto> {
    return this.http.get<SiteDto>(`${this.url}/${encodeURIComponent(siteId)}`, { context: handledErrors() });
  }

  create(body: SiteSaveRequest): Observable<SiteDto> {
    return this.http.post<SiteDto>(this.url, body, { context: handledErrors() });
  }

  update(siteId: number, body: SiteUpdateRequest): Observable<SiteDto> {
    return this.http.put<SiteDto>(`${this.url}/${encodeURIComponent(siteId)}`, body, { context: handledErrors() });
  }

  options(): Observable<SiteOptions> {
    return this.http.get<SiteOptions>(`${this.url}/options`);
  }

  countries(): Observable<SiteCountryLookup[]> {
    return this.http.get<SiteCountryLookup[]>(`${this.url}/lookups/countries`);
  }

  /** The countries that have sites (the Site Country search). */
  searchCountries(): Observable<SiteCodeOption[]> {
    return this.http.get<SiteCodeOption[]>(`${this.url}/lookups/search-countries`);
  }

  clients(): Observable<SiteClientOption[]> {
    return this.http.get<SiteClientOption[]>(`${this.url}/lookups/clients`);
  }

  /** Site statuses, site types and client banners of a client (no client: every active status and type). */
  clientCodes(clientUid?: string | null): Observable<SiteClientCodes> {
    const uid = clientUid?.trim();
    const params = uid ? new HttpParams().set('clientUid', uid) : new HttpParams();
    return this.http.get<SiteClientCodes>(`${this.url}/lookups/client-codes`, { params });
  }

  /** The cities of a zip and the Region and Zone it gives; an unknown zip is a validation problem. */
  lookupZip(zip: string, country: string): Observable<SiteZipLookup> {
    return this.http.get<SiteZipLookup>(`${this.url}/lookups/zip`, {
      params: new HttpParams().set('zip', zip).set('country', country),
      context: handledErrors(),
    });
  }

  contacts(siteId: number): Observable<SiteContactSummary[]> {
    return this.http.get<SiteContactSummary[]>(`${this.url}/${encodeURIComponent(siteId)}/contacts`, { context: handledErrors() });
  }

  contact(siteId: number, contactId: number): Observable<SiteContactDto> {
    return this.http.get<SiteContactDto>(`${this.url}/${encodeURIComponent(siteId)}/contacts/${encodeURIComponent(contactId)}`, {
      context: handledErrors(),
    });
  }

  contactTypes(): Observable<SiteCodeOption[]> {
    return this.http.get<SiteCodeOption[]>(`${this.url}/lookups/contact-types`);
  }

  createContact(siteId: number, body: SiteContactSaveRequest): Observable<SiteContactDto> {
    return this.http.post<SiteContactDto>(`${this.url}/${encodeURIComponent(siteId)}/contacts`, body, { context: handledErrors() });
  }

  updateContact(siteId: number, contactId: number, body: SiteContactSaveRequest): Observable<SiteContactDto> {
    return this.http.put<SiteContactDto>(`${this.url}/${encodeURIComponent(siteId)}/contacts/${encodeURIComponent(contactId)}`, body, {
      context: handledErrors(),
    });
  }

  deleteContact(siteId: number, contactId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(siteId)}/contacts/${encodeURIComponent(contactId)}`, {
      context: handledErrors(),
    });
  }

  /** The comment of the site (no text and no rowVersion when it has none). */
  comment(siteId: number): Observable<SiteCommentDto> {
    return this.http.get<SiteCommentDto>(`${this.url}/${encodeURIComponent(siteId)}/comments`, { context: handledErrors() });
  }

  /** Adds the comment of the site or changes it; returns the saved comment. */
  saveComment(siteId: number, body: SiteCommentSaveRequest): Observable<SiteCommentDto> {
    return this.http.put<SiteCommentDto>(`${this.url}/${encodeURIComponent(siteId)}/comments`, body, { context: handledErrors() });
  }

  deleteComment(siteId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(siteId)}/comments`, { context: handledErrors() });
  }

  /** The changes of the site (site_chg), oldest first. */
  history(siteId: number): Observable<SiteHistoryEntry[]> {
    return this.http.get<SiteHistoryEntry[]>(`${this.url}/${encodeURIComponent(siteId)}/history`, { context: handledErrors() });
  }
}
