import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService, safeReturnUrl } from '../../../core/auth/auth.service';
import { ToastService } from '../../../core/services/toast.service';
import { AuthPageLayoutComponent } from '../../../layout/shell/auth-page-layout/auth-page-layout.component';
import { ChangePasswordFormComponent } from '../../../shared/components/common/change-password-form/change-password-form.component';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';

/** Forced password change: shown after signing in with a temporary or nearly expired password. */
@Component({
  selector: 'app-change-password-page',
  imports: [AuthPageLayoutComponent, ChangePasswordFormComponent, ButtonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-auth-page-layout>
      <div class="flex w-full flex-1 flex-col lg:w-1/2">
        <div class="mx-auto flex w-full max-w-md flex-1 flex-col justify-center py-10">
          <div class="mb-5 sm:mb-8">
            <h1 class="mb-2 text-title-sm font-semibold text-gray-800 sm:text-title-md dark:text-white/90">Change your password</h1>
            <p class="text-sm text-gray-500 dark:text-gray-400" data-testid="change-password-reason">{{ reason() }}</p>
          </div>

          <app-change-password-form submitLabel="Change password and continue" (changed)="onChanged()" />

          <div class="mt-6 text-center sm:text-start">
            <button app-button variant="link" type="button" (click)="signOut()">Sign out instead</button>
          </div>
        </div>
      </div>
    </app-auth-page-layout>
  `,
})
export class ChangePasswordPageComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly toasts = inject(ToastService);

  readonly reason = computed(() => {
    const info = this.auth.passwordInfo();
    if (info?.kind === 'Temporary') {
      return 'You signed in with a temporary password. Choose a new password to continue.';
    }
    if (info?.state === 'ChangeRequired') {
      return 'Your password expires within the hour. Choose a new password to continue.';
    }
    return 'You must change your password before you continue.';
  });

  onChanged(): void {
    this.toasts.success('Your password was changed.');
    void this.router.navigateByUrl(safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')));
  }

  signOut(): void {
    void this.auth.logout();
  }
}
