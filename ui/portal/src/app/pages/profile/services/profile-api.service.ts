import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../../core/config/api.config';
import { handledErrors } from '../../../core/http/http-context';
import { Profile, UpdateProfileRequest } from '../models/profile.models';

@Injectable({ providedIn: 'root' })
export class ProfileApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  get(): Observable<Profile> {
    return this.http.get<Profile>(`${this.baseUrl}/me/profile`);
  }

  /** The dialog shows its own errors. */
  updatePhones(request: UpdateProfileRequest): Observable<Profile> {
    return this.http.put<Profile>(`${this.baseUrl}/me/profile`, request, { context: handledErrors() });
  }
}
