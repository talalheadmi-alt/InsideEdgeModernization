import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { RoleEmployeeAssociationApiService } from './role-employee-association-api.service';

describe('RoleEmployeeAssociationApiService', () => {
  let api: RoleEmployeeAssociationApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(RoleEmployeeAssociationApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the roles and lookups', () => {
    api.roles().subscribe();
    api.employeeTypes().subscribe();
    api.employeeTitles().subscribe();
    http.expectOne('/api/role-employee-association/roles').flush([]);
    http.expectOne('/api/role-employee-association/lookups/employee-types').flush([]);
    http.expectOne('/api/role-employee-association/lookups/employee-titles').flush([]);
  });

  it('reads the employees of a role with the optional filter', () => {
    api.employees(3, '', '').subscribe();
    api.employees(3, 'type', 'TECH').subscribe();
    const [all, typed] = http.match((r) => r.url === '/api/role-employee-association/3/employees');
    expect(all.request.params.keys()).toEqual([]);
    expect(typed.request.params.toString()).toBe('filterBy=type&code=TECH');
    expect(typed.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    all.flush({});
    typed.flush({});
  });

  it('saves the added and removed employees together', () => {
    api.save(3, { add: [7], remove: [8] }).subscribe();
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/role-employee-association/3/employees');
    expect(put.request.body).toEqual({ add: [7], remove: [8] });
    put.flush({ added: 1, removed: 1 });
  });
});
