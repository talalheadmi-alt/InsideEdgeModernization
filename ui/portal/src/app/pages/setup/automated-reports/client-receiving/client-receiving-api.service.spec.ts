import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ClientReceivingApiService } from './client-receiving-api.service';
import { ClientReceivingReportRequest } from './client-receiving.models';

describe('ClientReceivingApiService', () => {
  const base = '/api/automated-reports/client-receiving';
  let api: ClientReceivingApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ClientReceivingApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists, creates, updates and deletes', () => {
    const body = { clientId: 19 } as ClientReceivingReportRequest;
    api.list({ page: 2, pageSize: 50 }).subscribe();
    api.create(body).subscribe();
    api.update(4, { ...body, rowVersion: 'BBB=' }).subscribe();
    api.delete(4, 'BBB=').subscribe();
    const list = http.expectOne((r) => r.method === 'GET' && r.url === base);
    expect(list.request.params.toString()).toBe('page=2&pageSize=50');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === base);
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === `${base}/4`);
    expect(put.request.body.rowVersion).toBe('BBB=');
    const del = http.expectOne((r) => r.method === 'DELETE' && r.url === `${base}/4`);
    expect(del.request.headers.get('If-Match')).toBe('"BBB="');
    [list, post, put, del].forEach((r) => r.flush({}));
  });

  it('reads the sub-clients and contracts of a client', () => {
    api.subclients(19).subscribe();
    api.contracts(19).subscribe();
    const subclients = http.expectOne((r) => r.url === `${base}/lookups/subclients`);
    const contracts = http.expectOne((r) => r.url === `${base}/lookups/contracts`);
    expect(subclients.request.params.get('clientId')).toBe('19');
    expect(contracts.request.params.get('clientId')).toBe('19');
    [subclients, contracts].forEach((r) => r.flush([]));
  });
});
