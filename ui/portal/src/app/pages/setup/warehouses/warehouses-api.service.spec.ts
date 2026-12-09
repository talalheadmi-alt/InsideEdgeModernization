import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { WarehousesApiService } from './warehouses-api.service';
import { WarehouseCreateRequest } from './warehouses.models';

describe('WarehousesApiService', () => {
  let api: WarehousesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(WarehousesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists with paging, search, sort and the active filter', () => {
    api.list({ page: 2, pageSize: 50, search: ' main ', sortBy: 'whseDesc', desc: true, activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/warehouses');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&search=main&sortBy=whseDesc&desc=true&activeOnly=true');
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('leaves out empty optional parameters', () => {
    api.list({ page: 1, pageSize: 25 }).subscribe();
    expect(http.expectOne((r) => r.url === '/api/warehouses').request.params.toString()).toBe('page=1&pageSize=25');
  });

  it('reads, creates and updates one warehouse with errors handled by the page', () => {
    const body = { whseDesc: 'MAIN' } as WarehouseCreateRequest;
    api.get(12).subscribe();
    api.create(body).subscribe();
    api.update(12, { ...body, rowVersion: 'AAAA+/==' }).subscribe();

    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/warehouses/12');
    expect(get.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/warehouses');
    expect(post.request.body).toEqual(body);
    expect(post.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/warehouses/12');
    expect(put.request.body.rowVersion).toBe('AAAA+/==');
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('calls the sub-warehouse and lookup endpoints', () => {
    api.subWarehouses(7).subscribe();
    api.parentWarehouses().subscribe();
    api.employees().subscribe();
    api.countries().subscribe();
    api.states('US A').subscribe();

    http.expectOne('/api/warehouses/7/sub-warehouses').flush([]);
    http.expectOne('/api/warehouses/lookups/parent-warehouses').flush([]);
    http.expectOne('/api/warehouses/lookups/employees').flush([]);
    http.expectOne('/api/warehouses/lookups/countries').flush([]);
    const states = http.expectOne((r) => r.url === '/api/warehouses/lookups/states');
    expect(states.request.params.get('country')).toBe('US A');
    states.flush([]);
  });
});
