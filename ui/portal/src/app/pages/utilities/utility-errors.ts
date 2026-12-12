import { problemMessage, toApiProblem } from '../../core/http/api-problem';

/** Every message of a failed Utilities call: the field messages joined, or the problem detail. */
export function utilityErrorText(error: unknown, fallback: string): string {
  const problem = toApiProblem(error);
  const messages = Object.values(problem.errors ?? {}).flat();
  return messages.length ? messages.join(' ') : problemMessage(problem, fallback);
}

/** "2026-12-31" in the local time zone. */
export function isoDay(date: Date): string {
  const pad = (n: number): string => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
