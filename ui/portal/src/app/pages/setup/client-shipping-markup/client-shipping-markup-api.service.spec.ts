import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { ClientShippingMarkupApiService } from './client-shipping-markup-api.service';

describe('ClientShippingMarkupApiService', () => {
  const base = '/api/client-shipping-markup';
  let api: ClientShippingMarkupApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ClientShippingMarkupApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('addresses a row by client, shipping code and optional contract', () => {
    expect(api.recordUrl({ clientId: 19, shipCd: 'UPS', contractCd: 'ATTS 01' })).toBe(`${base}/19/UPS/ATTS%2001`);
    expect(api.recordUrl({ clientId: 19, shipCd: 'UPS', contractCd: null })).toBe(`${base}/19/UPS`);
  });

  it('reads, creates and updates the markup only', () => {
    api.get({ clientId: 19, shipCd: 'UPS' }).subscribe();
    api.create({ clientId: 19, contractCd: null, shipCd: 'UPS', markupPct: 5 }).subscribe();
    api.update({ clientId: 19, shipCd: 'UPS', contractCd: 'A1' }, { markupPct: 6, rowVersion: 'rv' }).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === `${base}/19/UPS`);
    const post = http.expectOne((r) => r.method === 'POST' && r.url === base);
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === `${base}/19/UPS/A1`);
    expect(put.request.body).toEqual({ markupPct: 6, rowVersion: 'rv' });
    [get, post, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('calls the lookups', () => {
    api.clients().subscribe();
    api.contracts(19).subscribe();
    api.shipMethods().subscribe();
    http.expectOne(`${base}/lookups/clients`).flush([]);
    const contracts = http.expectOne((r) => r.url === `${base}/lookups/contracts`);
    expect(contracts.request.params.get('clientId')).toBe('19');
    contracts.flush([]);
    http.expectOne(`${base}/lookups/ship-methods`).flush([]);
  });
});
