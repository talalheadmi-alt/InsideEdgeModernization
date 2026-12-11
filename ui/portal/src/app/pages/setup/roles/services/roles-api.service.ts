import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../core/http/http-context';
import { RoleCreateRequest, RoleDto, RoleUpdateRequest } from '../models/roles.models';

/** HTTP calls of the Role Master screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class RolesApiService extends PagedEntityApiService<{ dto: RoleDto; key: number; create: RoleCreateRequest; update: RoleUpdateRequest }> {
  constructor() {
    super('roles');
  }

  delete(roleId: number): Observable<void> {
    return this.http.delete<void>(this.itemUrl(roleId), { context: handledErrors() });
  }
}
