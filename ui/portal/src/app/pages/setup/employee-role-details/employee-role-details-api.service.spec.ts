import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { EmployeeRoleDetailsApiService } from './employee-role-details-api.service';

describe('EmployeeRoleDetailsApiService', () => {
  let api: EmployeeRoleDetailsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(EmployeeRoleDetailsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches employees by last name and reads an employee and a role tree', () => {
    api.searchEmployees(' doe ').subscribe();
    api.employee(7).subscribe();
    api.roleMenus(3).subscribe();
    const search = http.expectOne((r) => r.url === '/api/employee-role-details/employees/search');
    expect(search.request.params.get('lastName')).toBe('doe');
    const requests = [search, http.expectOne('/api/employee-role-details/employees/7'), http.expectOne('/api/employee-role-details/roles/3/menus')];
    requests.forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    requests.forEach((r) => r.flush([]));
  });

  it('copies the roles of one employee to another', () => {
    api.copyRoles(7, 8).subscribe();
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/employee-role-details/copy');
    expect(post.request.body).toEqual({ fromEmployeeId: 7, toEmployeeId: 8 });
    post.flush({ toEmployeeId: 8, added: 1, alreadyAssigned: 0 });
  });
});
