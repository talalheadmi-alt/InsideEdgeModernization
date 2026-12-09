import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../services/toast.service';
import { ProblemCodes, toApiProblem } from './api-problem';
import { SKIP_ERROR_TOAST } from './http-context';

export interface ErrorToast {
  title: string;
  description?: string;
}

/** The toast for errors no page handles: network, 403, 429 and 5xx. Null for errors pages handle (400, 401, 404, 409). */
export function errorToastFor(error: HttpErrorResponse): ErrorToast | null {
  const problem = toApiProblem(error);
  const reference = problem.traceId ? `Reference: ${problem.traceId}` : undefined;

  if (error.status === 0) {
    return { title: "Can't reach the server", description: 'Check your connection and try again.' };
  }
  if (error.status === 403) {
    return { title: "You don't have permission to do this.", description: reference };
  }
  if (error.status === 429) {
    return { title: 'Too many requests', description: 'Wait a moment and try again.' };
  }
  if (error.status === 503 && problem.code === ProblemCodes.databaseUnavailable) {
    return { title: 'The database is not available right now.', description: reference };
  }
  if (error.status >= 500) {
    return { title: 'Something went wrong. Try again.', description: reference };
  }
  return null;
}

/** Shows a toast for unhandled API errors. Requests with SKIP_ERROR_TOAST handle their own errors. */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const toasts = inject(ToastService);
  return next(request).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && !request.context.get(SKIP_ERROR_TOAST)) {
        const message = errorToastFor(error);
        if (message) {
          toasts.error(message.title, { description: message.description });
        }
      }
      return throwError(() => error);
    }),
  );
};
