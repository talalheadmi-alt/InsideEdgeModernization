import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthenticationMode, PasswordInfo, SignInReason } from '../../../core/auth/auth.models';
import { AuthService, safeReturnUrl } from '../../../core/auth/auth.service';
import { BROWSER_STORAGE } from '../../../core/config/browser';
import { toApiProblem } from '../../../core/http/api-problem';
import { ToastService } from '../../../core/services/toast.service';
import { AuthPageLayoutComponent } from '../../../layout/shell/auth-page-layout/auth-page-layout.component';
import { AlertComponent } from '../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../shared/components/ui/spinner/spinner.component';
import { SignInError, signInErrorFor } from './sign-in-errors';

/** localStorage key of the last sign-in mode. */
export const LOGIN_MODE_STORAGE_KEY = 'ie.loginMode';

interface ModeOption {
  value: AuthenticationMode;
  label: string;
}

const MODE_TEXT: Record<AuthenticationMode, { label: string; placeholder: string; hint: string }> = {
  InsidEdge: { label: 'Employee ID', placeholder: 'e.g. 12345', hint: 'Your InsidEdge employee ID (digits only).' },
  Windows: { label: 'Windows user name', placeholder: 'e.g. jdoe or TELSOURCE\\jdoe', hint: 'Your Windows (LAN) account and password.' },
};

const REASON_TEXT: Record<SignInReason, string> = {
  'session-ended': 'Your session has ended. Sign in again.',
  'signed-out-elsewhere': 'You were signed out in another tab.',
};

/** "Your password expires in 5 days." */
export function passwordExpiryMessage(daysUntilExpiry: number): string {
  if (daysUntilExpiry <= 0) return 'Your password expires today.';
  if (daysUntilExpiry === 1) return 'Your password expires tomorrow.';
  return `Your password expires in ${daysUntilExpiry} days.`;
}

@Component({
  selector: 'app-sign-in',
  imports: [ReactiveFormsModule, RouterLink, AuthPageLayoutComponent, AlertComponent, ButtonComponent, InputDirective, SpinnerComponent],
  templateUrl: './sign-in.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SignInComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly storage = inject(BROWSER_STORAGE);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly toasts = inject(ToastService);

  readonly modes: ModeOption[] = [
    { value: 'InsidEdge', label: 'InsidEdge ID' },
    { value: 'Windows', label: 'Windows account' },
  ];

  readonly mode = signal<AuthenticationMode>(this.savedMode());
  readonly modeText = computed(() => MODE_TEXT[this.mode()]);
  readonly submitting = signal(false);
  readonly error = signal<SignInError | null>(null);
  readonly notice = signal<string | null>(null);
  readonly showPassword = signal(false);

  readonly form = this.fb.group({
    userName: ['', this.userNameValidators(this.mode())],
    password: ['', [Validators.required, Validators.maxLength(128)]],
  });

  ngOnInit(): void {
    const reason = this.route.snapshot.queryParamMap.get('reason') as SignInReason | null;
    this.notice.set(reason && REASON_TEXT[reason] ? REASON_TEXT[reason] : null);
  }

  selectMode(mode: AuthenticationMode): void {
    if (mode === this.mode()) return;
    this.mode.set(mode);
    this.error.set(null);
    const userName = this.form.controls.userName;
    userName.setValidators(this.userNameValidators(mode));
    userName.updateValueAndValidity();
    try {
      this.storage?.setItem(LOGIN_MODE_STORAGE_KEY, mode);
    } catch {
      // Not saved: the default mode is used next time.
    }
  }

  togglePassword(): void {
    this.showPassword.update((visible) => !visible);
  }

  isInvalid(name: 'userName' | 'password'): boolean {
    const control = this.form.controls[name];
    return control.invalid && (control.dirty || control.touched);
  }

  fieldError(name: 'userName' | 'password'): string {
    const errors = this.form.controls[name].errors;
    if (!errors) return '';
    if (errors['required']) return name === 'password' ? 'Enter your password.' : `Enter your ${this.modeText().label.toLowerCase()}.`;
    if (errors['pattern']) return 'The employee ID has digits only.';
    if (errors['maxlength']) return 'This is too long.';
    return '';
  }

  submit(): void {
    if (this.submitting()) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);
    this.notice.set(null);
    const { userName, password } = this.form.getRawValue();

    this.auth
      .login({ mode: this.mode(), userName: userName.trim(), password })
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (response) => {
          const returnUrl = safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl'));
          if (response.user.passwordChangeRequired) {
            void this.router.navigate(['/change-password'], { queryParams: { returnUrl: returnUrl === '/' ? undefined : returnUrl } });
          } else {
            void this.router.navigateByUrl(returnUrl);
            this.notifyPasswordExpiry(response.password);
          }
        },
        error: (error: unknown) => {
          this.error.set(signInErrorFor(toApiProblem(error)));
          this.form.controls.password.reset();
        },
      });
  }

  /** Warns when the password expires soon, with a shortcut to the change-password dialog on the profile page. */
  private notifyPasswordExpiry(password: PasswordInfo | null): void {
    if (password?.state !== 'ExpiringSoon') return;
    this.auth.acknowledgePasswordInfo();
    this.toasts.warning(passwordExpiryMessage(password.daysUntilExpiry), {
      description: 'Change it now so you can keep signing in.',
      duration: 15000,
      action: {
        label: 'Change now',
        onClick: () => void this.router.navigate(['/profile'], { queryParams: { changePassword: 1 } }),
      },
    });
  }

  private userNameValidators(mode: AuthenticationMode) {
    return mode === 'InsidEdge'
      ? [Validators.required, Validators.pattern(/^\s*\d{1,9}\s*$/)]
      : [Validators.required, Validators.maxLength(100)];
  }

  private savedMode(): AuthenticationMode {
    try {
      return this.storage?.getItem(LOGIN_MODE_STORAGE_KEY) === 'Windows' ? 'Windows' : 'InsidEdge';
    } catch {
      return 'InsidEdge';
    }
  }
}
