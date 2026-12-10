import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, HostListener, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, distinctUntilChanged, filter, finalize, map, of, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { EmployeeSalesQuotaApiService } from '../services/employee-sales-quota-api.service';
import { EmployeeSalesQuotaFormDialogComponent, QuotaFormDialogData } from './employee-sales-quota-form-dialog.component';
import { EmployeeSalesQuotaPercentageDialogComponent, PercentageDialogData } from './employee-sales-quota-percentage-dialog.component';
import {
  EMPLOYEE_SALES_QUOTA_MENU,
  EmployeeSalesQuota,
  EmployeeSearchResult,
  PercentageRowState,
  PercentageValues,
  QuotaRowState,
  QuotaValues,
  SaveEmployeeSalesQuotaRequest,
} from '../models/employee-sales-quota.models';
import {
  COMMISSION_NOT_PAID,
  COMMISSION_ON_ACCOUNT,
  COMMISSION_ON_TOTAL_ACCOUNT,
  COMM_NOT_PAID_CONFIRM_MESSAGE,
  CONFLICT_MESSAGE,
  DISCARD_CHANGES_MESSAGE,
  INVALID_EMPLOYEE_ID_MESSAGE,
  INVALID_EMPLOYEE_NAME_MESSAGE,
  NAME_SEARCH_MIN_LETTERS,
  RECORD_SAVED_MESSAGE,
  defaultQuotaEffectiveDate,
  formatCurrency,
  formatLegacyDate,
  formatTwoDecimals,
  percentageChanged,
  quotaChanged,
  sameDay,
} from '../rules/employee-sales-quota.rules';

export type EmployeeSearchMode = 'id' | 'name';

export const QUOTA_COLUMNS: DataTableColumn[] = [
  { key: 'effectiveDate', label: 'Effective Date' },
  { key: 'quotaAmount', label: 'Quota Amount' },
];

export const PERCENTAGE_COLUMNS: DataTableColumn[] = [
  { key: 'minimumPercentage', label: 'Min Percentage Value' },
  { key: 'maximumPercentage', label: 'Max Percentage Value' },
  { key: 'dollarsPerPercentagePoint', label: '$ Per % Point' },
  { key: 'effectiveDate', label: 'Effective Date' },
];

const UNSAVED_ROW_CLASS = 'bg-warning-50/50 dark:bg-warning-500/5';

/**
 * Maintain > Employees > Employee Sales Quota (legacy Employee\EmpSalesCommission.cs, "Employee Sales Commission Setup"):
 * pick an employee by id or last name, then keep its Sales Commission Payable choice, its quota amounts by effective
 * date and its quota percentages. The rows are added and edited in popups and kept on the page until Save, which writes
 * everything at once like the legacy form. The grids are read-only for an inactive employee, with Comm not Paid, and
 * without the Update permission. Saved rows cannot be deleted; a new row can be removed before Save.
 */
