import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApiService } from '../../../core/auth/auth-api.service';
import { problemMessage, toApiProblem } from '../../../core/http/api-problem';
import { AuthPageLayoutComponent } from '../../../layout/shell/auth-page-layout/auth-page-layout.component';
import { AlertComponent } from '../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../shared/components/ui/spinner/spinner.component';

export const FORGOT_PASSWORD_CONFIRMATION =
  'If the employee ID is active and has an email address, a temporary password was sent to it. It is valid for one hour.';

/** Requests a temporary password by email. The answer never reveals whether the employee exists. */
@Component({
  selector: 'app-forgot-password',
  imports: [ReactiveFormsModule, RouterLink, AuthPageLayoutComponent, AlertComponent, ButtonComponent, InputDirective, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-auth-page-layout>
      <div class="flex w-full flex-1 flex-col lg:w-1/2">
        <div class="mx-auto flex w-full max-w-md flex-1 flex-col justify-center py-10">
          <div class="mb-5 sm:mb-8">
            <h1 class="mb-2 text-title-sm font-semibold text-gray-800 sm:text-title-md dark:text-white/90">Forgot password</h1>
            <p class="text-sm text-gray-500 dark:text-gray-400">
              Enter your employee ID. A temporary password is emailed to the address on your employee record.
            </p>
          </div>

          @if (sent()) {
            <app-alert variant="success" [message]="confirmation" data-testid="forgot-password-sent" />
          } @else {
            @if (error()) {
              <app-alert class="mb-5" variant="error" [message]="error()!" data-testid="forgot-password-error" />
            }
            <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-5" novalidate>
              <div>
                <label for="employeeId" class="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400">
                  Employee ID <span class="text-error-500">*</span>
                </label>
                <input
                  app-input
                  id="employeeId"
                  type="text"
                  inputmode="numeric"
                  autocomplete="username"
                  formControlName="employeeId"
                  placeholder="e.g. 12345"
                  [error]="isInvalid()"
                  [attr.aria-invalid]="isInvalid() ? 'true' : null"
                />
                @if (isInvalid()) {
                  <p role="alert" class="mt-1.5 text-sm text-error-500 dark:text-error-400">Enter your employee ID (digits only).</p>
                }
              </div>
              <button app-button type="submit" size="lg" className="w-full" [disabled]="submitting()">
                @if (submitting()) {
                  <app-spinner size="sm" label="Sending" />
                }
                Send temporary password
              </button>
            </form>
          }

          <div class="mt-6">
            <a routerLink="/signin" class="text-sm text-brand-500 hover:text-brand-600 dark:text-brand-400">Back to sign in</a>
          </div>
        </div>
      </div>
    </app-auth-page-layout>
  `,
})
export class ForgotPasswordComponent {
  private readonly api = inject(AuthApiService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  readonly confirmation = FORGOT_PASSWORD_CONFIRMATION;
  readonly submitting = signal(false);
  readonly sent = signal(false);
  readonly error = signal<string | null>(null);
  readonly form = this.fb.group({
    employeeId: ['', [Validators.required, Validators.pattern(/^\s*[1-9]\d{0,8}\s*$/)]],
  });

  isInvalid(): boolean {
    const control = this.form.controls.employeeId;
    return control.invalid && (control.dirty || control.touched);
  }

  submit(): void {
    if (this.submitting()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.error.set(null);
    const employeeId = Number(this.form.controls.employeeId.value.trim());

    this.api
      .forgotPassword(employeeId)
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => this.sent.set(true),
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          this.error.set(
            problem.status === 429
              ? 'Too many requests. Wait a minute and try again.'
              : problemMessage(problem, 'The request could not be sent. Try again.'),
          );
        },
      });
  }
}
