import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { EmployeeLoginActivityApiService } from '../services/employee-login-activity-api.service';
import { LoginActivityEmployee, ResetPasswordResult } from '../models/employee-login-activity.models';

/** Legacy message 1111727. */
export const CONFIRM_RESET_MESSAGE = 'Are you sure you want to reset the password?';
/** Legacy message 1111728. */
export const NO_EMAIL_MESSAGE = 'Employee does not have a valid email address in the system. Unable to reset the password.';

export interface ResetPasswordDialogData {
  employee: LoginActivityEmployee;
}

export type ResetPasswordDialogResult = { kind: 'reset'; result: ResetPasswordResult };

/**
 * Confirms and runs the legacy "Reset PW" button: a temporary password is generated, stored like Forgot Password and
 * emailed to the employee. The password is not shown here or anywhere in the portal.
 */
@Component({
  selector: 'app-reset-password-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reset-password-dialog.component.html',
})
export class ResetPasswordDialogComponent {
  private readonly api = inject(EmployeeLoginActivityApiService);
  private readonly toasts = inject(ToastService);
  private readonly dialogRef = inject<DialogRef<ResetPasswordDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ResetPasswordDialogData>(DIALOG_DATA);
  readonly confirmMessage = CONFIRM_RESET_MESSAGE;
  readonly hasEmail = !!this.data.employee.emailAddress?.trim();
  readonly noEmailMessage = NO_EMAIL_MESSAGE;
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);

  cancel(): void {
    if (!this.saving()) this.dialogRef.close();
  }

  confirm(): void {
    if (this.saving() || !this.hasEmail) return;
    this.error.set(null);
    this.saving.set(true);
    this.api
      .resetPassword(this.data.employee.employeeId)
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.toasts.success(`Password is sent to ${result.emailAddress}.`);
          this.dialogRef.close({ kind: 'reset', result });
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          const messages = Object.values(problem.errors ?? {}).flat();
          const reference = problem.traceId && problem.status >= 500 ? ` (Reference: ${problem.traceId})` : '';
          this.error.set((messages.length ? messages.join(' ') : problemMessage(problem, 'The password could not be reset. Try again.')) + reference);
        },
      });
  }
}