@Component({
  selector: 'app-employee-sales-quota-list',
  imports: [
    AlertComponent,
    ButtonComponent,
    DataTableCellDirective,
    DataTableComponent,
    InputDirective,
    PageBreadcrumbComponent,
    RowActionsMenuComponent,
    SelectFieldComponent,
    SpinnerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  templateUrl: './employee-sales-quota-list.component.html',
})
export class EmployeeSalesQuotaListComponent {
  private readonly api = inject(EmployeeSalesQuotaApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly name$ = new Subject<string>();
  private nextRowKey = 0;

  readonly title = 'Employee Sales Quota';
  readonly quotaColumns = QUOTA_COLUMNS;
  readonly percentageColumns = PERCENTAGE_COLUMNS;
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly onAccount = COMMISSION_ON_ACCOUNT;
  readonly onTotalAccount = COMMISSION_ON_TOTAL_ACCOUNT;
  readonly notPaid = COMMISSION_NOT_PAID;
  readonly modeOptions: { value: EmployeeSearchMode; label: string }[] = [
    { value: 'id', label: 'Employee ID' },
    { value: 'name', label: 'Employee Last Name' },
  ];

  readonly mode = signal<EmployeeSearchMode>('id');
  readonly idText = signal('');
  readonly nameText = signal('');
  readonly matches = signal<EmployeeSearchResult[]>([]);
  readonly searchError = signal<string | null>(null);
  readonly loading = signal(false);
  readonly canUpdate = signal(false);

  /** The screen as loaded or saved last. */
  readonly screen = signal<EmployeeSalesQuota | null>(null);
  readonly indicator = signal<string>(COMMISSION_NOT_PAID);
  readonly quotaRows = signal<QuotaRowState[]>([]);
  readonly percentageRows = signal<PercentageRowState[]>([]);
  readonly saving = signal(false);
  readonly saveErrors = signal<string[]>([]);
  readonly conflict = signal(false);
  readonly addingPercentages = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('employee-sales-quota'));
  readonly employee = computed(() => this.screen()?.employee ?? null);
  readonly active = computed(() => (this.employee()?.activeIndicator ?? '').trim().toUpperCase() === 'Y');
  /** Legacy gbCommisionInd: enabled for an active employee (and the Update permission). */
  readonly indicatorEditable = computed(() => this.canUpdate() && this.active());
  /** Legacy Getgridcolor("Mandatory"): the grids are editable unless Comm not Paid. */
  readonly gridsEditable = computed(() => this.indicatorEditable() && this.indicator() !== COMMISSION_NOT_PAID);
  /** Comm on Total Account is hidden on the legacy form; it is shown only for an employee that has it. */
  readonly showTotalAccount = computed(() => this.employee()?.commissionPayableIndicator === COMMISSION_ON_TOTAL_ACCOUNT);
  readonly gridsDirty = computed(() => this.quotaRows().some(quotaChanged) || this.percentageRows().some(percentageChanged));
  readonly dirty = computed(() => {
    const employee = this.employee();
    return !!employee && (this.gridsDirty() || this.indicator() !== employee.commissionPayableIndicator);
  });
  /** Legacy btnPerAdd: enabled while the employee has no percentage rows. */
  readonly canAddPercentages = computed(() => this.gridsEditable() && this.percentageRows().length === 0);
  readonly quotaTableRows = computed(() => this.quotaRows() as unknown as Record<string, unknown>[]);
  readonly percentageTableRows = computed(() => this.percentageRows() as unknown as Record<string, unknown>[]);
  readonly matchOptions = computed(() =>
    this.matches().map((m) => ({
      value: String(m.employeeId),
      label: `${m.lastName}, ${m.firstName} (${m.employeeId})${m.employeeTypeDescription ? ' - ' + m.employeeTypeDescription : ''}`,
    })),
  );
  readonly lastUpdatedBy = computed(() => {
    const employee = this.employee();
    return employee ? `${employee.lastUpdateUserId} - ${employee.lastUpdateUserName ?? ''}`.trim() : '';
  });
  readonly lastUpdatedDate = computed(() => formatLegacyDateTime(this.employee()?.lastUpdateDate));

  readonly rowKey = (row: Record<string, unknown>): string => String(row['key']);
  readonly quotaRowClass = (row: Record<string, unknown>): string => (quotaChanged(row as unknown as QuotaRowState) ? UNSAVED_ROW_CLASS : '');
  readonly percentageRowClass = (row: Record<string, unknown>): string => (percentageChanged(row as unknown as PercentageRowState) ? UNSAVED_ROW_CLASS : '');

  constructor() {
    this.permissions
      .levelOf(EMPLOYEE_SALES_QUOTA_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));

    // Legacy search control: the last names are looked up from the third letter.
    this.name$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        switchMap((text) =>
          text.length >= NAME_SEARCH_MIN_LETTERS
            ? this.api.searchByLastName(text).pipe(catchError(() => of<EmployeeSearchResult[]>([])))
            : of<EmployeeSearchResult[] | null>(null),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((matches) => {
        this.matches.set(matches ?? []);
        this.searchError.set(matches && !matches.length ? INVALID_EMPLOYEE_NAME_MESSAGE : null);
      });
  }

  /** Warn before the browser leaves the page with unsaved changes. */
  @HostListener('window:beforeunload', ['$event'])
  onBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.dirty()) event.preventDefault();
  }

  setMode(value: string): void {
    this.mode.set(value === 'name' ? 'name' : 'id');
    this.nameText.set('');
    this.matches.set([]);
    this.searchError.set(null);
  }

  /** Legacy Employee ID box: digits only, at most 9. */
  onIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 9);
    if (digits !== input.value) input.value = digits;
    this.idText.set(digits);
    this.searchError.set(null);
  }

  onNameInput(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.nameText.set(text);
    this.searchError.set(null);
    this.name$.next(text);
  }

  /** Legacy: picking a name switches back to "Employee ID" with the id filled in, then loads the employee. */
  pickMatch(value: string): void {
    this.mode.set('id');
    this.idText.set(value);
    this.matches.set([]);
    this.nameText.set('');
    this.find();
  }

  /** Legacy TextBoxOnLeave: loads the employee of the id (asks first when there are unsaved changes). */
  find(): void {
    const text = this.idText();
    const employeeId = Number(text);
    if (!text || !Number.isInteger(employeeId) || employeeId <= 0) {
      this.searchError.set(INVALID_EMPLOYEE_ID_MESSAGE);
      return;
    }
    this.confirmDiscard(() => this.load(employeeId));
  }

  load(employeeId: number): void {
    this.loading.set(true);
    this.searchError.set(null);
    this.api
      .get(employeeId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (screen) => this.applyScreen(screen),
        error: (error: unknown) => {
          this.clearScreen();
          this.searchError.set(problemMessage(toApiProblem(error), INVALID_EMPLOYEE_ID_MESSAGE));
        },
      });
  }

  /** Reloads the employee (after a change by another user). */
  reload(): void {
    const employee = this.employee();
    if (employee) this.load(employee.employeeId);
  }

  /** Legacy Reset: clears the screen (asks first when there are unsaved changes). */
  reset(): void {
    this.confirmDiscard(() => {
      this.mode.set('id');
      this.idText.set('');
      this.nameText.set('');
      this.matches.set([]);
      this.searchError.set(null);
      this.clearScreen();
    });
  }

  /** Legacy Print (CommonUtility.PrintScreen). */
  print(): void {
    window.print();
  }

  /**
   * Legacy Sales Commission Payable radio buttons. Comm not Paid makes both grids read-only and, after the legacy 1036
   * question when the grids have unsaved changes, discards those changes.
   */
  setIndicator(value: string): void {
    if (!this.indicatorEditable() || value === this.indicator()) {
      this.syncRadios();
      return;
    }
    if (value !== COMMISSION_NOT_PAID || !this.gridsDirty()) {
      this.indicator.set(value);
      if (value === COMMISSION_NOT_PAID) this.resetGrids();
      this.syncRadios();
      return;
    }
    this.confirmations
      .confirm({ title: 'Comm not Paid', message: COMM_NOT_PAID_CONFIRM_MESSAGE, confirmLabel: 'Yes', cancelLabel: 'No' })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((yes) => {
        if (yes) {
          this.indicator.set(COMMISSION_NOT_PAID);
          this.resetGrids();
        }
        this.syncRadios();
      });
  }

  /** Legacy btnAd: a new row with the default Effective Date (the current month, or the month after the latest row). */
  addQuota(): void {
    const screen = this.screen();
    if (!screen || !this.gridsEditable()) return;
    const effectiveDate = defaultQuotaEffectiveDate(
      this.quotaRows().map((row) => row.effectiveDate),
      screen.currentMonthStart,
    );
    this.openQuota(null, { effectiveDate, quotaAmount: null });
  }

  quotaActions(row: Record<string, unknown>): RowActionItem[] {
    if (!this.gridsEditable()) return [];
    const items: RowActionItem[] = [{ id: 'edit', label: 'Edit', icon: 'edit', testId: 'quota-edit' }];
    // Legacy btnDelete removes a row that is not saved yet; saved rows cannot be deleted.
    if (!(row as unknown as QuotaRowState).saved) items.push({ id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'quota-delete' });
    return items;
  }

  onQuotaAction(id: string, row: Record<string, unknown>): void {
    const state = this.quotaRows().find((item) => item.key === row['key']);
    if (!state || !this.gridsEditable()) return;
    if (id === 'edit') this.openQuota(state, { effectiveDate: state.effectiveDate, quotaAmount: state.quotaAmount });
    if (id === 'delete' && !state.saved) this.quotaRows.update((rows) => rows.filter((item) => item.key !== state.key));
  }

  /** Legacy btnPerAdd: copies the default percentages (employee 0), dated the first day of the current month. */
  addPercentages(): void {
    if (!this.canAddPercentages() || this.addingPercentages()) return;
    this.addingPercentages.set(true);
    this.api
      .defaultPercentages()
      .pipe(
        finalize(() => this.addingPercentages.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) =>
          this.percentageRows.set(
            rows.map((row) => ({
              key: this.newKey(),
              minimumPercentage: row.minimumPercentage,
              maximumPercentage: row.maximumPercentage,
              dollarsPerPercentagePoint: row.dollarsPerPercentagePoint,
              effectiveDate: row.effectiveDate,
              saved: null,
            })),
          ),
        error: (error: unknown) => this.toasts.error(problemMessage(toApiProblem(error), 'The default percentages could not be loaded.')),
      });
  }

  percentageActions(): RowActionItem[] {
    return this.gridsEditable() ? [{ id: 'edit', label: 'Edit', icon: 'edit', testId: 'percentage-edit' }] : [];
  }

  onPercentageAction(id: string, row: Record<string, unknown>): void {
    const state = this.percentageRows().find((item) => item.key === row['key']);
    if (!state || id !== 'edit' || !this.gridsEditable()) return;
    const employee = this.employee()!;
    this.dialogs
      .open<PercentageValues, PercentageDialogData>(EmployeeSalesQuotaPercentageDialogComponent, {
        data: {
          employee,
          values: {
            minimumPercentage: state.minimumPercentage,
            maximumPercentage: state.maximumPercentage,
            dollarsPerPercentagePoint: state.dollarsPerPercentagePoint,
            effectiveDate: state.effectiveDate,
          },
          otherKeys: this.percentageRows().filter((item) => item.key !== state.key),
          rowCount: this.percentageRows().length,
        },
        size: 'md',
        ariaLabel: 'Edit Quota Percentage',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((values) => {
        if (!values) return;
        const dateChanged = !sameDay(values.effectiveDate, state.effectiveDate);
        this.percentageRows.update((rows) =>
          rows.map((item) => {
            if (item.key === state.key) return { ...item, ...values };
            // Legacy dgPercentage_CellEndEdit: a changed Effective Date is copied to every row.
            return dateChanged ? { ...item, effectiveDate: values.effectiveDate } : item;
          }),
        );
      });
  }

  /** Legacy btnSave: the indicator and every row of both grids, in one request. */
  save(): void {
    const employee = this.employee();
    if (!employee || !this.canUpdate() || !this.dirty() || this.saving()) return;
    const request: SaveEmployeeSalesQuotaRequest = {
      commissionPayableIndicator: this.indicator(),
      employeeRowVersion: employee.rowVersion,
      quotas: this.quotaRows().map((row) => ({
        originalEffectiveDate: row.saved?.effectiveDate ?? null,
        rowVersion: row.saved?.rowVersion ?? null,
        effectiveDate: row.effectiveDate,
        quotaAmount: Number(row.quotaAmount),
      })),
      percentages: this.percentageRows().map((row) => ({
        original: row.saved
          ? {
              minimumPercentage: row.saved.minimumPercentage,
              maximumPercentage: row.saved.maximumPercentage,
              dollarsPerPercentagePoint: row.saved.dollarsPerPercentagePoint,
            }
          : null,
        rowVersion: row.saved?.rowVersion ?? null,
        minimumPercentage: Number(row.minimumPercentage),
        maximumPercentage: Number(row.maximumPercentage),
        dollarsPerPercentagePoint: Number(row.dollarsPerPercentagePoint),
        effectiveDate: row.effectiveDate,
      })),
    };
    this.saving.set(true);
    this.saveErrors.set([]);
    this.conflict.set(false);
    this.api
      .save(employee.employeeId, request)
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.applyScreen(saved);
          this.toasts.success(RECORD_SAVED_MESSAGE);
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  legacyDate(value: unknown): string {
    return formatLegacyDate(value as string | null);
  }

  money(value: unknown): string {
    return formatCurrency(value as number | null);
  }

  decimal(value: unknown): string {
    return formatTwoDecimals(value as number | null);
  }

  isUnsavedQuota(row: Record<string, unknown>): boolean {
    return quotaChanged(row as unknown as QuotaRowState);
  }

  isUnsavedPercentage(row: Record<string, unknown>): boolean {
    return percentageChanged(row as unknown as PercentageRowState);
  }

  private openQuota(row: QuotaRowState | null, values: QuotaFormDialogData['values']): void {
    const employee = this.employee();
    if (!employee) return;
    this.dialogs
      .open<QuotaValues, QuotaFormDialogData>(EmployeeSalesQuotaFormDialogComponent, {
        data: {
          mode: row ? 'edit' : 'create',
          employee,
          values,
          otherDates: this.quotaRows()
            .filter((item) => item.key !== row?.key)
            .map((item) => item.effectiveDate),
        },
        size: 'md',
        ariaLabel: row ? 'Edit Quota' : 'Add Quota',
        disableClose: true,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (!result) return;
        if (row) {
          this.quotaRows.update((rows) => rows.map((item) => (item.key === row.key ? { ...item, ...result } : item)));
        } else {
          this.quotaRows.update((rows) => [...rows, { key: this.newKey(), ...result, saved: null }]);
        }
      });
  }

  private applyScreen(screen: EmployeeSalesQuota): void {
    this.screen.set(screen);
    this.idText.set(String(screen.employee.employeeId));
    this.indicator.set(screen.employee.commissionPayableIndicator);
    this.saveErrors.set([]);
    this.conflict.set(false);
    this.resetGrids();
    this.syncRadios();
  }

  private resetGrids(): void {
    const screen = this.screen();
    this.quotaRows.set(
      (screen?.quotas ?? []).map((row) => ({ key: this.newKey(), effectiveDate: row.effectiveDate, quotaAmount: row.quotaAmount, saved: row })),
    );
    this.percentageRows.set(
      (screen?.percentages ?? []).map((row) => ({
        key: this.newKey(),
        minimumPercentage: row.minimumPercentage,
        maximumPercentage: row.maximumPercentage,
        dollarsPerPercentagePoint: row.dollarsPerPercentagePoint,
        effectiveDate: row.effectiveDate ?? '',
        saved: row,
      })),
    );
  }

  private clearScreen(): void {
    this.screen.set(null);
    this.indicator.set(COMMISSION_NOT_PAID);
    this.quotaRows.set([]);
    this.percentageRows.set([]);
    this.saveErrors.set([]);
    this.conflict.set(false);
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(true);
      return;
    }
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      this.saveErrors.set(Object.values(problem.errors).flat());
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.saveErrors.set([problemMessage(problem, 'The sales commission setup could not be saved. Try again.') + reference]);
  }

  private confirmDiscard(action: () => void): void {
    if (!this.dirty()) {
      action();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => action());
  }

  /** Keeps the radio buttons on the indicator when a choice was refused. */
  private syncRadios(): void {
    this.host.nativeElement
      .querySelectorAll<HTMLInputElement>('input[name="commission-payable"]')
      .forEach((input) => (input.checked = input.value === this.indicator()));
  }

  private newKey(): string {
    this.nextRowKey += 1;
    return `row-${this.nextRowKey}`;
  }
}
