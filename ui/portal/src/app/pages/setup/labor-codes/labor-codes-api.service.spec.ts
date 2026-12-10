import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { LaborCodesApiService } from './labor-codes-api.service';
import { LaborCodeCreateRequest, LaborCodeUpdateRequest } from './labor-codes.models';

describe('LaborCodesApiService', () => {
  let api: LaborCodesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(LaborCodesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists by code or description with paging, the active filter and the sort', () => {
    api.list({ page: 2, pageSize: 50, searchBy: 'description', search: ' install ', activeOnly: true, sortBy: 'listPrice', desc: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/labor-codes');
    expect(request.request.params.toString()).toBe('page=2&pageSize=50&searchBy=description&search=install&activeOnly=true&sortBy=listPrice&desc=true');
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('lists the codes of one labor class without the text search (legacy Labor Class Code)', () => {
    api.list({ page: 1, pageSize: 25, searchBy: 'class', search: 'ignored', laborClassCd: ' IN ' }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/labor-codes');
    expect(request.request.params.toString()).toBe('page=1&pageSize=25&searchBy=class&laborClassCd=IN');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('sends a labor code with a slash as a query value and handles its errors in the dialog', () => {
    const body = { laborDesc: 'X', rowVersion: 'AAAA' } as LaborCodeUpdateRequest;
    api.get('T-BFM-2ND/3RD DAY').subscribe();
    api.create({ laborCd: 'NEW' } as LaborCodeCreateRequest).subscribe();
    api.update('T-BFM-2ND/3RD DAY', body).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/labor-codes/by-code');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/labor-codes');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/labor-codes/by-code');
    expect(get.request.params.get('laborCd')).toBe('T-BFM-2ND/3RD DAY');
    expect(put.request.params.get('laborCd')).toBe('T-BFM-2ND/3RD DAY');
    expect(put.request.body.rowVersion).toBe('AAAA');
    [get, post, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('reads the dropdowns and the options', () => {
    let permission = '';
    api.laborTypes().subscribe();
    api.laborClasses().subscribe();
    api.taxCodes().subscribe();
    api.options().subscribe((options) => (permission = options.laborRatesPermission));
    const lookups = ['labor-types', 'labor-classes', 'tax-codes'].map((name) => http.expectOne(`/api/labor-codes/lookups/${name}`));
    lookups.forEach((request) => expect(request.request.method).toBe('GET'));
    lookups.forEach((request) => request.flush([]));
    http.expectOne('/api/labor-codes/options').flush({ laborRatesPermission: 'View' });
    expect(permission).toBe('View');
  });

  it('reads, saves and copies the labor rates of one contract', () => {
    api.rates(19, 'ATTS001').subscribe();
    api.saveRates({ clientId: 19, contractCd: 'ATTS001', rates: [] }).subscribe();
    api.copyRates({ clientId: 19, contractCd: 'ATTS001', fromClientId: null, fromContractCd: null, useStandardRates: true }).subscribe();
    api.rateClients(' at&t ').subscribe();
    api.rateContracts(19).subscribe();
    const rates = http.expectOne((r) => r.method === 'GET' && r.url === '/api/labor-codes/rates');
    const save = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/labor-codes/rates');
    const copy = http.expectOne((r) => r.method === 'POST' && r.url === '/api/labor-codes/rates/copy');
    const clients = http.expectOne((r) => r.url === '/api/labor-codes/rates/lookups/clients');
    const contracts = http.expectOne((r) => r.url === '/api/labor-codes/rates/lookups/contracts');
    expect(rates.request.params.toString()).toBe('clientId=19&contractCd=ATTS001');
    expect(copy.request.body.useStandardRates).toBeTrue();
    expect(clients.request.params.toString()).toBe('search=at%26t');
    expect(contracts.request.params.toString()).toBe('clientId=19');
    [rates, save, copy].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    [rates, save, copy].forEach((r) => r.flush({}));
    [clients, contracts].forEach((r) => r.flush([]));
  });
});
