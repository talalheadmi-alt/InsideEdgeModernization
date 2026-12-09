import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../../core/http/http-context';
import { ClientInventoryApiService } from './client-inventory-api.service';
import { ClientInventoryReportRequest } from './client-inventory.models';

describe('ClientInventoryApiService', () => {
  const base = '/api/automated-reports/client-inventory';
  let api: ClientInventoryApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ClientInventoryApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists with paging and search', () => {
    api.list({ page: 1, pageSize: 25, search: ' ops ', activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === base);
    expect(request.request.params.toString()).toBe('page=1&pageSize=25&search=ops&activeOnly=true');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('creates, updates and deletes with the row version in If-Match', () => {
    const body = { clientId: 19 } as ClientInventoryReportRequest;
    api.create(body).subscribe();
    api.update(3, { ...body, rowVersion: 'AAA=' }).subscribe();
    api.delete(3, 'AAA=').subscribe();
    const post = http.expectOne((r) => r.method === 'POST' && r.url === base);
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === `${base}/3`);
    const del = http.expectOne((r) => r.method === 'DELETE' && r.url === `${base}/3`);
    expect(del.request.headers.get('If-Match')).toBe('"AAA="');
    [post, put, del].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    [post, put, del].forEach((r) => r.flush({}));
  });

  it('calls the lookups', () => {
    api.options().subscribe();
    api.clients().subscribe();
    api.contracts(19).subscribe();
    api.serialAttributes().subscribe();
    api.reportTypes().subscribe();
    api.shortageTypes().subscribe();
    api.frequencies().subscribe();
    api.formats().subscribe();
    for (const name of ['options', 'clients', 'serial-attributes', 'report-types', 'shortage-types', 'frequencies', 'formats']) {
      http.expectOne(`${base}/lookups/${name}`).flush([]);
    }
    const contracts = http.expectOne((r) => r.url === `${base}/lookups/contracts`);
    expect(contracts.request.params.get('clientId')).toBe('19');
    contracts.flush([]);
  });
});
