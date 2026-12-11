import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedEntityApiService } from '../../../../core/http/entity-api.service';
import { handledErrors } from '../../../../core/http/http-context';
import { MenuCreateRequest, MenuMasterDto, MenuOption, MenuUpdateRequest } from '../models/menus.models';

/** HTTP calls of the Menu Master screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class MenusApiService extends PagedEntityApiService<{ dto: MenuMasterDto; key: number; create: MenuCreateRequest; update: MenuUpdateRequest }> {
  constructor() {
    super('menus');
  }

  delete(menuId: number): Observable<void> {
    return this.http.delete<void>(this.itemUrl(menuId), { context: handledErrors() });
  }

  parents(): Observable<MenuOption[]> {
    return this.http.get<MenuOption[]>(`${this.url}/lookups/parents`);
  }
}
