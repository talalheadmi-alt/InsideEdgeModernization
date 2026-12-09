import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { ShiftTemplatesApiService } from './shift-templates-api.service';
import { ShiftParameterRequest, ShiftTemplateRowRequest } from './shift-templates.models';

describe('ShiftTemplatesApiService', () => {
  let api: ShiftTemplatesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ShiftTemplatesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists technicians with the paging, the Tech Id and the sort', () => {
    api.technicians({ page: 2, pageSize: 25, employeeId: 7, sortBy: 'fullName', desc: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/shift-templates/technicians');
    expect(request.request.params.toString()).toBe('page=2&pageSize=25&employeeId=7&sortBy=fullName&desc=true');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ items: [], page: 2, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('lists every technician in the legacy order without filters', () => {
    api.technicians({ page: 1, pageSize: 25, desc: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/shift-templates/technicians');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('searches technicians by the start of the last name', () => {
    api.searchByLastName(' do ').subscribe();
    const request = http.expectOne((r) => r.url === '/api/shift-templates/technicians/search');
    expect(request.request.params.get('lastName')).toBe('do');
    request.flush([]);
  });

  it('reads a technician and saves its parameter, rows and new templates with errors handled by the screen', () => {
    const parameter: ShiftParameterRequest = {
      travelFromHours: 1.5,
      travelToHours: 1.5,
      travelMaxHours: 3,
      alternateTravelToHours: 1,
      startTime: '08:00',
      endTime: '17:00',
      snapTimeHours: 2,
      overtimeHours: 2,
      costPerKm: 0.25,
      costPerHour: 25,
      costOvertime: 37.5,
      arsValidIndicator: 'Y',
    };
    const row: ShiftTemplateRowRequest = {
      startDate: '2026-04-01T00:00:00',
      endDate: '2026-12-31T00:00:00',
      recurrence: 'MON',
      startTime: '08:00',
      endTime: '17:00',
      travelToHours: 1.5,
      travelFromHours: 1.5,
      travelMaxHours: 3,
      snapTimeHours: 2,
      costPerKm: 0.25,
      costPerHour: 25,
      costOvertime: 37.5,
      alternateTravelToHours: 1,
      overtimeHours: 2,
    };
    api.details(7).subscribe();
    api.createParameter(7, parameter).subscribe();
    api.updateParameter(7, { ...parameter, rowVersion: 'AAAA' }).subscribe();
    api.createTemplate(7, row).subscribe();
    api.updateTemplate(7, 11, { ...row, rowVersion: 'BBBB' }).subscribe();
    api.addTemplate(7, { startDate: '2026-04-01T00:00:00', endDate: '2026-12-31T00:00:00', recurrences: ['MON', 'TUE'] }).subscribe();

    const base = '/api/shift-templates/technicians/7';
    const get = http.expectOne((r) => r.method === 'GET' && r.url === base);
    const postParameter = http.expectOne((r) => r.method === 'POST' && r.url === `${base}/parameter`);
    const putParameter = http.expectOne((r) => r.method === 'PUT' && r.url === `${base}/parameter`);
    const postRow = http.expectOne((r) => r.method === 'POST' && r.url === `${base}/templates`);
    const putRow = http.expectOne((r) => r.method === 'PUT' && r.url === `${base}/templates/11`);
    const add = http.expectOne((r) => r.method === 'POST' && r.url === `${base}/add-template`);
    const all = [get, postParameter, putParameter, postRow, putRow, add];
    all.forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(putParameter.request.body.rowVersion).toBe('AAAA');
    expect(putRow.request.body.rowVersion).toBe('BBBB');
    expect(add.request.body.recurrences).toEqual(['MON', 'TUE']);
    all.forEach((r) => r.flush({}));
  });

  it('reads the active recurrences', () => {
    api.recurrences().subscribe();
    http.expectOne('/api/shift-templates/lookups/recurrences').flush([]);
  });
});
