import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { ProductsApiService } from './products-api.service';
import { ProductComponentsSaveRequest, ProductCreateRequest } from './products.models';

describe('ProductsApiService', () => {
  let api: ProductsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ProductsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists with the legacy search mode, paging, sort and the active filter', () => {
    api.list({ page: 2, pageSize: 50, searchBy: 'productDesc', search: ' cable ', sortBy: 'productDesc', desc: true, activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/products');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&searchBy=productDesc&search=cable&sortBy=productDesc&desc=true&activeOnly=true');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('leaves the search mode out without a search text', () => {
    api.list({ page: 1, pageSize: 25, searchBy: 'prodClassCd', search: '  ' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/products');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('reads, creates, updates and deletes a product by its key', () => {
    const body = { productId: 'CABLE-20M', manufId: 141 } as ProductCreateRequest;
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    api.delete(5, 'AAAAAAAACQE=').subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/products/5');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/products');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/products/5');
    const remove = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/products/5');
    [get, post, put, remove].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body.rowVersion).toBe('AAAA');
    expect(remove.request.headers.get('If-Match')).toBe('AAAAAAAACQE=');
    [get, post, put].forEach((r) => r.flush({}));
    remove.flush(null);
  });

  it('saves the component parts and finds the parts by the first letters of their product id', () => {
    const body: ProductComponentsSaveRequest = { parts: [{ productId: 'PART-A', manufId: 141, qty: 2 }], removed: [] };
    api.components(5).subscribe();
    api.saveComponents(5, body).subscribe();
    api.componentParts(' pa ').subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/products/5/components').flush({});
    const save = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/products/5/components');
    expect(save.request.body).toEqual(body);
    save.flush({});
    const parts = http.expectOne((r) => r.url === '/api/products/lookups/component-parts');
    expect(parts.request.params.toString()).toBe('productId=pa');
    parts.flush([]);
  });

  it('adds and deletes internal comments with the row version in If-Match', () => {
    api.comments(5).subscribe();
    api.addComment(5, { commentTypeCd: 'PROD-PCK', comments: 'PICK FROM BIN 4' }).subscribe();
    api.deleteComment(5, '20170315104242653', 'AAAAAAAAB9E=').subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/products/5/comments').flush([]);
    const add = http.expectOne((r) => r.method === 'POST' && r.url === '/api/products/5/comments');
    expect(add.request.body).toEqual({ commentTypeCd: 'PROD-PCK', comments: 'PICK FROM BIN 4' });
    add.flush([]);
    const remove = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/products/5/comments/20170315104242653');
    expect(remove.request.headers.get('If-Match')).toBe('AAAAAAAAB9E=');
    remove.flush(null);
  });

  it('reads the history, the options and the dropdowns', () => {
    api.history(5).subscribe();
    api.options().subscribe();
    api.manufacturers().subscribe();
    api.productClasses().subscribe();
    api.stockingCodes().subscribe();
    api.inventoryTypes().subscribe();
    api.taxCodes().subscribe();
    api.memoCodes().subscribe();
    http.expectOne('/api/products/5/history').flush([]);
    http.expectOne('/api/products/options').flush({});
    for (const lookup of ['manufacturers', 'product-classes', 'stocking-codes', 'inventory-types', 'tax-codes', 'memo-codes']) {
      http.expectOne(`/api/products/lookups/${lookup}`).flush([]);
    }
  });
});
