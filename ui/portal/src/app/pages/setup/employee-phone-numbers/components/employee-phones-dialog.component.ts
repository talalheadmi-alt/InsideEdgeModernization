import { DIALOG_DATA } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, finalize, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { CarrierLookup, EmployeePhone, EmployeePhoneEmployee, PhoneTypeLookup } from '../models/employee-phone-numbers.models';
import { CONFIRM_DELETE_MESSAGE, formatPhone } from '../rules/employee-phone-numbers.rules';
import { EmployeePhoneNumbersApiService } from '../services/employee-phone-numbers-api.service';
import { EmployeePhoneDialogMode, EmployeePhoneFormDialogComponent, EmployeePhoneFormDialogData, EmployeePhoneFormDialogResult } from './employee-phone-form-dialog.component';

export interface EmployeePhonesDialogData {
  employee: EmployeePhoneEmployee;
  canUpdate: boolean;
  phoneTypes: PhoneTypeLookup[];
  carriers: CarrierLookup[];
}

export const PHONE_COLUMNS: DataTableColumn[] = [
  { key: 'typeDescription', label: 'Phone Type' },
  { key: 'number', label: 'Phone#' },
  { key: 'extension', label: 'Phone Ext' },
  { key: 'carrierName', label: 'Carrier' },
  { key: 'priority', label: 'Priority', kind: 'integer' },
];

/**
 * The phone numbers of one employee (legacy EmpPhone lower grid): add, edit and delete them, or view them without the
 * Update permission. Numbers are shown in the phone mask of the employee's country.
 */
@Component({
  selector: 'app-employee-phones-dialog',
  imports: [AlertComponent, ButtonComponent, DataTableCellDirective, DataTableComponent, DialogShellComponent, RowActionsMenuComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-dialog-shell [title]="title()" [description]="description()" [footer]="false">
      <div class="space-y-3">
        @if (data.canUpdate) {
          <div class="flex justify-end">
            <button app-button size="sm" type="button" (click)="addPhone()" [disabled]="loading()" data-testid="phone-add">
              <svg class="size-4" viewBox="0 0 20 20" fill="none" aria-hidden="true">
                <path d="M10 4.17v11.66M4.17 10h11.66" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" />
              </svg>
              Add Phone
            </button>
          </div>
        }
        @if (error()) {
          <app-alert variant="error" [message]="error()!" data-testid="phones-error">
            <button app-button variant="outline" size="sm" type="button" className="mt-3" (click)="load()">Try again</button>
          </app-alert>
        }
        <app-data-table [columns]="columns" [rows]="rows()" [loading]="loading()" [rowKey]="phoneKey" emptyText="This employee has no phone numbers.">
          <ng-template appDataTableCell="number" let-value>{{ numberText(value) }}</ng-template>
          <ng-template #rowActions let-row>
            <div class="flex items-center justify-end gap-2">
              <app-row-actions-menu [items]="phoneActions" (action)="onPhoneAction($event, row)" />
            </div>
          </ng-template>
        </app-data-table>
      </div>
    </app-dialog-shell>
  `,
})
export class EmployeePhonesDialogComponent implements OnInit {
  private readonly api = inject(EmployeePhoneNumbersApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject<EmployeePhonesDialogData>(DIALOG_DATA);

  readonly columns = PHONE_COLUMNS;
  readonly employee = signal<EmployeePhoneEmployee>(this.data.employee);
  readonly phones = signal<EmployeePhone[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rows = computed(() => this.phones() as unknown as Record<string, unknown>[]);
  readonly title = computed(() => {
    const e = this.employee();
    return `Phone Numbers - ${e.lastName}, ${e.firstName} (${e.employeeId})`;
  });
  readonly description = computed(() => `Phone format of ${this.employee().country || 'the country'}: ${this.employee().phoneMask || 'none'}`);
  readonly phoneKey = (row: Record<string, unknown>): string => String(row['phoneId']);
  readonly phoneActions: RowActionItem[] = this.data.canUpdate
    ? [
        { id: 'open', label: 'Edit', icon: 'edit', testId: 'phone-edit' },
        { id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'phone-delete' },
      ]
    : [{ id: 'open', label: 'View', icon: 'view', testId: 'phone-view' }];

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    const employeeId = this.employee().employeeId;
    this.loading.set(true);
    this.error.set(null);
    this.api
      .phones(employeeId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.employee.set(result.employee);
          this.phones.set(result.phones);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The phone numbers could not be loaded.')),
      });
  }

  /** The number as the mask of the employee's country shows it. */
  numberText(value: unknown): string {
    return formatPhone(String(value ?? ''), this.employee().phoneMask);
  }

  onPhoneAction(id: string, row: Record<string, unknown>): void {
    const phone = this.phones().find((p) => p.phoneId === row['phoneId']);
    if (!phone) return;
    if (id === 'open') this.openForm(this.data.canUpdate ? 'edit' : 'view', phone);
    if (id === 'delete' && this.data.canUpdate) this.deletePhone(phone);
  }

  addPhone(): void {
    if (this.data.canUpdate) this.openForm('create');
  }

  private openForm(mode: EmployeePhoneDialogMode, phone?: EmployeePhone): void {
    this.dialogs
      .open<EmployeePhoneFormDialogResult, EmployeePhoneFormDialogData>(EmployeePhoneFormDialogComponent, {
        data: {
          mode,
          employee: this.employee(),
          phone,
          phoneTypes: this.data.phoneTypes,
          carriers: this.data.carriers,
          otherTypeCodes: this.phones()
            .filter((p) => p.phoneId !== phone?.phoneId)
            .map((p) => p.typeCode),
        },
        size: 'md',
        ariaLabel: mode === 'create' ? 'Add Phone Number' : mode === 'edit' ? 'Edit Phone Number' : 'View Phone Number',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.load();
      });
  }

  private deletePhone(phone: EmployeePhone): void {
    const employeeId = this.employee().employeeId;
    this.confirmations
      .confirm({ title: 'Confirm Delete', message: CONFIRM_DELETE_MESSAGE, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(employeeId, phone.phoneId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Successfully saved changes.');
          this.load();
        },
        error: (error: unknown) => {
          this.toasts.error(problemMessage(toApiProblem(error), 'The phone number could not be deleted.'));
          this.load();
        },
      });
  }
}
