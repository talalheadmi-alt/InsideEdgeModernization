import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { EmployeePhoneNumbersApiService } from './employee-phone-numbers-api.service';

describe('EmployeePhoneNumbersApiService', () => {
  let api: EmployeePhoneNumbersApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(EmployeePhoneNumbersApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists employees with the legacy filters', () => {
    api.employees({ page: 2, pageSize: 25, employeeType: 'TECH', region: 4, activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-phone-numbers');
    expect(request.request.params.toString()).toBe('page=2&pageSize=25&employeeType=TECH&region=4&activeOnly=true');
    request.flush({ items: [], page: 2, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('lists one employee by id', () => {
    api.employees({ page: 1, pageSize: 25, employeeId: 7 }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-phone-numbers');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25&employeeId=7');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('searches employees by the start of the last name', () => {
    api.searchByLastName(' do ').subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-phone-numbers/employees/search');
    expect(request.request.params.get('lastName')).toBe('do');
    request.flush([]);
  });

  it('reads, adds, changes and deletes phones with errors handled by the dialog', () => {
    const body = { typeCode: 'WRK', number: '9495551234', extension: null, carrierId: null, priority: null };
    api.phones(7).subscribe();
    api.create(7, body).subscribe();
    api.update(7, 11, { ...body, rowVersion: 'AAAA' }).subscribe();
    api.delete(7, 11).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/employee-phone-numbers/7/phones');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/employee-phone-numbers/7/phones');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/employee-phone-numbers/7/phones/11');
    const del = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/employee-phone-numbers/7/phones/11');
    [get, post, put, del].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body.rowVersion).toBe('AAAA');
    [get, post, put].forEach((r) => r.flush({}));
    del.flush(null);
  });

  it('calls the lookup endpoints', () => {
    api.employeeTypes().subscribe();
    api.regions().subscribe();
    api.phoneTypes().subscribe();
    api.carriers().subscribe();
    ['employee-types', 'regions', 'phone-types', 'carriers'].forEach((name) => http.expectOne(`/api/employee-phone-numbers/lookups/${name}`).flush([]));
  });
});
