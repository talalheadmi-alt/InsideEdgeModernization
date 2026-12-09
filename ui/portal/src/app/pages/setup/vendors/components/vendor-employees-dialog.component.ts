import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { catchError, filter, finalize, forkJoin, of, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { VendorsApiService } from '../services/vendors-api.service';
import { SubFormPermission, VendorEmployeeCandidate, VendorEmployeeDto } from '../models/vendors.models';

export interface VendorEmployeesDialogData {
  vndrId: number;
  vndrName: string;
  /** The legacy sub-form permission "Vendor Employee". */
  permission: SubFormPermission;
}

/** "{empId} - {Last}, {First}" with the employee type. */
export function employeeLabel(row: { empId: number; empLastName?: string | null; empFirstName?: string | null; empTypeCd?: string | null }): string {
  const name = [row.empLastName?.trim(), row.empFirstName?.trim()].filter(Boolean).join(', ');
  const type = row.empTypeCd?.trim() ? ` (${row.empTypeCd.trim()})` : '';
  return `${row.empId} - ${name}${type}`;
}

/**
 * Vendor Employee popup (legacy Vendor\Vendor_Employee.cs): the technicians of a vendor. Employees come from the active
 * consultants of type TECH or TS; one employee belongs to one vendor only. Add and remove save at once.
 */
@Component({
  selector: 'app-vendor-employees-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './vendor-employees-dialog.component.html',
})
export class VendorEmployeesDialogComponent implements OnInit {
  private readonly api = inject(VendorsApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<VendorEmployeesDialogData>(DIALOG_DATA);

  readonly title = `Vendor Employees of ${this.data.vndrId} - ${this.data.vndrName}`;
  readonly canUpdate = this.data.permission === 'Update';
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly rows = signal<VendorEmployeeDto[]>([]);
  readonly candidates = signal<VendorEmployeeCandidate[]>([]);
  readonly selected = signal<string>('');

  /** Employees not assigned to any vendor yet (the legacy grid refuses the others with message 845). */
  readonly candidateOptions = computed(() =>
    this.candidates()
      .filter((candidate) => candidate.vndrId === null || candidate.vndrId === undefined)
      .map((candidate) => ({ value: String(candidate.empId), label: employeeLabel(candidate) })),
  );

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    forkJoin({
      rows: this.api.employees(this.data.vndrId),
      candidates: this.canUpdate ? this.api.employeeCandidates().pipe(catchError(() => of<VendorEmployeeCandidate[]>([]))) : of<VendorEmployeeCandidate[]>([]),
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ rows, candidates }) => {
          this.rows.set(rows);
          this.candidates.set(candidates);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The vendor employees could not be loaded.')),
      });
  }

  label(row: VendorEmployeeDto): string {
    return employeeLabel(row);
  }

  updated(row: VendorEmployeeDto): string {
    return formatLegacyDateTime(row.lastUpdateDt);
  }

  select(value: string): void {
    this.selected.set(value);
  }

  add(): void {
    const empId = Number(this.selected());
    if (!this.canUpdate || !empId || this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.api
      .addEmployee(this.data.vndrId, empId)
      .pipe(
        finalize(() => this.busy.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success(`Employee ${empId} was assigned to the vendor.`);
          this.selected.set('');
          this.load();
        },
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The employee could not be assigned.')),
      });
  }

  remove(row: VendorEmployeeDto): void {
    if (!this.canUpdate || this.busy()) return;
    this.confirmations
      .confirm({
        title: 'Remove employee?',
        message: `Remove ${employeeLabel(row)} from this vendor?`,
        confirmLabel: 'Remove',
        tone: 'danger',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          this.error.set(null);
          return this.api.removeEmployee(this.data.vndrId, row.empId, row.rowVersion).pipe(finalize(() => this.busy.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success(`Employee ${row.empId} was removed from the vendor.`);
          this.load();
        },
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The employee could not be removed.')),
      });
  }

  private messageOf(error: unknown, fallback: string): string {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.concurrencyConflict) return 'The assignment was changed by another user. The list was reloaded.';
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const messages = Object.values(problem.errors).flat();
      if (messages.length) return messages.join(' ');
    }
    return problemMessage(problem, fallback);
  }
}
