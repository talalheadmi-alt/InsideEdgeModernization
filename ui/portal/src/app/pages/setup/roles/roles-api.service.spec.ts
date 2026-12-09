import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { RolesApiService } from './roles-api.service';

describe('RolesApiService', () => {
  let api: RolesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(RolesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists the roles', () => {
    api.list().subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/roles').flush([]);
  });

  it('reads, creates, updates and deletes with errors handled by the screen', () => {
    const body = { roleName: 'Billing', roleDesc: null, comments: null, activeInd: 'Y' as const };
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    api.delete(5).subscribe();
    const requests = [
      http.expectOne((r) => r.method === 'GET' && r.url === '/api/roles/5'),
      http.expectOne((r) => r.method === 'POST' && r.url === '/api/roles'),
      http.expectOne((r) => r.method === 'PUT' && r.url === '/api/roles/5'),
      http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/roles/5'),
    ];
    requests.forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(requests[2].request.body.rowVersion).toBe('AAAA');
    requests.forEach((r) => r.flush({}));
  });
});
