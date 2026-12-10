import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, finalize, map } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../../shared/components/ui/pagination/pagination.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { PAGE_SIZE_OPTIONS } from '../../state/setup-list-state';
import { ZipCodeAssignmentApiService } from '../services/zip-code-assignment-api.service';
import { Paged, TechnicianOption, UnassignedColumn, UnassignedOperator, UnassignedZipCode, ZipCountry } from '../models/zip-code-assignment.models';
import {
  ASSIGN_REQUIRED_MESSAGE,
  CONCURRENCY_MESSAGE,
  FILTER_VALUE_MAX_LENGTH,
  INVALID_TECHNICIAN_MESSAGE,
  UNASSIGNED_EXPORTED_MESSAGE,
  UNASSIGNED_NO_DATA_MESSAGE,
  UNASSIGNED_NOT_FOUND_MESSAGE,
  UNASSIGNED_OPERATORS,
  UNASSIGNED_SAVED_MESSAGE,
  exportFileName,
  technicianIdOf,
  technicianLabel,
  toCsv,
  unassignedColumnsFor,
  unassignedFilterError,
} from '../rules/zip-code-assignment.rules';

export interface UnassignedDialogData {
  country: ZipCountry;
  /** Update level of the legacy sub-form permission btnUnasszip; View makes the popup read-only. */
  canUpdate: boolean;
}

export interface UnassignedDialogResult {
  saved: boolean;
}

interface AppliedFilter {
  column: UnassignedColumn;
  operator?: UnassignedOperator;
  value?: string;
}

/** A technician typed in the Assign column of a row. */
interface PendingAssignment {
  row: UnassignedZipCode;
  text: string;
  employeeId: number | null;
}

const PAGE_SIZE = 50;

/**
 * The legacy Unassigned Zip Code popup (Employee\UnassingnedZipcode.cs): the zip codes of the country no technician has,
 * filtered by one column, paged on the server; a technician picked in the Assign column of a row gets that zip code on
 * Save. Leaving the page, filtering, resetting or closing with unsaved assignments asks to save them first (legacy 20002).
 */
