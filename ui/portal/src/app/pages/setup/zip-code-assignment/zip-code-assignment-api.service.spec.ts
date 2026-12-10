import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { ZipCodeAssignmentApiService } from './zip-code-assignment-api.service';

describe('ZipCodeAssignmentApiService', () => {
  const root = '/api/zip-code-assignment';
  let api: ZipCodeAssignmentApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ZipCodeAssignmentApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the lists of the country and the state', () => {
    api.states('CA').subscribe();
    api.areaCodes('US', 'TX').subscribe();
    api.counties('TX').subscribe();
    api.cities('CA', 'ON').subscribe();

    const states = http.expectOne((r) => r.url === `${root}/lookups/states`);
    expect(states.request.params.toString()).toBe('country=CA');
    expect(states.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    states.flush([]);
    expect(http.expectOne((r) => r.url === `${root}/lookups/area-codes`).request.params.toString()).toBe('country=US&state=TX');
    expect(http.expectOne((r) => r.url === `${root}/lookups/counties`).request.params.toString()).toBe('state=TX');
    expect(http.expectOne((r) => r.url === `${root}/lookups/cities`).request.params.toString()).toBe('country=CA&state=ON');
  });

  it('searches technicians and reads one', () => {
    api.technicians(' 101 ').subscribe();
    api.technician(10154).subscribe();

    expect(http.expectOne((r) => r.url === `${root}/technicians`).request.params.get('search')).toBe('101');
    http.expectOne(`${root}/technicians/10154`).flush({ employeeId: 10154, employeeName: 'DOE, JOHN' });
  });

  it('pages and sorts the zip codes of a technician on the server', () => {
    api.assigned(7, 'US', { page: 2, pageSize: 50, sort: 'county', descending: true }).subscribe();
    api.assigned(7, 'CA', { page: 1, pageSize: 25 }).subscribe();

    const requests = http.match((r) => r.url === `${root}/technicians/7/zip-codes`);
    expect(requests.map((r) => r.request.params.toString())).toEqual([
      'country=US&page=2&pageSize=50&sort=county&descending=true',
      'country=CA&page=1&pageSize=25',
    ]);
    requests.forEach((r) => r.flush({ items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 }));
  });

  it('posts the retrieve, assign, reassign and erase requests', () => {
    const filter = { country: 'US' as const, option: 'state' as const, states: ['TX'] };
    api.search({ filter, page: 1, pageSize: 50 }).subscribe();
    api.assign(7, { filter, selectAll: true }).subscribe();
    api.reassign(7, { newEmployeeId: 9, rowVersion: 'AAAAAAAAB9E=' }).subscribe();
    api.erase(7, { entireAssignment: true, filter: { country: 'CA' } }).subscribe();

    expect(http.expectOne((r) => r.method === 'POST' && r.url === `${root}/zip-codes/search`).request.body).toEqual({ filter, page: 1, pageSize: 50 });
    const assign = http.expectOne((r) => r.method === 'POST' && r.url === `${root}/technicians/7/zip-codes/assign`);
    expect(assign.request.body).toEqual({ filter, selectAll: true });
    expect(assign.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    expect(http.expectOne(`${root}/technicians/7/zip-codes/reassign`).request.body).toEqual({ newEmployeeId: 9, rowVersion: 'AAAAAAAAB9E=' });
    expect(http.expectOne(`${root}/technicians/7/zip-codes/erase`).request.body).toEqual({ entireAssignment: true, filter: { country: 'CA' } });
  });

  it('reads and assigns the unassigned zip codes; All Column sends no filter', () => {
    api.unassigned({ country: 'US', column: 'all', operator: 'eq', value: 'x', page: 1, pageSize: 50 }).subscribe();
    api.unassigned({ country: 'US', column: 'zone', operator: 'ge', value: '4', page: 2, pageSize: 25 }).subscribe();
    api.assignUnassigned({ country: 'US', zipCodes: [{ zip: '75001', state: 'TX', fips: '48113', employeeId: 7 }] }).subscribe();

    const reads = http.match((r) => r.url === `${root}/unassigned`);
    expect(reads.map((r) => r.request.params.toString())).toEqual([
      'country=US&page=1&pageSize=50',
      'country=US&page=2&pageSize=25&column=zone&operator=ge&value=4',
    ]);
    reads.forEach((r) => r.flush({ items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 }));
    expect(http.expectOne(`${root}/unassigned/assign`).request.body.zipCodes[0]).toEqual({ zip: '75001', state: 'TX', fips: '48113', employeeId: 7 });
  });

  it('reads the popup permission', () => {
    api.options().subscribe((options) => expect(options.unassignedZipCodePermission).toBe('View'));
    http.expectOne(`${root}/options`).flush({ unassignedZipCodePermission: 'View' });
  });
});
