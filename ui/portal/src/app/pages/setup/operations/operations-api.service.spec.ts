import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { OperationsApiService } from './operations-api.service';

describe('OperationsApiService', () => {
  let api: OperationsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(OperationsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists the operations and the menu list', () => {
    api.list().subscribe();
    api.menus().subscribe();
    http.expectOne('/api/operations').flush([]);
    http.expectOne('/api/operations/lookups/menus').flush([]);
  });

  it('reads, creates, updates and deletes with errors handled by the screen', () => {
    const body = { menuId: 106, operName: 'SiteDelete', activeInd: 'Y' as const };
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    api.delete(5).subscribe();
    const requests = [
      http.expectOne((r) => r.method === 'GET' && r.url === '/api/operations/5'),
      http.expectOne((r) => r.method === 'POST' && r.url === '/api/operations'),
      http.expectOne((r) => r.method === 'PUT' && r.url === '/api/operations/5'),
      http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/operations/5'),
    ];
    requests.forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(requests[2].request.body).toEqual({ ...body, rowVersion: 'AAAA' });
    requests.forEach((r) => r.flush({}));
  });
});
