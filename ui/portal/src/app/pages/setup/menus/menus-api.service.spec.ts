import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { MenusApiService } from './menus-api.service';

describe('MenusApiService', () => {
  let api: MenusApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(MenusApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists the menus and the parent list', () => {
    api.list().subscribe();
    api.parents().subscribe();
    http.expectOne('/api/menus').flush([]);
    http.expectOne('/api/menus/lookups/parents').flush([]);
  });

  it('reads, creates, updates and deletes with errors handled by the screen', () => {
    const body = { menuName: 'Trucks', menuDesc: null, displayMenuName: 'Trucks', parentMenuId: 58, activeInd: 'Y' as const, displayInd: 'Y' as const };
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    api.delete(5).subscribe();
    const requests = [
      http.expectOne((r) => r.method === 'GET' && r.url === '/api/menus/5'),
      http.expectOne((r) => r.method === 'POST' && r.url === '/api/menus'),
      http.expectOne((r) => r.method === 'PUT' && r.url === '/api/menus/5'),
      http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/menus/5'),
    ];
    requests.forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(requests[1].request.body.parentMenuId).toBe(58);
    requests.forEach((r) => r.flush({}));
  });
});
