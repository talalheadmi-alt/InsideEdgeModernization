import { DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { VendorsApiService } from '../services/vendors-api.service';
import { VendorEmployeeMatch } from '../models/vendors.models';

export type VendorFindByEmployeeResult = { vndrId: number } | undefined;

export type EmployeeSearchBy = 'empId' | 'lastName';

/** Legacy message 814 (no vendor for the employee id). */
export const INVALID_EMPLOYEE_MESSAGE = 'No vendor has this employee.';
/** Legacy message 821. */
export const INVALID_LAST_NAME_MESSAGE = 'Please enter a valid Employee Last Name.';

/**
 * The legacy Vendor search by "Employee ID" or "Employee Last Name": finds the vendors of an employee (vndr_emp) and
 * returns the one the user opens.
 */
@Component({
  selector: 'app-vendor-find-by-employee-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, InputDirective, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './vendor-find-by-employee-dialog.component.html',
})
export class VendorFindByEmployeeDialogComponent {
  private readonly api = inject(VendorsApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<VendorFindByEmployeeResult>>(DialogRef);

  readonly searchByOptions = [
    { value: 'empId', label: 'Employee ID' },
    { value: 'lastName', label: 'Employee Last Name' },
  ];
  readonly searchBy = signal<EmployeeSearchBy>('lastName');
  readonly text = signal('');
  readonly loading = signal(false);
  readonly searched = signal(false);
  readonly error = signal<string | null>(null);
  readonly rows = signal<VendorEmployeeMatch[]>([]);

  setSearchBy(value: string): void {
    this.searchBy.set(value === 'empId' ? 'empId' : 'lastName');
    this.text.set('');
    this.rows.set([]);
    this.searched.set(false);
    this.error.set(null);
  }

  onInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    // Legacy search box: digits only for the Employee ID, no spaces.
    const value = this.searchBy() === 'empId' ? input.value.replace(/\D/g, '') : input.value.replace(/\s/g, '');
    if (value !== input.value) input.value = value;
    this.text.set(value);
  }

  search(): void {
    const text = this.text().trim();
    this.error.set(null);
    if (!text) {
      this.error.set(this.searchBy() === 'empId' ? 'Enter an employee ID.' : INVALID_LAST_NAME_MESSAGE);
      return;
    }
    this.loading.set(true);
    const query = this.searchBy() === 'empId' ? { empId: Number(text) } : { lastName: text };
    this.api
      .findByEmployee(query)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => {
          this.rows.set(rows);
          this.searched.set(true);
          if (!rows.length) this.error.set(this.searchBy() === 'empId' ? INVALID_EMPLOYEE_MESSAGE : INVALID_LAST_NAME_MESSAGE);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The vendors could not be searched.')),
      });
  }

  open(row: VendorEmployeeMatch): void {
    this.dialogRef.close({ vndrId: row.vndrId });
  }
}
