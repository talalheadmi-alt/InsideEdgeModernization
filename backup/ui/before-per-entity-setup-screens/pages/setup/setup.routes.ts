import { inject } from '@angular/core';
import { RedirectCommand, ResolveFn, Router, Routes, UrlMatchResult, UrlSegment } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { toApiProblem } from '../../core/http/api-problem';
import { ToastService } from '../../core/services/toast.service';
import { SetupApiService } from '../../core/setup/setup-api.service';
import { SetupTableSchema } from '../../core/setup/setup.models';

/** Matches /setup/{route...} and keeps the slashes of the API route ("automated-reports/code-off"). */
export function setupTableMatcher(segments: UrlSegment[]): UrlMatchResult | null {
  if (segments.length < 2 || segments[0].path !== 'setup') return null;
  const route = segments
    .slice(1)
    .map((segment) => segment.path)
    .join('/');
  return { consumed: segments, posParams: { route: new UrlSegment(route, {}) } };
}

/** Loads the table schema; unknown tables and tables without access go back to the dashboard. */
export const setupSchemaResolver: ResolveFn<SetupTableSchema | RedirectCommand> = (route) => {
  const api = inject(SetupApiService);
  const router = inject(Router);
  const toasts = inject(ToastService);
  const tableRoute = route.paramMap.get('route') ?? '';

  return api.schema(tableRoute).pipe(
    catchError((error: unknown) => {
      const problem = toApiProblem(error);
      if (problem.status === 404) {
        toasts.error('This setup table does not exist.');
      } else if (problem.status === 403) {
        toasts.error("You don't have access to this table.");
      } else if (problem.status !== 401) {
        toasts.error('The table could not be opened. Try again.', { description: problem.traceId ? `Reference: ${problem.traceId}` : undefined });
      }
      return of(new RedirectCommand(router.parseUrl('/')));
    }),
  );
};

export const setupTitleResolver: ResolveFn<string> = (route) =>
  inject(SetupApiService)
    .schema(route.paramMap.get('route') ?? '')
    .pipe(
      map((schema) => schema.title),
      catchError(() => of('Setup')),
    );

export const SETUP_ROUTES: Routes = [
  {
    matcher: setupTableMatcher,
    loadComponent: () => import('./setup-table/setup-table.component').then((m) => m.SetupTableComponent),
    resolve: { schema: setupSchemaResolver },
    title: setupTitleResolver,
  },
];
