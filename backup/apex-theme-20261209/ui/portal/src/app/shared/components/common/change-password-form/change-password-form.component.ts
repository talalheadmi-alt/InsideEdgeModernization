import {
  ChangeDetectionStrategy,
  ChangeDetectorRef,
  Component,
  DestroyRef,
  EventEmitter,
  Input,
  Output,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize, map } from 'rxjs';
import { AuthResponse } from '../../../../core/auth/auth.models';
import { AuthService } from '../../../../core/auth/auth.service';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { applyProblemToForm, serverError } from '../../../utils/form-errors';
import { evaluatePassword, matchingFieldsValidator, passwordRulesValidator } from '../../../utils/password-rules';
import { AlertComponent } from '../../ui/alert/alert.component';
import { ButtonComponent } from '../../ui/button/button.component';
import { InputDirective } from '../../ui/input/input.directive';
import { SpinnerComponent } from '../../ui/spinner/spinner.component';

type PasswordField = 'currentPassword' | 'newPassword' | 'confirmNewPassword';

/** Change-password form used by the forced change page and the Profile Security card. Saves the new tokens. */
@Component({
  selector: 'app-change-password-form',
  imports: [ReactiveFormsModule, AlertComponent, ButtonComponent, InputDirective, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './change-password-form.component.html',
})
export class ChangePasswordFormComponent {
  private readonly auth = inject(AuthService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);

  @Input() submitLabel = 'Change password';
  @Input() showCancel = false;
  @Output() changed = new EventEmitter<AuthResponse>();
  @Output() cancelled = new EventEmitter<void>();

  readonly form = this.fb.group(
    {
      currentPassword: ['', [Validators.required, Validators.maxLength(128)]],
      newPassword: ['', [Validators.required, passwordRulesValidator()]],
      confirmNewPassword: ['', [Validators.required]],
    },
    { validators: matchingFieldsValidator('newPassword', 'confirmNewPassword') },
  );

  readonly submitting = signal(false);
  readonly formError = signal<string | null>(null);
  readonly rules = toSignal(this.form.controls.newPassword.valueChanges.pipe(map((value) => evaluatePassword(value))), {
    initialValue: evaluatePassword(''),
  });
  readonly isWindowsSession = computed(() => this.auth.user()?.authenticationMode === 'Windows');

  isInvalid(name: PasswordField): boolean {
    const control = this.form.controls[name];
    const mismatch = name === 'confirmNewPassword' && this.form.hasError('mismatch') && control.touched;
    return mismatch || (control.invalid && (control.dirty || control.touched));
  }

  fieldError(name: PasswordField): string {
    const control = this.form.controls[name];
    const fromServer = serverError(control);
    if (fromServer) return fromServer;
    const errors = control.errors;
    if (errors?.['required']) {
      return name === 'currentPassword' ? 'Enter your current password.' : name === 'newPassword' ? 'Enter a new password.' : 'Confirm the new password.';
    }
    if (errors?.['maxlength']) return 'This is too long.';
    if (errors?.['passwordRules']) return 'The new password does not meet the rules below.';
    if (name === 'confirmNewPassword' && this.form.hasError('mismatch')) return 'The passwords do not match.';
    return '';
  }

  cancel(): void {
    this.cancelled.emit();
  }

  submit(): void {
    if (this.submitting()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.formError.set(null);
    const value = this.form.getRawValue();

    this.auth
      .changePassword({
        currentPassword: value.currentPassword,
        newPassword: value.newPassword.trim(),
        confirmNewPassword: value.confirmNewPassword.trim(),
      })
      .pipe(
        finalize(() => {
          this.submitting.set(false);
          this.cdr.markForCheck();
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (response) => {
          this.form.reset();
          this.changed.emit(response);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.validationFailed && problem.errors) {
            const unmatched = applyProblemToForm(this.form, problem);
            this.formError.set(unmatched[0] ?? null);
          } else if (problem.status === 401) {
            this.formError.set('Your session has ended. Sign in again.');
          } else {
            this.formError.set(problemMessage(problem, 'The password could not be changed. Try again.'));
          }
        },
      });
  }
}
