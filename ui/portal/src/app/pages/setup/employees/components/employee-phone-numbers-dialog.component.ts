import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, filter, finalize, forkJoin, of, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { CarrierLookup, EmployeePhone, EmployeePhoneEmployee, PhoneTypeLookup } from '../../employee-phone-numbers/models/employee-phone-numbers.models';
import { CONFIRM_DELETE_MESSAGE, formatPhone } from '../../employee-phone-numbers/rules/employee-phone-numbers.rules';
import {
  EmployeePhoneEditDialogComponent,
  EmployeePhoneEditDialogData,
  EmployeePhoneEditDialogResult,
  EmployeePhoneEditMode,
} from './employee-phone-edit-dialog.component';
import { EmployeesApiService } from '../services/employees-api.service';
import { EmployeeTabDialogData } from '../models/employees.models';

/**
 * The Phone Numbers tab of the Employee form (legacy dgdPhoneNumber, the default tab): Phone Number in the phone mask
 * of the employee's country, Extension, Type, Carrier and Priority, with Add, Edit and Delete. Each change is saved at
 * once through EmployeePhoneService (the rules of the Employee Phone Numbers screen). Read-only without Update.
 */
@Component({
  selector: 'app-employee-phone-numbers-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, RowActionsMenuComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './employee-phone-numbers-dialog.component.html',
})
export class EmployeePhoneNumbersDialogComponent implements OnInit {
  private readonly api = inject(EmployeesApiService);
  private readonly dialogs = inject(DialogService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<EmployeeTabDialogData>(DIALOG_DATA);

  readonly title = `Phone Numbers: ${this.data.name}`;
  readonly canUpdate = this.data.canUpdate;
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly employee = signal<EmployeePhoneEmployee | null>(null);
  readonly phones = signal<EmployeePhone[]>([]);
  readonly phoneTypes = signal<PhoneTypeLookup[]>([]);
  readonly carriers = signal<CarrierLookup[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    forkJoin({
      phones: this.api.phones(this.data.employeeId),
      types: this.canUpdate ? this.api.phoneTypes().pipe(catchError(() => of<PhoneTypeLookup[]>([]))) : of<PhoneTypeLookup[]>([]),
      carriers: this.api.carriers().pipe(catchError(() => of<CarrierLookup[]>([]))),
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ phones, types, carriers }) => {
          this.employee.set(phones.employee);
          this.phones.set(phones.phones);
          this.phoneTypes.set(types);
          this.carriers.set(carriers);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The phone numbers could not be loaded.')),
      });
  }

  /** The number as the mask of the employee's country shows it. */
  number(phone: EmployeePhone): string {
    return formatPhone(phone.number, this.employee()?.phoneMask);
  }

  actions(): RowActionItem[] {
    return this.canUpdate
      ? [
          { id: 'open', label: 'Edit', icon: 'edit', testId: 'tab-phone-edit' },
          { id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'tab-phone-delete' },
        ]
      : [{ id: 'open', label: 'View', icon: 'view', testId: 'tab-phone-view' }];
  }

  onAction(id: string, phone: EmployeePhone): void {
    if (id === 'open') this.openForm(this.canUpdate ? 'edit' : 'view', phone);
    else if (id === 'delete' && this.canUpdate) this.delete(phone);
  }

  add(): void {
    if (this.canUpdate && this.employee()) this.openForm('create');
  }

  private openForm(mode: EmployeePhoneEditMode, phone?: EmployeePhone): void {
    const employee = this.employee();
    if (!employee) return;
    this.dialogs
      .open<EmployeePhoneEditDialogResult, EmployeePhoneEditDialogData>(EmployeePhoneEditDialogComponent, {
        data: {
          mode,
          employee,
          phone,
          phoneTypes: this.phoneTypes(),
          carriers: this.carriers(),
          otherTypeCodes: this.phones()
            .filter((other) => other.phoneId !== phone?.phoneId)
            .map((other) => other.typeCode),
        },
        size: 'md',
        ariaLabel: mode === 'create' ? 'New Phone Number' : mode === 'edit' ? 'Edit Phone Number' : 'View Phone Number',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.load();
      });
  }

  private delete(phone: EmployeePhone): void {
    if (this.busy()) return;
    this.confirmations
      .confirm({ title: 'Confirm Delete', message: CONFIRM_DELETE_MESSAGE, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          return this.api.deletePhone(this.data.employeeId, phone.phoneId).pipe(finalize(() => this.busy.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Successfully saved changes.');
          this.load();
        },
        error: (error: unknown) => {
          this.error.set(problemMessage(toApiProblem(error), 'The phone number could not be deleted.'));
          this.load();
        },
      });
  }
}