@Component({
  selector: 'app-unassigned-zip-codes-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, InputDirective, PaginationComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './unassigned-zip-codes-dialog.component.html',
})
export class UnassignedZipCodesDialogComponent {
  private readonly api = inject(ZipCodeAssignmentApiService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly dialogRef = inject<DialogRef<UnassignedDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<UnassignedDialogData>(DIALOG_DATA);
  readonly country = this.data.country;
  readonly canUpdate = this.data.canUpdate;
  readonly title = 'Unassigned Zip Code';
  readonly subtitle = `Unassigned Zipcodes for ${this.country}`;
  readonly columnOptions = unassignedColumnsFor(this.country);
  readonly operatorOptions = UNASSIGNED_OPERATORS;
  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly valueMaxLength = FILTER_VALUE_MAX_LENGTH;
  readonly listId = 'unassigned-zip-technicians';
  readonly isUnitedStates = this.country === 'US';
  readonly emptyText = UNASSIGNED_NOT_FOUND_MESSAGE;

  readonly column = signal<UnassignedColumn | ''>('');
  readonly operator = signal<UnassignedOperator | ''>('');
  readonly value = signal('');
  readonly result = signal<Paged<UnassignedZipCode> | null>(null);
  readonly pageSize = signal(PAGE_SIZE);
  readonly technicians = signal<TechnicianOption[]>([]);
  readonly pending = signal<ReadonlyMap<string, PendingAssignment>>(new Map());
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  private applied: AppliedFilter = { column: 'all' };
  private saved = false;

  readonly filterDisabled = computed(() => !this.column() || this.column() === 'all');
  readonly numericValue = computed(() => this.column() === 'zone');
  readonly rows = computed(() => this.result()?.items ?? []);
  readonly pendingCount = computed(() => [...this.pending().values()].filter((p) => p.text.trim()).length);
  readonly invalidCount = computed(() => [...this.pending().values()].filter((p) => p.text.trim() && p.employeeId === null).length);

  constructor() {
    this.api
      .technicians('')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (technicians) => this.technicians.set(technicians), error: () => undefined });
    this.load(1);
  }

  technicianText(technician: TechnicianOption): string {
    return technicianLabel(technician);
  }

  rowKey(row: UnassignedZipCode): string {
    return `${row.zip.trim()}|${row.state.trim()}|${(row.fips ?? '').trim()}|${(row.areaCode ?? '').trim()}`;
  }

  assignText(row: UnassignedZipCode): string {
    return this.pending().get(this.rowKey(row))?.text ?? '';
  }

  rowInvalid(row: UnassignedZipCode): boolean {
    const entry = this.pending().get(this.rowKey(row));
    return !!entry && !!entry.text.trim() && entry.employeeId === null;
  }

  /** Legacy cmbColumn: "All Column" clears and disables the operator and the value. */
  setColumn(value: string): void {
    this.column.set(value as UnassignedColumn);
    this.value.set('');
    if (value === 'all') this.operator.set('');
    this.error.set(null);
  }

  setOperator(value: string): void {
    this.operator.set(value as UnassignedOperator);
  }

  onValueInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    // Legacy: the Zone value box takes digits only, the text box no spaces.
    const cleaned = (this.numericValue() ? input.value.replace(/\D/g, '') : input.value.replace(/\s/g, '')).slice(0, FILTER_VALUE_MAX_LENGTH);
    if (cleaned !== input.value) input.value = cleaned;
    this.value.set(cleaned);
  }

  /** A technician typed or picked in the Assign column of a row (the legacy combo of the grid). */
  onAssignInput(row: UnassignedZipCode, event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    const id = technicianIdOf(text);
    const technician = id === null ? undefined : this.technicians().find((t) => t.employeeId === id);
    const next = new Map(this.pending());
    if (!text.trim()) next.delete(this.rowKey(row));
    else next.set(this.rowKey(row), { row, text, employeeId: technician ? technician.employeeId : null });
    this.pending.set(next);
    this.error.set(null);
  }

  /** Legacy OK: the filter of the boxes, from the first page. */
  ok(): void {
    const message = unassignedFilterError(this.column(), this.operator(), this.value());
    if (message) {
      this.error.set(message);
      return;
    }
    const filter: AppliedFilter =
      this.column() === 'all' ? { column: 'all' } : { column: this.column() as UnassignedColumn, operator: this.operator() as UnassignedOperator, value: this.value().trim() };
    this.whenSaved(() => {
      this.applied = filter;
      this.load(1);
    });
  }

  onPageChange(page: number): void {
    this.whenSaved(() => this.load(page));
  }

  onPageSizeChange(pageSize: number): void {
    this.whenSaved(() => {
      this.pageSize.set(pageSize);
      this.load(1);
    });
  }

  /** Legacy Reset: the filter boxes and the list without filter. */
  reset(): void {
    this.whenSaved(() => {
      this.column.set('');
      this.operator.set('');
      this.value.set('');
      this.applied = { column: 'all' };
      this.error.set(null);
      this.load(1);
    });
  }

  /** Legacy Save: the rows with a technician in the Assign column. */
  save(after?: () => void): void {
    if (!this.canUpdate || this.saving()) return;
    if (this.invalidCount()) {
      this.error.set(INVALID_TECHNICIAN_MESSAGE);
      return;
    }
    const zipCodes = [...this.pending().values()]
      .filter((p) => p.employeeId !== null)
      .map((p) => ({ zip: p.row.zip.trim(), state: p.row.state.trim(), fips: p.row.fips?.trim() || null, employeeId: p.employeeId as number }));
    if (!zipCodes.length) {
      this.error.set(ASSIGN_REQUIRED_MESSAGE);
      return;
    }
    this.error.set(null);
    this.saving.set(true);
    this.api
      .assignUnassigned({ country: this.country, zipCodes })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.saved = true;
          this.pending.set(new Map());
          this.toasts.success(UNASSIGNED_SAVED_MESSAGE);
          if (after) after();
          else this.load(1);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict) {
            this.error.set(CONCURRENCY_MESSAGE);
            this.pending.set(new Map());
            this.load(this.result()?.page ?? 1, true);
            return;
          }
          const messages = Object.values(problem.errors ?? {}).flat();
          this.error.set(messages.length ? messages.join(' ') : problemMessage(problem, 'The zip codes could not be assigned.'));
        },
      });
  }

  /** Legacy Export to Excel: the rows of the page as a CSV file Excel opens. */
  exportRows(): void {
    const rows = this.rows();
    if (!rows.length) {
      this.error.set(UNASSIGNED_NO_DATA_MESSAGE);
      return;
    }
    const headers = this.isUnitedStates ? ['Zip Code', 'Zone', 'Fips', 'State', 'Area Code'] : ['Zip Code', 'Province', 'Area Code'];
    const lines = rows.map((r) => (this.isUnitedStates ? [r.zip, r.zone, r.fips, r.state, r.areaCode] : [r.zip, r.state, r.areaCode]));
    this.download(exportFileName(new Date()), toCsv(headers, lines));
    this.toasts.success(UNASSIGNED_EXPORTED_MESSAGE);
  }

  print(): void {
    window.print();
  }

  /** Legacy Close: unsaved assignments are saved or dropped first. */
  close(): void {
    this.whenSaved(() => this.dialogRef.close({ saved: this.saved }));
  }

  /** Saves the file in the browser (kept apart so tests can replace it). */
  download(fileName: string, content: string): void {
    const url = URL.createObjectURL(new Blob([content], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  /** Legacy CheckModifications: with unsaved assignments ask to save them (Save) or drop them (Discard), then go on. */
  private whenSaved(next: () => void): void {
    if (!this.canUpdate || !this.pendingCount()) {
      next();
      return;
    }
    this.askToSave().subscribe((save) => {
      if (save) {
        this.save(next);
      } else {
        this.pending.set(new Map());
        next();
      }
    });
  }

  private askToSave(): Observable<boolean> {
    return this.confirmations
      .confirm({ title: this.title, message: 'Do you want to save the zip codes you assigned?', confirmLabel: 'Save', cancelLabel: 'Discard' })
      .pipe(map((answer) => answer === true));
  }

  private load(page: number, keepError = false): void {
    if (!keepError) this.error.set(null);
    this.loading.set(true);
    this.api
      .unassigned({ country: this.country, ...this.applied, page, pageSize: this.pageSize() })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => this.result.set(result),
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          const messages = Object.values(problem.errors ?? {}).flat();
          this.error.set(messages.length ? messages.join(' ') : problemMessage(problem, 'The unassigned zip codes could not be loaded.'));
        },
      });
  }

}
