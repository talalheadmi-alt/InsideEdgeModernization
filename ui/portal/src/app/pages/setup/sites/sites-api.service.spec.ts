import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { SitesApiService } from './sites-api.service';
import { SiteContactSaveRequest, SiteSaveRequest } from './sites.models';

describe('SitesApiService', () => {
  let api: SitesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(SitesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches by one legacy Search By option with paging and sort, the page showing the errors', () => {
    api.search({ searchBy: 'siteName', search: ' BURL ', page: 2, pageSize: 50, sortBy: 'siteName', desc: true }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/sites');
    expect(request.request.params.toString()).toBe('searchBy=siteName&search=BURL&page=2&pageSize=50&sortBy=siteName&desc=true');
    expect(request.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    request.flush({ items: [], page: 2, pageSize: 50, totalCount: 0, totalPages: 0 });
  });

  it('sends no sort when none is chosen', () => {
    api.search({ searchBy: 'siteId', search: '645124', page: 1, pageSize: 25 }).subscribe();
    const request = http.expectOne((r) => r.url === '/api/sites');
    expect(request.request.params.toString()).toBe('searchBy=siteId&search=645124&page=1&pageSize=25');
    request.flush({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 });
  });

  it('reads, creates and updates a site with errors handled by the dialog', () => {
    const body = { siteName: 'ACME' } as SiteSaveRequest;
    api.get(5).subscribe();
    api.create(body).subscribe();
    api.update(5, { ...body, rowVersion: 'AAAA' }).subscribe();
    const get = http.expectOne((r) => r.method === 'GET' && r.url === '/api/sites/5');
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/sites');
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/sites/5');
    [get, post, put].forEach((r) => expect(r.request.context.get(SKIP_ERROR_TOAST)).toBeTrue());
    expect(put.request.body.rowVersion).toBe('AAAA');
    [get, post, put].forEach((r) => r.flush({}));
  });

  it('loads the lookups of the screen', () => {
    api.options().subscribe();
    api.countries().subscribe();
    api.searchCountries().subscribe();
    api.clients().subscribe();
    api.clientCodes().subscribe();
    api.clientCodes(' 6388 ').subscribe();
    api.lookupZip('92618', 'US').subscribe();
    http.expectOne('/api/sites/options').flush({ editLockedSitesPermission: 'None' });
    http.expectOne('/api/sites/lookups/countries').flush([]);
    http.expectOne('/api/sites/lookups/search-countries').flush([]);
    http.expectOne('/api/sites/lookups/clients').flush([]);
    const codes = http.match((r) => r.url === '/api/sites/lookups/client-codes');
    expect(codes.map((r) => r.request.params.toString())).toEqual(['', 'clientUid=6388']);
    codes.forEach((r) => r.flush({ statuses: [], types: [], businesses: [] }));
    const zip = http.expectOne((r) => r.url === '/api/sites/lookups/zip');
    expect(zip.request.params.toString()).toBe('zip=92618&country=US');
    expect(zip.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    zip.flush({ zip: '92618', cities: [] });
  });

  it('reads and writes the site contacts', () => {
    const body = { contactFirstName: 'JOHN' } as SiteContactSaveRequest;
    api.contacts(5).subscribe();
    api.contact(5, 9).subscribe();
    api.contactTypes().subscribe();
    api.createContact(5, body).subscribe();
    api.updateContact(5, 9, { ...body, rowVersion: 'BBBB' }).subscribe();
    api.deleteContact(5, 9).subscribe();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/sites/5/contacts').flush([]);
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/sites/5/contacts/9').flush({});
    http.expectOne('/api/sites/lookups/contact-types').flush([]);
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/sites/5/contacts').flush({});
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/sites/5/contacts/9');
    expect(put.request.body.rowVersion).toBe('BBBB');
    put.flush({});
    const remove = http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/sites/5/contacts/9');
    expect(remove.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    remove.flush(null);
  });

  it('reads, saves and deletes the site comment and reads the site history', () => {
    api.comment(5).subscribe();
    api.saveComment(5, { comments: 'Gate code 1234', rowVersion: 'CCCC' }).subscribe();
    api.deleteComment(5).subscribe();
    api.history(5).subscribe();
    const read = http.expectOne((r) => r.method === 'GET' && r.url === '/api/sites/5/comments');
    expect(read.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    read.flush({ siteId: 5 });
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/sites/5/comments');
    expect(put.request.body).toEqual({ comments: 'Gate code 1234', rowVersion: 'CCCC' });
    put.flush({ siteId: 5 });
    http.expectOne((r) => r.method === 'DELETE' && r.url === '/api/sites/5/comments').flush(null);
    const history = http.expectOne((r) => r.method === 'GET' && r.url === '/api/sites/5/history');
    expect(history.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    history.flush([]);
  });
});
