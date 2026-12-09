import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../../core/config/api.config';
import { handledErrors } from '../../../../core/http/http-context';
import { MenuCreateRequest, MenuMasterDto, MenuOption, MenuUpdateRequest } from '../models/menus.models';

/** HTTP calls of the Menu Master screen. The only place that builds its URLs. */
@Injectable({ providedIn: 'root' })
export class MenusApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/menus`;

  list(): Observable<MenuMasterDto[]> {
    return this.http.get<MenuMasterDto[]>(this.url);
  }

  get(menuId: number): Observable<MenuMasterDto> {
    return this.http.get<MenuMasterDto>(`${this.url}/${encodeURIComponent(menuId)}`, { context: handledErrors() });
  }

  create(body: MenuCreateRequest): Observable<MenuMasterDto> {
    return this.http.post<MenuMasterDto>(this.url, body, { context: handledErrors() });
  }

  update(menuId: number, body: MenuUpdateRequest): Observable<MenuMasterDto> {
    return this.http.put<MenuMasterDto>(`${this.url}/${encodeURIComponent(menuId)}`, body, { context: handledErrors() });
  }

  delete(menuId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${encodeURIComponent(menuId)}`, { context: handledErrors() });
  }

  parents(): Observable<MenuOption[]> {
    return this.http.get<MenuOption[]>(`${this.url}/lookups/parents`);
  }
}
