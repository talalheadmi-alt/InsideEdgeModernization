import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { PagedResult } from '../../../../core/setup/setup.models';
import {
  ProductCodeOption,
  ProductCommentAddRequest,
  ProductCommentDto,
  ProductComponentsDto,
  ProductComponentsSaveRequest,
  ProductCreateRequest,
  ProductDto,
  ProductHistoryDto,
  ProductListItem,
  ProductListQuery,
  ProductManufacturerOption,
  ProductOptions,
  ProductPartCandidate,
  ProductTaxCodeOption,
  ProductUpdateRequest,
} from '../models/products.models';

/** HTTP calls of the Products screen and its popups. The only place that builds their URLs. */
@Injectable({ providedIn: 'root' })
export class ProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/products`;

  list(query: ProductListQuery): Observable<PagedResult<ProductListItem>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    const search = query.search?.trim();
    if (search) params = params.set('searchBy', query.searchBy ?? 'productId').set('search', search);
    if (query.sortBy) {
      params = params.set('sortBy', query.sortBy);
      if (query.desc) params = params.set('desc', true);
    }
    if (query.activeOnly) params = params.set('activeOnly', true);
    return this.http.get<PagedResult<ProductListItem>>(this.url, { params, context: handledErrors() });
  }

  get(productKey: number): Observable<ProductDto> {
    return this.http.get<ProductDto>(this.item(productKey), { context: handledErrors() });
  }

  create(body: ProductCreateRequest): Observable<ProductDto> {
    return this.http.post<ProductDto>(this.url, body, { context: handledErrors() });
  }

  update(productKey: number, body: ProductUpdateRequest): Observable<ProductDto> {
    return this.http.put<ProductDto>(this.item(productKey), body, { context: handledErrors() });
  }

  delete(productKey: number, rowVersion: string): Observable<void> {
    return this.http.delete<void>(this.item(productKey), { headers: new HttpHeaders({ 'If-Match': rowVersion }), context: handledErrors() });
  }

  history(productKey: number): Observable<ProductHistoryDto[]> {
    return this.http.get<ProductHistoryDto[]>(`${this.item(productKey)}/history`, { context: handledErrors() });
  }

  options(): Observable<ProductOptions> {
    return this.http.get<ProductOptions>(`${this.url}/options`);
  }

  manufacturers(): Observable<ProductManufacturerOption[]> {
    return this.http.get<ProductManufacturerOption[]>(`${this.url}/lookups/manufacturers`);
  }

  productClasses(): Observable<ProductCodeOption[]> {
    return this.http.get<ProductCodeOption[]>(`${this.url}/lookups/product-classes`);
  }

  stockingCodes(): Observable<ProductCodeOption[]> {
    return this.http.get<ProductCodeOption[]>(`${this.url}/lookups/stocking-codes`);
  }

  inventoryTypes(): Observable<ProductCodeOption[]> {
    return this.http.get<ProductCodeOption[]>(`${this.url}/lookups/inventory-types`);
  }

  taxCodes(): Observable<ProductTaxCodeOption[]> {
    return this.http.get<ProductTaxCodeOption[]>(`${this.url}/lookups/tax-codes`);
  }

  components(productKey: number): Observable<ProductComponentsDto> {
    return this.http.get<ProductComponentsDto>(`${this.item(productKey)}/components`, { context: handledErrors() });
  }

  saveComponents(productKey: number, body: ProductComponentsSaveRequest): Observable<ProductComponentsDto> {
    return this.http.put<ProductComponentsDto>(`${this.item(productKey)}/components`, body, { context: handledErrors() });
  }

  /** Active products whose Product ID starts with the text (two characters at least). */
  componentParts(productId: string): Observable<ProductPartCandidate[]> {
    return this.http.get<ProductPartCandidate[]>(`${this.url}/lookups/component-parts`, {
      params: new HttpParams().set('productId', productId.trim()),
      context: handledErrors(),
    });
  }

  comments(productKey: number): Observable<ProductCommentDto[]> {
    return this.http.get<ProductCommentDto[]>(`${this.item(productKey)}/comments`, { context: handledErrors() });
  }

  addComment(productKey: number, body: ProductCommentAddRequest): Observable<ProductCommentDto[]> {
    return this.http.post<ProductCommentDto[]>(`${this.item(productKey)}/comments`, body, { context: handledErrors() });
  }

  deleteComment(productKey: number, commentKey: string, rowVersion: string): Observable<void> {
    return this.http.delete<void>(`${this.item(productKey)}/comments/${encodeURIComponent(commentKey)}`, {
      headers: new HttpHeaders({ 'If-Match': rowVersion }),
      context: handledErrors(),
    });
  }

  memoCodes(): Observable<ProductCodeOption[]> {
    return this.http.get<ProductCodeOption[]>(`${this.url}/lookups/memo-codes`);
  }

  private item(productKey: number): string {
    return `${this.url}/${encodeURIComponent(productKey)}`;
  }
}
