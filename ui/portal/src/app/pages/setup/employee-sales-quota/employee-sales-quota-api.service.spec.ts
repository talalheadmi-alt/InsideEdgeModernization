import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { EmployeeSalesQuotaApiService } from './employee-sales-quota-api.service';
import { SaveEmployeeSalesQuotaRequest } from './employee-sales-quota.models';

describe('EmployeeSalesQuotaApiService', () => {
  let api: EmployeeSalesQuotaApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(EmployeeSalesQuotaApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches employees by the start of the last name', () => {
    api.searchByLastName(' doe ').subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-sales-quota/employees/search');
    expect(request.request.params.get('lastName')).toBe('doe');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush([]);
  });

  it('reads and saves the screen of an employee with errors handled by the page', () => {
    const body: SaveEmployeeSalesQuotaRequest = { commissionPayableIndicator: 'A', employeeRowVersion: 'AAAA', quotas: [], percentages: [] };
    api.get(7).subscribe();
    api.save(7, body).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/employee-sales-quota/employees/7');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/employee-sales-quota/employees/7');
    [get, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body).toEqual(body);
    get.flush({});
    put.flush({});
  });

  it('reads the default percentages', () => {
    api.defaultPercentages().subscribe();
    http.expectOne('/api/employee-sales-quota/lookups/default-percentages').flush([]);
  });
});
