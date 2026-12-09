import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { filter, finalize } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { problemMessage, toApiProblem } from '../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { PageBreadcrumbComponent } from '../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { SpinnerComponent } from '../../../shared/components/ui/spinner/spinner.component';
import { AddressComponent } from './address/address.component';
import { DangerComponent } from './danger/danger.component';
import { EditPhonesDialogComponent, EditPhonesDialogData } from './personal-information/edit-phones-dialog.component';
import { PersonalInformationComponent } from './personal-information/personal-information.component';
import { ProfileApiService } from '../services/profile-api.service';
import { Profile } from '../models/profile.models';
import { ChangePasswordDialogComponent } from './security/change-password-dialog.component';
import { SecurityComponent } from './security/security.component';

/** `/profile?changePassword=1` opens the change-password dialog (used by the password expiry notice). */
export const CHANGE_PASSWORD_QUERY_PARAM = 'changePassword';

/** The signed-in employee's profile: details, phones (editable), address, password and sign-out everywhere. */
@Component({
  selector: 'app-profile',
  imports: [
    AlertComponent,
    ButtonComponent,
    PageBreadcrumbComponent,
    PersonalInformationComponent,
    AddressComponent,
    SecurityComponent,
    DangerComponent,
    SpinnerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'block',
  },
  templateUrl: './profile.component.html',
})
export class ProfileComponent implements OnInit {
  private readonly api = inject(ProfileApiService);
  private readonly auth = inject(AuthService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly profile = signal<Profile | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly signingOut = signal(false);

  ngOnInit(): void {
    this.load();

    this.route.queryParamMap
      .pipe(
        filter((params) => params.get(CHANGE_PASSWORD_QUERY_PARAM) === '1'),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        // Remove the parameter so a reload or Back does not open the dialog again.
        void this.router.navigate([], {
          relativeTo: this.route,
          queryParams: { [CHANGE_PASSWORD_QUERY_PARAM]: null },
          queryParamsHandling: 'merge',
          replaceUrl: true,
        });
        this.openChangePassword();
      });
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .get()
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (profile) => this.profile.set(profile),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'Try again in a moment.')),
      });
  }

  openEditPhones(): void {
    const profile = this.profile();
    if (!profile?.phones.length) return;
    this.dialogs
      .open<Profile, EditPhonesDialogData>(EditPhonesDialogComponent, {
        data: { phones: profile.phones, reloaded: (latest) => this.profile.set(latest) },
        size: 'md',
        ariaLabel: 'Edit phone numbers',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((updated) => {
        if (updated) this.profile.set(updated);
      });
  }

  openChangePassword(): void {
    this.dialogs
      .open<boolean>(ChangePasswordDialogComponent, { size: 'md', ariaLabel: 'Change password' })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((changed) => {
        if (changed) this.toasts.success('Your password was changed.');
      });
  }

  confirmSignOutEverywhere(): void {
    if (this.signingOut()) return;
    this.confirmations
      .confirm({
        title: 'Sign out of all devices?',
        message: 'This ends your sessions in every browser and device, including this one. You will need to sign in again.',
        confirmLabel: 'Sign out everywhere',
        tone: 'danger',
      })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.signingOut.set(true);
        void this.auth.logoutEverywhere().finally(() => this.signingOut.set(false));
      });
  }
}
