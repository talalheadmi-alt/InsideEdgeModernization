import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { ManufacturersApiService } from './manufacturers-api.service';
import { ManufacturerCreateRequest } from './manufacturers.models';

describe('ManufacturersApiService', () => {
  let api: ManufacturersApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ManufacturersApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists with paging, search, sort and the active filter', () => {
    api.list({ page: 2, pageSize: 50, search: ' tcl ', sortBy: 'manufName', desc: true, activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/manufacturers');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&search=tcl&sortBy=manufName&desc=true&activeOnly=true');
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('searches one manufacturer by id instead of the text search', () => {
    api.list({ page: 1, pageSize: 25, manufId: 801, search: '801' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/manufacturers');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25&manufId=801');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('reads, creates and updates with errors handled by the dialog', () => {
    const body = { manufName: 'TCL' } as ManufacturerCreateRequest;
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/manufacturers/5');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/manufacturers');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/manufacturers/5');
    [get, post, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body.rowVersion).toBe('AAAA');
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('calls the lookup endpoints', () => {
    api.countries().subscribe();
    api.states('US').subscribe();
    http.expectOne('/api/manufacturers/lookups/countries').flush([]);
    const states = http.expectOne((r) => r.url === '/api/manufacturers/lookups/states');
    expect(states.request.params.get('country')).toBe('US');
    states.flush([]);
  });
});
