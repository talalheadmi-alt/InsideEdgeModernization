import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { MenuResponse } from './menu.models';

@Injectable({ providedIn: 'root' })
export class MenuApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  menu(): Observable<MenuResponse> {
    return this.http.get<MenuResponse>(`${this.baseUrl}/me/menu`);
  }
}
