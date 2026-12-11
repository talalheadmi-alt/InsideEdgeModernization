import { Injectable, inject } from '@angular/core';
import { Observable, catchError, filter, map, of, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { RowActionItem } from '../../../shared/components/ui/row-actions-menu/row-actions-menu.component';

/** The row action of a screen whose records are deactivated, never deleted. */
export const DEACTIVATE_ACTION: RowActionItem = { id: 'deactivate', label: 'Deactivate', icon: 'deactivate', tone: 'danger', testId: 'row-deactivate' };

/** True when a "Y"/"N" active flag is not "N". */
export function isActiveFlag(value: unknown): boolean {
  return String(value ?? '').trim().toUpperCase() !== 'N';
}

export interface DeactivateRequest<T> {
  /** Shown in the confirmation, e.g. "Manufacturer TCL". */
  name: string;
  /** Reads the record (with its current rowVersion). */
  load: () => Observable<T>;
  /** Saves the record with its active flag set to "N", through the screen's normal update. */
  save: (record: T) => Observable<unknown>;
}

/**
 * Deactivate from the list: the same save as unchecking Active in the record's form (the legacy way). The record is
 * read again first, so the update carries its latest values and rowVersion.
 * Emits once when the list should be refreshed (after a save attempt); nothing when the user cancels.
 */
@Injectable({ providedIn: 'root' })
export class RecordDeactivationService {
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);

  deactivate<T>(request: DeactivateRequest<T>): Observable<void> {
    return this.confirmations
      .confirm({
        title: 'Deactivate record?',
        message: `${request.name} will be marked inactive. You can reactivate it later with Edit.`,
        confirmLabel: 'Deactivate',
        tone: 'danger',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => request.load().pipe(switchMap((record) => request.save(record)))),
        map(() => {
          this.toasts.success('The record was deactivated.');
        }),
        catchError((error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict) {
            this.toasts.warning('This record was changed by another user. The list was refreshed; try again.');
          } else if (problem.status === 404) {
            this.toasts.warning('This record no longer exists.');
          } else {
            this.toasts.error(problemMessage(problem, 'The record could not be deactivated.'), {
              description: problem.traceId ? `Reference: ${problem.traceId}` : 'Open it with Edit to see the details.',
            });
          }
          return of(undefined);
        }),
      );
  }
}

/**
 * The loaded record as its update request, with the active flag set to "N". A record carries every field of its
 * update request (the API ignores the extra ones), so this is the form's save with only Active changed.
 */
export function inactiveCopy<TRequest>(record: object, flag: string): TRequest {
  return { ...record, [flag]: 'N' } as TRequest;
}
