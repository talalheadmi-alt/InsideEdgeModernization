import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { LaborCommentSearch, LaborCommentTicket, UpdateLaborCommentsRequest, UpdateLaborCommentsResult, UtilityCodeOption } from '../models/labor-comments.models';

/** HTTP calls of the Mass Update Labor Comments screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class LaborCommentsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/utilities/labor-comments`;

  statuses(): Observable<UtilityCodeOption[]> {
    return this.http.get<UtilityCodeOption[]>(`${this.url}/statuses`);
  }

  commentTypes(): Observable<UtilityCodeOption[]> {
    return this.http.get<UtilityCodeOption[]>(`${this.url}/comment-types`);
  }

  serviceTypes(clientId: number, contractCode: string): Observable<UtilityCodeOption[]> {
    const params = new HttpParams().set('clientId', clientId).set('contractCode', contractCode);
    return this.http.get<UtilityCodeOption[]>(`${this.url}/service-types`, { params, context: handledErrors() });
  }

  tickets(search: LaborCommentSearch): Observable<LaborCommentTicket[]> {
    const params = new HttpParams()
      .set('clientId', search.clientId)
      .set('contractCode', search.contractCode)
      .set('serviceTypeCode', search.serviceTypeCode)
      .set('statusCode', search.statusCode)
      .set('commentTypeCode', search.commentTypeCode);
    return this.http.get<LaborCommentTicket[]>(`${this.url}/tickets`, { params, context: handledErrors() });
  }

  update(body: UpdateLaborCommentsRequest): Observable<UpdateLaborCommentsResult> {
    return this.http.post<UpdateLaborCommentsResult>(`${this.url}/update`, body, { context: handledErrors() });
  }
}
