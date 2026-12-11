import { HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../core/http/http-context';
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
export class ProductsApiService extends PagedEntityApiService<{
  dto: ProductDto;
  key: number;
  create: ProductCreateRequest;
  update: ProductUpdateRequest;
  listItem: ProductListItem;
  query: ProductListQuery;
}> {
  protected override readonly listHandlesErrors = true;

  constructor() {
    super('products');
  }

  /** A search goes with its column (Product ID when none is chosen). */
  protected override listParams(query: ProductListQuery): HttpParams {
    const params = super.listParams({ ...query, search: undefined });
    const search = query.search?.trim();
    return search ? params.set('searchBy', query.searchBy ?? 'productId').set('search', search) : params;
  }

  delete(productKey: number, rowVersion: string): Observable<void> {
    return this.http.delete<void>(this.itemUrl(productKey), { headers: new HttpHeaders({ 'If-Match': rowVersion }), context: handledErrors() });
  }

  history(productKey: number): Observable<ProductHistoryDto[]> {
    return this.http.get<ProductHistoryDto[]>(`${this.itemUrl(productKey)}/history`, { context: handledErrors() });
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
    return this.http.get<ProductComponentsDto>(`${this.itemUrl(productKey)}/components`, { context: handledErrors() });
  }

  saveComponents(productKey: number, body: ProductComponentsSaveRequest): Observable<ProductComponentsDto> {
    return this.http.put<ProductComponentsDto>(`${this.itemUrl(productKey)}/components`, body, { context: handledErrors() });
  }

  /** Active products whose Product ID starts with the text (two characters at least). */
  componentParts(productId: string): Observable<ProductPartCandidate[]> {
    return this.http.get<ProductPartCandidate[]>(`${this.url}/lookups/component-parts`, {
      params: new HttpParams().set('productId', productId.trim()),
      context: handledErrors(),
    });
  }

  comments(productKey: number): Observable<ProductCommentDto[]> {
    return this.http.get<ProductCommentDto[]>(`${this.itemUrl(productKey)}/comments`, { context: handledErrors() });
  }

  addComment(productKey: number, body: ProductCommentAddRequest): Observable<ProductCommentDto[]> {
    return this.http.post<ProductCommentDto[]>(`${this.itemUrl(productKey)}/comments`, body, { context: handledErrors() });
  }

  deleteComment(productKey: number, commentKey: string, rowVersion: string): Observable<void> {
    return this.http.delete<void>(`${this.itemUrl(productKey)}/comments/${encodeURIComponent(commentKey)}`, {
      headers: new HttpHeaders({ 'If-Match': rowVersion }),
      context: handledErrors(),
    });
  }

  memoCodes(): Observable<ProductCodeOption[]> {
    return this.http.get<ProductCodeOption[]>(`${this.url}/lookups/memo-codes`);
  }
}
