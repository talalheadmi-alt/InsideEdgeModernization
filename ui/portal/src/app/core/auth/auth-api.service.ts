import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { backgroundRequest, handledErrors } from '../http/http-context';
import { AuthResponse, ChangePasswordRequest, CurrentUserResponse, LoginRequest } from './auth.models';

/** HTTP calls of /api/auth and /api/me. Callers handle the errors of the sign-in flows themselves. */
@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/auth/login`, request, { context: handledErrors() });
  }

  refresh(refreshToken: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/auth/refresh`, { refreshToken }, { context: backgroundRequest(handledErrors()) });
  }

  logout(refreshToken: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/auth/logout`, { refreshToken }, { context: handledErrors() });
  }

  logoutAll(): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/auth/logout-all`, {}, { context: handledErrors() });
  }

  changePassword(request: ChangePasswordRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.baseUrl}/auth/change-password`, request, { context: handledErrors() });
  }

  forgotPassword(employeeId: number): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/auth/forgot-password`, { employeeId }, { context: handledErrors() });
  }

  me(): Observable<CurrentUserResponse> {
    return this.http.get<CurrentUserResponse>(`${this.baseUrl}/me`);
  }
}
