import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { TrucksApiService } from './trucks-api.service';
import { TruckCreateRequest, TruckMaintenanceSaveRequest } from './trucks.models';

describe('TrucksApiService', () => {
  let api: TrucksApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(TrucksApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists with paging, the legacy search mode, sort and the active filter', () => {
    api.list({ page: 2, pageSize: 50, searchBy: 'vin', search: ' 1gc ', sortBy: 'vin', desc: true, activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/trucks');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&searchBy=vin&search=1gc&sortBy=vin&desc=true&activeOnly=true');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('sends no search mode without a search text', () => {
    api.list({ page: 1, pageSize: 25, searchBy: 'employeeId', search: '  ' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/trucks');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('reads, creates and updates with errors handled by the dialog', () => {
    const body = { vin: 'VIN1', mileage: 10 } as TruckCreateRequest;
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/trucks/5');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/trucks');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/trucks/5');
    [get, post, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body.rowVersion).toBe('AAAA');
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('reads the history, the options and the employee lookups', () => {
    api.history(5).subscribe();
    api.options().subscribe();
    api.employees(' smi ').subscribe();
    api.employees('').subscribe();
    api.employee(700).subscribe();
    http.expectOne('/api/trucks/5/history').flush([]);
    http.expectOne('/api/trucks/options').flush({ maintenancePermission: 'Update' });
    const search = http.expectOne((r) => r.url === '/api/trucks/lookups/employees' && r.params.get('search') === 'smi');
    expect(search.request.method).toBe('GET');
    search.flush([]);
    http.expectOne((r) => r.url === '/api/trucks/lookups/employees' && !r.params.has('search')).flush([]);
    http.expectOne('/api/trucks/lookups/employees/700').flush({});
  });

  it('saves maintenance records by their date key and deletes with the row version in If-Match', () => {
    const body = { maintenanceDate: '2026-12-01T00:00:00' } as TruckMaintenanceSaveRequest;
    api.maintenance(5).subscribe();
    api.createMaintenance(5, body).subscribe();
    api.updateMaintenance(5, '2026-12-01T15:30:00.997', body).subscribe();
    api.deleteMaintenance(5, '2026-12-01T15:30:00.997', 'AAAAAAAAB9E=').subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/trucks/5/maintenance').flush([]);
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/trucks/5/maintenance').flush({});
    http.expectOne((r) => r.method === 'PUT' && r.url === '/api/trucks/5/maintenance/2026-12-01T15%3A30%3A00.997').flush({});
    const remove = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/trucks/5/maintenance/2026-12-01T15%3A30%3A00.997');
    expect(remove.request.headers.get('If-Match')).toBe('AAAAAAAAB9E=');
    remove.flush(null);
  });
});
