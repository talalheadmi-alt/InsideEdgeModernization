import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { ClientSiteLookupsApiService } from './client-site-lookups-api.service';

describe('ClientSiteLookupsApiService', () => {
  let api: ClientSiteLookupsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ClientSiteLookupsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the clients and one client and saves its lists', () => {
    api.clients().subscribe();
    api.get(19, '19-ATTS106').subscribe();
    api.save(19, '19-ATTS106', { statuses: { codes: ['N'], defaultCode: 'N' }, types: null }).subscribe();
    http.expectOne('/api/client-site-lookups/clients').flush([]);
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/client-site-lookups/19/19-ATTS106');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/client-site-lookups/19/19-ATTS106');
    expect(put.request.body).toEqual({ statuses: { codes: ['N'], defaultCode: 'N' }, types: null });
    [get, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    [get, put].forEach((r) => r.flush({}));
  });
});
