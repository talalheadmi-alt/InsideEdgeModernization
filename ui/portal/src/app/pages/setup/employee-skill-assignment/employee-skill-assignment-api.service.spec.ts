import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { EmployeeSkillAssignmentApiService } from './employee-skill-assignment-api.service';

describe('EmployeeSkillAssignmentApiService', () => {
  let api: EmployeeSkillAssignmentApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(EmployeeSkillAssignmentApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists the assignments with the legacy filters and paging', () => {
    api.assignments({ page: 2, pageSize: 50, dispatchZone: 12, region: 4, employeeType: 'TECH', skillCode: 'CAB' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-skill-assignment/assignments');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&dispatchZone=12&region=4&employeeType=TECH&skillCode=CAB');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('lists the assignments of one employee', () => {
    api.assignments({ page: 1, pageSize: 50, employeeId: 7 }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-skill-assignment/assignments');
    expect(request.request.params.toString()).toBe('page=1&pageSize=50&employeeId=7');
    request.flush({ items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('lists the employees without a skill', () => {
    api.candidates({ employeeType: 'TECH', skillCode: 'CAB' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employee-skill-assignment/candidates');
    expect(request.request.params.toString()).toBe('employeeType=TECH&skillCode=CAB');
    request.flush([]);
  });

  it('saves the changes as one request with errors handled by the caller', () => {
    api.save({ changes: [{ mode: 'D', employeeId: 7, skillCode: 'CAB', rowVersion: 'AAAA' }] }).subscribe();
    const request = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/employee-skill-assignment/assignments');
    expect(request.request.body.changes[0]).toEqual({ mode: 'D', employeeId: 7, skillCode: 'CAB', rowVersion: 'AAAA' });
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ added: 0, updated: 0, deleted: 1 });
  });

  it('searches and reads employees', () => {
    api.searchByLastName(' do ').subscribe();
    api.employee(7).subscribe();
    const search = http.expectOne((r) => r.url === '/api/employee-skill-assignment/employees/search');
    expect(search.request.params.get('lastName')).toBe('do');
    search.flush([]);
    http.expectOne('/api/employee-skill-assignment/employees/7').flush({});
  });

  it('calls the lookup endpoints', () => {
    api.skills().subscribe();
    api.proficiencies().subscribe();
    api.employeeTypes().subscribe();
    api.regions().subscribe();
    api.dispatchZones().subscribe();
    ['skills', 'proficiencies', 'employee-types', 'regions', 'dispatch-zones'].forEach((name) =>
      http.expectOne(`/api/employee-skill-assignment/lookups/${name}`).flush([]),
    );
  });
});
