import { InjectionToken } from '@angular/core';

/** Base path of the InsideEdge API. The portal is served from the same origin, so this is relative. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => '/api',
});

/** Product name used in page titles. */
export const APP_NAME = 'InsidEdge';
