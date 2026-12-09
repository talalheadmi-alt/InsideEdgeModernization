import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { RolePermissionsApiService } from './role-permissions-api.service';

describe('RolePermissionsApiService', () => {
  let api: RolePermissionsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(RolePermissionsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the roles and the permissions of one role', () => {
    api.roles().subscribe();
    api.get(3).subscribe();
    http.expectOne('/api/role-permissions/roles').flush([]);
    const get = http.expectOne('/api/role-permissions/3');
    expect(get.request.context.get(SKIP_ERROR_TOAST)).toBeTrue();
    get.flush({ roleId: 3, roleName: 'X', menus: [], operations: [] });
  });

  it('saves the changed rows together', () => {
    api.save(3, [{ operId: 5, permission: 'V', rowVersion: 'AAAA' }]).subscribe();
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/role-permissions/3');
    expect(put.request.body).toEqual({ changes: [{ operId: 5, permission: 'V', rowVersion: 'AAAA' }] });
    put.flush({ updated: 1 });
  });
});
