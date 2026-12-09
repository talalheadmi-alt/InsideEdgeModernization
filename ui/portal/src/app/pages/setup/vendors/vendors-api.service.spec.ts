import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { VendorsApiService } from './vendors-api.service';
import { VendorContactSaveRequest, VendorCreateRequest } from './vendors.models';

describe('VendorsApiService', () => {
  let api: VendorsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(VendorsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists with paging, search, sort and the active filter', () => {
    api.list({ page: 2, pageSize: 50, search: ' acme ', sortBy: 'vndrName', desc: true, activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/vendors');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&search=acme&sortBy=vndrName&desc=true&activeOnly=true');
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('searches one vendor by id instead of the text search', () => {
    api.list({ page: 1, pageSize: 25, vndrId: 449279, search: '449279' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/vendors');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25&vndrId=449279');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('reads, creates and updates with errors handled by the dialog', () => {
    const body = { vndrName: 'ACME' } as VendorCreateRequest;
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/vendors/5');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/vendors');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/vendors/5');
    [get, post, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body.rowVersion).toBe('AAAA');
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('finds vendors by employee id or by last name', () => {
    api.findByEmployee({ empId: 10212 }).subscribe();
    api.findByEmployee({ lastName: ' smi ' }).subscribe();
    const byId = http.expectOne((r) => r.url === '/api/vendors/lookups/by-employee' && r.params.has('empId'));
    const byName = http.expectOne((r) => r.url === '/api/vendors/lookups/by-employee' && r.params.has('lastName'));
    expect(byId.request.params.toString()).toBe('empId=10212');
    expect(byName.request.params.toString()).toBe('lastName=smi');
    byId.flush([]);
    byName.flush([]);
  });

  it('removes an employee with its row version in If-Match', () => {
    api.addEmployee(5, 700).subscribe();
    api.removeEmployee(5, 700, 'AAAAAAAAB9E=').subscribe();
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/vendors/5/employees');
    const remove = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/vendors/5/employees/700');
    expect(post.request.body).toEqual({ empId: 700 });
    expect(remove.request.headers.get('If-Match')).toBe('AAAAAAAAB9E=');
    post.flush({});
    remove.flush(null);
  });

  it('saves and deletes vendor contacts', () => {
    const body = { contactFirstName: 'JANE', phones: [] } as unknown as VendorContactSaveRequest;
    api.createContact(5, body).subscribe();
    api.updateContact(5, 100, body).subscribe();
    api.deleteContact(5, 100).subscribe();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/vendors/5/contacts').flush({});
    http.expectOne((r) => r.method === 'PUT' && r.url === '/api/vendors/5/contacts/100').flush({});
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/vendors/5/contacts/100').flush(null);
  });
});
