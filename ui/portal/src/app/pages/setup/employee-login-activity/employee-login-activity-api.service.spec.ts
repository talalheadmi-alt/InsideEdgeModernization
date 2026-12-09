import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { EmployeeLoginActivityApiService } from './employee-login-activity-api.service';

describe('EmployeeLoginActivityApiService', () => {
  let api: EmployeeLoginActivityApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(EmployeeLoginActivityApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches with paging, activity type and the date range', () => {
    api.search({ page: 2, pageSize: 50, employeeId: 7, activityType: 'FL', startDate: '2026-11-01', endDate: '2026-11-30' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-login-activity');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&employeeId=7&activityType=FL&startDate=2026-11-01&endDate=2026-11-30');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('leaves out the filters that are not set', () => {
    api.search({ page: 1, pageSize: 50 }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-login-activity');
    expect(request.request.params.toString()).toBe('page=1&pageSize=50');
    request.flush({ items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('searches employees and reads one', () => {
    api.searchEmployees(' do ').subscribe();
    api.employee(7).subscribe();
    const search = http.expectOne((r) => r.url === '/api/employee-login-activity/employees/search');
    expect(search.request.params.get('lastName')).toBe('do');
    search.flush([]);
    http.expectOne('/api/employee-login-activity/employees/7').flush({});
  });

  it('resets a password with a POST that has no body and errors handled by the dialog', () => {
    api.resetPassword(7).subscribe();
    const request = http.expectOne((r) => r.method === 'POST' && r.url === '/api/employee-login-activity/employees/7/reset-password');
    expect(request.request.body).toBeNull();
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ employeeId: 7, emailAddress: 'jdoe@acuative.com' });
  });

  it('reads the activity types', () => {
    api.activityTypes().subscribe();
    http.expectOne('/api/employee-login-activity/lookups/activity-types').flush([]);
  });
});
