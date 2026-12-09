import { HttpErrorResponse } from '@angular/common/http';

/** RFC 7807 problem returned by the API (plus the `code` and `traceId` extensions). */
export interface ApiProblem {
  status: number;
  code?: string;
  title?: string;
  detail?: string;
  /** Validation errors keyed by camelCase field name; "" holds messages that belong to no field. */
  errors?: Record<string, string[]>;
  traceId?: string;
}

/** Error codes the API returns in the `code` extension. */
export const ProblemCodes = {
  network: 'network',
  validationFailed: 'validation.failed',
  requestInvalid: 'request.invalid',
  invalidCredentials: 'auth.invalid_credentials',
  passwordExpired: 'auth.password_expired',
  passwordResetRequired: 'auth.password_reset_required',
  lockedOut: 'auth.locked_out',
  directoryUnavailable: 'auth.directory_unavailable',
  invalidRefreshToken: 'auth.invalid_refresh_token',
  notAuthenticated: 'auth.not_authenticated',
  databaseUnavailable: 'database.unavailable',
  serverError: 'server.error',
  notFound: 'record.not_found',
  duplicate: 'record.duplicate',
  concurrencyConflict: 'record.concurrency_conflict',
  invalidReference: 'record.invalid_reference',
  keyRequired: 'record.key_required',
  rowVersionRequired: 'record.row_version_required',
} as const;

const NETWORK_MESSAGE = "Can't reach the server. Check your connection and try again.";

/** Converts any HTTP error into an ApiProblem. Never throws. */
export function toApiProblem(error: unknown): ApiProblem {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: -1, detail: error instanceof Error ? error.message : 'Unexpected error.' };
  }

  if (error.status === 0) {
    return { status: 0, code: ProblemCodes.network, detail: NETWORK_MESSAGE };
  }

  const body = parseBody(error.error);
  const problem: ApiProblem = { status: error.status };
  if (body) {
    if (typeof body['code'] === 'string') problem.code = body['code'];
    if (typeof body['title'] === 'string') problem.title = body['title'];
    if (typeof body['detail'] === 'string') problem.detail = body['detail'];
    if (typeof body['traceId'] === 'string') problem.traceId = body['traceId'];
    const errors = normalizeErrors(body['errors']);
    if (errors) problem.errors = errors;
  }
  if (!problem.title && error.statusText && error.statusText !== 'OK') {
    problem.title = error.statusText;
  }
  return problem;
}

/** The first message that describes the problem, for alerts and toasts. */
export function problemMessage(problem: ApiProblem, fallback = 'Something went wrong. Try again.'): string {
  if (problem.detail) return problem.detail;
  const formErrors = problem.errors?.[''];
  if (formErrors?.length) return formErrors[0];
  const first = problem.errors ? Object.values(problem.errors).find((messages) => messages.length) : undefined;
  if (first?.length) return first[0];
  return problem.title || fallback;
}

function parseBody(raw: unknown): Record<string, unknown> | null {
  if (raw && typeof raw === 'object' && !(raw instanceof Blob) && !(raw instanceof ArrayBuffer)) {
    return raw as Record<string, unknown>;
  }
  if (typeof raw === 'string' && raw.trim().startsWith('{')) {
    try {
      const parsed: unknown = JSON.parse(raw);
      return parsed && typeof parsed === 'object' ? (parsed as Record<string, unknown>) : null;
    } catch {
      return null;
    }
  }
  return null;
}

function normalizeErrors(raw: unknown): Record<string, string[]> | undefined {
  if (!raw || typeof raw !== 'object') return undefined;
  const result: Record<string, string[]> = {};
  for (const [field, value] of Object.entries(raw as Record<string, unknown>)) {
    if (Array.isArray(value)) {
      result[field] = value.filter((item): item is string => typeof item === 'string');
    } else if (typeof value === 'string') {
      result[field] = [value];
    }
  }
  return Object.keys(result).length ? result : undefined;
}
