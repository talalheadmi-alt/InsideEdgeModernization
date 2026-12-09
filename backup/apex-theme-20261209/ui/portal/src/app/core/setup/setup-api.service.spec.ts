import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { makeUser } from '../../testing/auth-testing';
import { makeSchema } from '../../testing/setup-testing';
import { AuthenticatedUser } from '../auth/auth.models';
import { AuthService } from '../auth/auth.service';
import { SKIP_ERROR_TOAST } from '../http/http-context';
import { SetupApiService } from './setup-api.service';

describe('SetupApiService', () => {
  let api: SetupApiService;
  let http: HttpTestingController;
  const user = signal<AuthenticatedUser | null>(null);

  beforeEach(() => {
    user.set(makeUser());
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }],
    });
    api = TestBed.inject(SetupApiService);
    http = TestBed.inject(HttpTestingController);
    TestBed.tick();
  });

  afterEach(() => http.verify());

  it('loads a schema once per user and handles its errors itself', () => {
    api.schema('automated-reports/code-off').subscribe();
    api.schema('Automated-Reports/Code-Off').subscribe();
    const request = http.expectOne('/api/setup/tables/automated-reports/code-off');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush(makeSchema());

    api.schema('automated-reports/code-off').subscribe();
    http.expectNone('/api/setup/tables/automated-reports/code-off');

    // Schemas carry the user's permission: another user loads them again.
    user.set(makeUser({ employeeId: 999 }));
    TestBed.tick();
    api.schema('automated-reports/code-off').subscribe();
    http.expectOne('/api/setup/tables/automated-reports/code-off').flush(makeSchema());
  });

  it('loads a schema again after an error', () => {
    let failed = false;
    api.schema('countries').subscribe({ error: () => (failed = true) });
    http.expectOne('/api/setup/tables/countries').flush({}, { status: 500, statusText: 'Server Error' });
    expect(failed).toBeTrue();

    let title: string | undefined;
    api.schema('countries').subscribe((schema) => (title = schema.title));
    http.expectOne('/api/setup/tables/countries').flush(makeSchema());
    expect(title).toBe('Countries');
  });

  it('sends only the list parameters the API accepts', () => {
    api.list('countries', { page: 2, pageSize: 50, search: '  us ', sortBy: 'countryDesc', desc: true, activeOnly: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/countries');
    expect(request.request.params.keys().sort()).toEqual(['activeOnly', 'desc', 'page', 'pageSize', 'search', 'sortBy']);
    expect(request.request.params.get('search')).toBe('us');
    expect(request.request.params.get('desc')).toBe('true');
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });

    api.list('countries', { page: 1, pageSize: 25, search: ' ', desc: true }).subscribe();
    const plain = http.expectOne((r) => r.url === '/api/countries');
    expect(plain.request.params.keys().sort()).toEqual(['page', 'pageSize']);
    plain.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('addresses records by their key and deletes with If-Match', () => {
    const schema = makeSchema();

    api.get(schema, ['US']).subscribe();
    const get = http.expectOne('/api/countries/US');
    expect(get.request.context.get(SKIP_ERROR_TOAST)).toBeFalse();
    get.flush({});

    api.create(schema, { countryCd: 'US' }).subscribe();
    const post = http.expectOne('/api/countries');
    expect(post.request.method).toBe('POST');
    expect(post.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    post.flush({});

    api.update(schema, ['US'], { countryDesc: 'USA' }).subscribe();
    const put = http.expectOne('/api/countries/US');
    expect(put.request.method).toBe('PUT');
    expect(put.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    put.flush({});

    api.delete(schema, ['US'], 'AAAAAAAAB9E=').subscribe();
    const remove = http.expectOne('/api/countries/US');
    expect(remove.request.method).toBe('DELETE');
    expect(remove.request.headers.get('If-Match')).toBe('"AAAAAAAAB9E="');
    remove.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('searches lookups and resolves one value', () => {
    api.lookups('countries', { search: ' uni ', take: 20 }).subscribe();
    const search = http.expectOne((r) => r.url === '/api/setup/lookups/countries');
    expect(search.request.params.get('search')).toBe('uni');
    expect(search.request.params.get('take')).toBe('20');
    expect(search.request.params.has('value')).toBeFalse();
    search.flush([]);

    api.lookups('countries', { value: 'US' }).subscribe();
    const resolve = http.expectOne((r) => r.url === '/api/setup/lookups/countries');
    expect(resolve.request.params.get('value')).toBe('US');
    resolve.flush([]);
  });
});
