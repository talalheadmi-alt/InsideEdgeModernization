import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { AuthService } from '../../../../core/auth/auth.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ChangePasswordFormComponent } from '../../../../shared/components/common/change-password-form/change-password-form.component';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';

/** Legacy message 1111743 (#1 employee id, #2 employee name). */
export const passwordChangedMessage = (employeeId: number, name: string): string =>
  `The password has been changed for Employee ${employeeId} - ${name}.`;

/**
 * Utilities > Change Password (legacy ChangePassword): the signed-in user changes their own password through the
 * shared change-password form (POST /api/auth/change-password, which checks the current password and the rules).
 */
@Component({
  selector: 'app-change-password-utility',
  imports: [AlertComponent, ChangePasswordFormComponent, PageBreadcrumbComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-breadcrumb [pageTitle]="title" [trail]="trail()" />
    <div class="max-w-xl space-y-5 rounded-2xl border border-gray-200 bg-white p-4 sm:p-6 dark:border-gray-800 dark:bg-gray-900">
      @if (message()) {
        <app-alert variant="success" title="Password changed" [message]="message()!" data-testid="password-changed" />
      }
      <app-change-password-form submitLabel="Change Password" (changed)="onChanged()" />
    </div>
  `,
})
export class ChangePasswordUtilityComponent {
  private readonly auth = inject(AuthService);
  private readonly navigation = inject(NavigationService);

  readonly title = 'Change Password';
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('utilities/change-password'));
  readonly message = signal<string | null>(null);

  onChanged(): void {
    const user = this.auth.user();
    this.message.set(user ? passwordChangedMessage(user.employeeId, user.fullName) : null);
  }
}
