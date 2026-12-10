import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { EmployeesApiService } from './employees-api.service';
import { CreateEmployeeRequest, UpdateEmployeeRequest } from './employees.models';

describe('EmployeesApiService', () => {
  let api: EmployeesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(EmployeesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches with paging, the legacy search fields, the active filter and the sort', () => {
    api.list({ page: 2, pageSize: 50, lastName: ' smi ', firstName: 'jo', lanId: ' jd ', activeOnly: true, sortBy: 'hireDate', desc: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employees');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&lastName=smi&firstName=jo&lanId=jd&activeOnly=true&sortBy=hireDate&desc=true');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('searches one employee by id', () => {
    api.list({ page: 1, pageSize: 25, employeeId: 10212 }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/employees');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25&employeeId=10212');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('reads, creates and updates an employee with errors handled by the dialog', () => {
    const body = { lastName: 'DOE' } as CreateEmployeeRequest;
    api.get(7).subscribe();
    api.create(body).subscribe();
    api.update(7, { lastName: 'DOE', rowVersion: 'AAAA' } as UpdateEmployeeRequest).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/employees/7');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/employees');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/employees/7');
    [get, post, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body.rowVersion).toBe('AAAA');
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('reads the history, resets the password and reads the options', () => {
    api.history(7).subscribe();
    api.resetPassword(7).subscribe();
    api.options().subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/employees/7/history').flush([]);
    const reset = http.expectOne((r) => r.method === 'POST' && r.url === '/api/employees/7/reset-password');
    expect(reset.request.body).toBeNull();
    reset.flush({ employeeId: 7, emailAddress: 'a@b.com' });
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/employees/options').flush({ addressPermission: 'Update' });
  });

  it('reads every lookup of the form from the employee routes', () => {
    api.employeeTypes().subscribe();
    api.employmentTypes().subscribe();
    api.titles().subscribe();
    api.departments().subscribe();
    api.offices().subscribe();
    api.regions().subscribe();
    api.dispatchZones().subscribe();
    api.gpsSources().subscribe();
    api.reasonCodes().subscribe();
    api.countries().subscribe();
    api.phoneTypes().subscribe();
    api.carriers().subscribe();
    api.skills().subscribe();
    api.proficiencies().subscribe();
    api.creditCardTypes().subscribe();
    for (const name of [
      'employee-types',
      'employment-types',
      'titles',
      'departments',
      'offices',
      'regions',
      'dispatch-zones',
      'gps-sources',
      'reason-codes',
      'countries',
      'phone-types',
      'carriers',
      'skills',
      'proficiencies',
      'credit-card-types',
    ]) {
      http.expectOne(`/api/employees/lookups/${name}`).flush([]);
    }
  });

  it('searches Reports To and the states of a country', () => {
    api.reportsTo(' smith, jo ').subscribe();
    api.reportsTo('').subscribe();
    api.states('US').subscribe();
    const named = http.expectOne((r) => r.url === '/api/employees/lookups/reports-to' && r.params.has('search'));
    expect(named.request.params.get('search')).toBe('smith, jo');
    named.flush([]);
    http.expectOne((r) => r.url === '/api/employees/lookups/reports-to' && !r.params.has('search')).flush([]);
    const states = http.expectOne((r) => r.url === '/api/employees/lookups/states');
    expect(states.request.params.get('country')).toBe('US');
    states.flush([]);
  });

  it('saves the phone numbers of the employee under the employee routes', () => {
    const body = { typeCode: 'CEL', number: '9495551234', extension: null, carrierId: null, priority: null };
    api.phones(7).subscribe();
    api.createPhone(7, body).subscribe();
    api.updatePhone(7, 11, { ...body, rowVersion: 'rv' }).subscribe();
    api.deletePhone(7, 11).subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/employees/7/phones').flush({ employee: {}, phones: [] });
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/employees/7/phones').flush({});
    http.expectOne((r) => r.method === 'PUT' && r.url === '/api/employees/7/phones/11').flush({});
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/employees/7/phones/11').flush(null);
  });

  it('removes a skill and a credit card with the row version in If-Match', () => {
    api.skillsOf(7).subscribe();
    api.addSkill(7, { skillCode: 'ELE', proficiency: 1 }).subscribe();
    api.updateSkill(7, 'ELE', { skillCode: 'NET', proficiency: 2, rowVersion: 'rv1' }).subscribe();
    api.removeSkill(7, 'ELE', 'rv1').subscribe();
    api.creditCards(7).subscribe();
    api.addCreditCard(7, { creditCardTypeCode: 'MC', creditCardNumber: '5500', expireDate: '2027-01-31T00:00:00' }).subscribe();
    api.updateCreditCard(7, 'MC', { creditCardNumber: '5500', expireDate: '2028-01-31T00:00:00', rowVersion: 'rv2' }).subscribe();
    api.removeCreditCard(7, 'MC', 'rv2').subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/employees/7/skills').flush([]);
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/employees/7/skills').flush({});
    http.expectOne((r) => r.method === 'PUT' && r.url === '/api/employees/7/skills/ELE').flush({});
    const skill = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/employees/7/skills/ELE');
    expect(skill.request.headers.get('If-Match')).toBe('rv1');
    skill.flush(null);
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/employees/7/credit-cards').flush([]);
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/employees/7/credit-cards').flush({});
    const update = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/employees/7/credit-cards/MC');
    expect(update.request.body.rowVersion).toBe('rv2');
    update.flush({});
    const card = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/employees/7/credit-cards/MC');
    expect(card.request.headers.get('If-Match')).toBe('rv2');
    card.flush(null);
  });
});
