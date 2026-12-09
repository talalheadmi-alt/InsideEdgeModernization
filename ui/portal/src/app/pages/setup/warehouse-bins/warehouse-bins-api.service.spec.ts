import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { WarehouseBinsApiService } from './warehouse-bins-api.service';

describe('WarehouseBinsApiService', () => {
  let api: WarehouseBinsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(WarehouseBinsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists with the warehouse and rack filters', () => {
    api.list({ page: 1, pageSize: 25, sortBy: 'whseId', activeOnly: true, whseId: 4, rack: 'A' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/warehouse-bins');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25&sortBy=whseId&activeOnly=true&whseId=4&rack=A');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('encodes every key segment of one bin', () => {
    const key = { whseId: 4, rack: '#', upright: 0, shelf: '/' };
    api.get(key).subscribe();
    api.update(key, { comments: null, activeInd: 'Y', rowVersion: 'rv==' }).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/warehouse-bins/4/%23/0/%2F');
    expect(get.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/warehouse-bins/4/%23/0/%2F');
    expect(put.request.body).toEqual({ comments: null, activeInd: 'Y', rowVersion: 'rv==' });
    get.flush({});
    put.flush({});
  });

  it('creates a bin', () => {
    const body = { whseId: 4, rack: 'A', upright: 1, shelf: 'B', comments: null, activeInd: 'Y' as const };
    api.create(body).subscribe();
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/warehouse-bins');
    expect(post.request.body).toEqual(body);
    expect(post.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    post.flush({});
  });

  it('calls the lookups, always passing rack and upright for bin locations', () => {
    api.warehouses().subscribe();
    api.racks().subscribe();
    api.uprights().subscribe();
    api.shelves().subscribe();
    api.binLocations('A', 0).subscribe();
    http.expectOne('/api/warehouse-bins/lookups/warehouses').flush([]);
    http.expectOne('/api/warehouse-bins/lookups/racks').flush([]);
    http.expectOne('/api/warehouse-bins/lookups/uprights').flush([]);
    http.expectOne('/api/warehouse-bins/lookups/shelves').flush([]);
    const locations = http.expectOne((r) => r.url === '/api/warehouse-bins/lookups/bin-locations');
    expect(locations.request.params.toString()).toBe('rack=A&upright=0');
    locations.flush([]);
  });
});
