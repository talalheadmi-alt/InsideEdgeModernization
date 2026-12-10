import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { BusinessDataApiService } from './business-data-api.service';

describe('BusinessDataApiService', () => {
  let service: BusinessDataApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(BusinessDataApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets the roots', () => {
    service.roots().subscribe();
    const request = http.expectOne('/api/business-data');
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('gets one root with an encoded name', () => {
    service.root('A B').subscribe();
    const request = http.expectOne('/api/business-data/A%20B');
    expect(request.request.method).toBe('GET');
    request.flush({ name: 'A B', rows: [] });
  });

  it('puts the rows of a root and never deletes', () => {
    const rows = [{ seqNum: '1', displayMember: 'a', valueMember: 'b', comment: '' }];
    service.save('CLNINVFREQ', rows).subscribe();
    const request = http.expectOne('/api/business-data/CLNINVFREQ');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ rows });
    request.flush({ name: 'CLNINVFREQ', rows });
  });
});
