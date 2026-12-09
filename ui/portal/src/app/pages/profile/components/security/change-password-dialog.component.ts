import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ChangePasswordFormComponent } from '../../../../shared/components/common/change-password-form/change-password-form.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';

/** Hosts the shared change-password form. Closes with true once the password was changed. */
@Component({
  selector: 'app-change-password-dialog',
  imports: [ChangePasswordFormComponent, DialogShellComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dialog-shell title="Change password" description="The new password works right away, in every browser." [footer]="false">
      <app-change-password-form [showCancel]="true" (changed)="dialogRef.close(true)" (cancelled)="dialogRef.close()" />
    </app-dialog-shell>
  `,
})
export class ChangePasswordDialogComponent {
  readonly dialogRef = inject<DialogRef<boolean>>(DialogRef);
}
