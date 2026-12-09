import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { EmployeePickerComponent } from './employee-picker.component';
import { EmployeeRoleDetailsApiService } from '../services/employee-role-details-api.service';
import { CopyEmployeeRolesResult, EmployeeRoles } from '../models/employee-role-details.models';

export interface CopyRolesDialogData {
  from: EmployeeRoles;
}

export type CopyRolesDialogResult = { kind: 'copied'; result: CopyEmployeeRolesResult; toEmployeeName: string };

/** Legacy message 1078: "Role Copied for the Emp ID : 123". */
export function copiedMessage(result: CopyEmployeeRolesResult): string {
  const skipped = result.alreadyAssigned ? ` ${result.alreadyAssigned} role(s) were already assigned.` : '';
  return `Role Copied for the Emp ID : ${result.toEmployeeId}.${skipped}`;
}

/**
 * The second employee of legacy Employee Role Details (Save / Copy To): every role of the first employee is added to it.
 * Roles it already has are kept; nothing is removed.
 */
@Component({
  selector: 'app-copy-roles-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, EmployeePickerComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dialog-shell [title]="'Copy roles of ' + data.from.employeeName" description="Every role of this employee is added to the employee you choose. Roles it has stay." (closeRequest)="close()">
      <div class="space-y-4">
        <p class="text-sm text-gray-600 dark:text-gray-300" data-testid="copy-roles">Roles: {{ roleNames }}</p>
        <app-employee-picker label="Copy to employee" inputId="copy-target" [disabled]="busy()" (picked)="pick($event)" />
        @if (target(); as employee) {
          <p class="text-sm text-gray-800 dark:text-white/90" data-testid="copy-target">{{ employee.employeeId }} - {{ employee.employeeName }}</p>
        }
        @if (error()) {
          <app-alert variant="error" [message]="error()!" data-testid="copy-error" />
        }
      </div>
      <div dialogFooter class="contents">
        <button app-button variant="outline" type="button" (click)="close()" [disabled]="busy()" data-testid="copy-cancel">Cancel</button>
        <button app-button type="button" (click)="copy()" [disabled]="!target() || busy()" data-testid="copy-save">
          @if (busy()) {
            <app-spinner size="sm" label="Copying" />
          }
          Copy To
        </button>
      </div>
    </app-dialog-shell>
  `,
})
export class CopyRolesDialogComponent {
  private readonly api = inject(EmployeeRoleDetailsApiService);
  private readonly dialogRef = inject<DialogRef<CopyRolesDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<CopyRolesDialogData>(DIALOG_DATA);
  readonly roleNames = this.data.from.roles.map((r) => r.roleName).join(', ');
  readonly target = signal<EmployeeRoles | null>(null);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  pick(employeeId: number): void {
    this.target.set(null);
    this.error.set(null);
    if (employeeId === this.data.from.employeeId) {
      this.error.set('Choose a different employee to copy the roles to.');
      return;
    }
    this.busy.set(true);
    this.api
      .employee(employeeId)
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (employee) => this.target.set(employee),
        error: (error: unknown) => this.error.set(this.messageOf(error, 'Please enter a valid Employee Id.')),
      });
  }

  copy(): void {
    const target = this.target();
    if (!target || this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.api
      .copyRoles(this.data.from.employeeId, target.employeeId)
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => this.dialogRef.close({ kind: 'copied', result, toEmployeeName: target.employeeName }),
        error: (error: unknown) => this.error.set(this.messageOf(error, 'Assigened Role is already present for the Employee.')),
      });
  }

  close(): void {
    if (!this.busy()) this.dialogRef.close();
  }

  private messageOf(error: unknown, fallback: string): string {
    const problem = toApiProblem(error);
    const messages = Object.values(problem.errors ?? {}).flat();
    return messages.length ? messages.join(' ') : problemMessage(problem, fallback);
  }
}
