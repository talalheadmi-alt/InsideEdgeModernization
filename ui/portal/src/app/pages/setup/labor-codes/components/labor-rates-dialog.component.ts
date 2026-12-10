import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, finalize, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { SwitchComponent } from '../../../../shared/components/ui/switch/switch.component';
import { LaborCodesApiService } from '../services/labor-codes-api.service';
import {
  LaborRateClientOption,
  LaborRateContractOption,
  LaborRateCopyResult,
  LaborRateProblemCodes,
  LaborRateSheet,
  SubFormPermission,
} from '../models/labor-codes.models';
import {
  CarryOptions,
  ClockTime,
  DEFAULT_CARRY_OPTIONS,
  LABOR_RATE_DAYS,
  LABOR_RATE_HOURS,
  Meridiem,
  RateGrid,
  RatePart,
  applyCellValue,
  buildGrid,
  buildSaveCells,
  changedHours,
  dayRangeError,
  discardChanges,
  formatRatePart,
  isPartChanged,
  overnightRangeError,
  parseRateInput,
} from '../rules/labor-rates.rules';

export interface LaborRatesDialogData {
  /** The legacy sub-form permission "labor rates" of "Client Profile". */
  permission: SubFormPermission;
}

export type LaborRatesTab = 'rates' | 'options' | 'copy';

export const DISCARD_RATES_MESSAGE = 'You have unsaved labor rate changes. Discard them?';
/** Legacy message 117 (iDEFAULTLBRRTE). */
export const STANDARD_RATES_QUESTION = 'The contract to copy from was not found. Do you want to fill in the standard labor rates instead?';
const CONFLICT_MESSAGE = 'Labor rates of this contract were changed by another user. The rates were not saved; reload them and enter your changes again.';

type Option = { value: string; label: string };

const HOUR_OPTIONS: Option[] = Array.from({ length: 12 }, (_, i) => {
  const hour = String(i + 1).padStart(2, '0');
  return { value: String(i + 1), label: `${hour}:00` };
});
const MERIDIEM_OPTIONS: Option[] = [
  { value: 'AM', label: 'AM' },
  { value: 'PM', label: 'PM' },
];

/**
 * Labor Rates popup (legacy Client Profile\LaborRates.cs over dbo.cc_labor_rates): the 24 hour by 8 day grid of one
 * client contract with Rate/Min and Hrs per cell. Editing carries values like the legacy Options tab (Monday to the
 * weekdays of the same-day or overnight range, Sunday to Saturday and Holiday); Save Changes sends every day of the
 * changed hours with the timestamps that were read. The Copy tab replaces the rates with another contract's rates, or
 * with the standard rates when that contract is not found. Read-only without Update on "labor rates" or for a
 * finalized contract.
 */
@Component({
  selector: 'app-labor-rates-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, InputDirective, SelectFieldComponent, SpinnerComponent, SwitchComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './labor-rates-dialog.component.html',
})
export class LaborRatesDialogComponent {
  private readonly api = inject(LaborCodesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<LaborRatesDialogData>(DIALOG_DATA);

  readonly days = LABOR_RATE_DAYS;
  readonly hours = LABOR_RATE_HOURS;
  readonly parts: RatePart[] = ['rate', 'hours'];
  readonly hourOptions = HOUR_OPTIONS;
  readonly meridiemOptions = MERIDIEM_OPTIONS;
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly canUpdatePermission = this.data.permission === 'Update';

  readonly tab = signal<LaborRatesTab>('rates');
  readonly clientSearch = signal('');
  readonly searchingClients = signal(false);
  readonly clients = signal<LaborRateClientOption[]>([]);
  readonly clientId = signal<number | null>(null);
  readonly contracts = signal<LaborRateContractOption[]>([]);
  readonly contractCd = signal('');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly sheet = signal<LaborRateSheet | null>(null);
  readonly grid = signal<RateGrid>(buildGrid([]));
  readonly error = signal<string | null>(null);
  readonly cellError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly options = signal<CarryOptions>({ ...DEFAULT_CARRY_OPTIONS });
  readonly copyClientId = signal('');
  readonly copyContractCd = signal('');
  readonly copyError = signal<string | null>(null);

  readonly canEdit = computed(() => this.canUpdatePermission && !!this.sheet() && !this.sheet()!.isFinalized);
  readonly changedCount = computed(() => changedHours(this.grid()).length);
  readonly dirty = computed(() => this.changedCount() > 0);
  readonly dayRangeError = computed(() => dayRangeError(this.options()));
  readonly overnightRangeError = computed(() => overnightRangeError(this.options()));
  readonly clientOptions = computed<Option[]>(() =>
    this.clients().map((client) => ({
      value: String(client.clientId),
      label: `${client.clientId} - ${client.clientName}${client.activeInd === 'Y' ? '' : ' (inactive)'}`,
    })),
  );
  readonly contractOptions = computed<Option[]>(() =>
    this.contracts().map((contract) => ({
      value: contract.contractCd,
      label: `${contract.contractCd}${contract.contractName ? ' - ' + contract.contractName.trim() : ''} (${contract.rateCount} rates)${
        contract.finalizedInd === 'Y' ? ' - finalized' : ''
      }`,
    })),
  );
  readonly title = computed(() => {
    const sheet = this.sheet();
    return sheet ? `Labor Rates - Client ${sheet.clientId}, Contract ${sheet.contractCd}` : 'Labor Rates';
  });

  setTab(tab: LaborRatesTab): void {
    this.tab.set(tab);
  }

  onClientSearch(event: Event): void {
    this.clientSearch.set((event.target as HTMLInputElement).value);
  }

  /** Clients with contracts by id or by the first letters of the name. */
  findClients(): void {
    const text = this.clientSearch().trim();
    if (!text || this.searchingClients()) return;
    this.searchingClients.set(true);
    this.error.set(null);
    this.api
      .rateClients(text)
      .pipe(
        finalize(() => this.searchingClients.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (clients) => {
          this.clients.set(clients);
          if (clients.length === 1) this.selectClient(String(clients[0].clientId));
          else if (!clients.length) this.error.set('No client with contracts matches the search.');
        },
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The clients could not be loaded.')),
      });
  }

  selectClient(value: string): void {
    const id = Number(value);
    if (!Number.isInteger(id) || id === this.clientId()) return;
    this.whenNoChanges(() => {
      this.clientId.set(id);
      this.contractCd.set('');
      this.contracts.set([]);
      this.resetSheet();
      this.loadContracts(id);
    });
  }

  selectContract(value: string): void {
    const clientId = this.clientId();
    if (clientId === null || !value || value === this.contractCd()) return;
    this.whenNoChanges(() => this.openSheet(clientId, value));
  }

  /** Legacy LoadLaborRate. */
  openSheet(clientId: number, contractCd: string): void {
    this.contractCd.set(contractCd);
    this.loading.set(true);
    this.error.set(null);
    this.cellError.set(null);
    this.conflict.set(false);
    this.api
      .rates(clientId, contractCd)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (sheet) => this.showSheet(sheet),
        error: (error: unknown) => {
          this.resetSheet();
          this.error.set(this.messageOf(error, 'The labor rates could not be loaded.'));
        },
      });
  }

  reload(): void {
    const sheet = this.sheet();
    if (sheet) this.openSheet(sheet.clientId, sheet.contractCd);
  }

  display(hour: number, day: number, part: RatePart): string {
    const cell = this.grid()[hour][day];
    return formatRatePart(part === 'rate' ? cell.rate : cell.hours, part);
  }

  changed(hour: number, day: number, part: RatePart): boolean {
    return isPartChanged(this.grid()[hour][day], part);
  }

  cellLabel(hour: number, day: number, part: RatePart): string {
    return `${this.days[day]} ${this.hours[hour]} ${part === 'rate' ? 'Rate/Min' : 'Hrs'}`;
  }

  /** Changed cells are highlighted like the brown text of the legacy grid. */
  cellClass(hour: number, day: number, part: RatePart): string {
    const width = part === 'rate' ? 'w-20' : 'w-16';
    const base = `${width} h-8 rounded-md border px-2 text-end text-sm tabular-nums focus:outline-hidden focus:ring-2 focus:ring-brand-500/20`;
    if (this.changed(hour, day, part)) {
      return `${base} border-orange-300 bg-orange-50 font-semibold text-orange-700 dark:border-orange-500/40 dark:bg-orange-500/10 dark:text-orange-400`;
    }
    return this.canEdit()
      ? `${base} border-gray-200 bg-white text-gray-800 dark:border-gray-800 dark:bg-gray-900 dark:text-white/90`
      : `${base} cursor-default border-gray-100 bg-gray-50 text-gray-700 dark:border-gray-800 dark:bg-white/[0.03] dark:text-gray-300`;
  }

  /** Legacy header colors: Sunday and Saturday brown, Holiday red. */
  dayHeaderClass(day: number): string {
    if (day === 0 || day === 6) return 'text-orange-600 dark:text-orange-400';
    if (day === 7) return 'text-error-600 dark:text-error-500';
    return 'text-gray-700 dark:text-gray-300';
  }

  commitOnEnter(event: Event): void {
    event.preventDefault();
    (event.target as HTMLInputElement).blur();
  }

  /** Legacy CellEndEdit: a value in the wrong format is put back; a changed value is carried by the options. */
  commitCell(event: Event, hour: number, day: number, part: RatePart): void {
    const input = event.target as HTMLInputElement;
    if (!this.canEdit()) {
      input.value = this.display(hour, day, part);
      return;
    }
    const cell = this.grid()[hour][day];
    const previous = part === 'rate' ? cell.rate : cell.hours;
    if (!input.value.trim() && previous === null) return;
    const parsed = parseRateInput(input.value);
    if ('error' in parsed) {
      this.cellError.set(`${this.cellLabel(hour, day, part)}: ${parsed.error}`);
      input.value = this.display(hour, day, part);
      return;
    }
    this.cellError.set(null);
    if (parsed.value !== previous) {
      this.grid.set(applyCellValue(this.grid(), hour, day, part, parsed.value, this.options()));
    }
    input.value = this.display(hour, day, part);
  }

  setOption(name: 'mondayToWeekdays' | 'sundayToSaturday' | 'sundayToHoliday', checked: boolean): void {
    this.options.update((options) => ({ ...options, [name]: checked }));
  }

  setTime(name: 'dayFrom' | 'dayTo' | 'overnightFrom' | 'overnightTo', part: 'hour' | 'meridiem', value: string): void {
    this.options.update((options) => {
      const time: ClockTime = { ...options[name] };
      if (part === 'hour') time.hour = Number(value);
      else time.meridiem = value as Meridiem;
      return { ...options, [name]: time };
    });
  }

  timeValue(name: 'dayFrom' | 'dayTo' | 'overnightFrom' | 'overnightTo', part: 'hour' | 'meridiem'): string {
    const time = this.options()[name];
    return part === 'hour' ? String(time.hour) : time.meridiem;
  }

  discard(): void {
    this.grid.set(discardChanges(this.grid()));
    this.cellError.set(null);
  }

  /** Legacy btnSaveChanges_Click (usp_ClientContractLaborRates mode SCM in one transaction). */
  save(): void {
    const sheet = this.sheet();
    if (!sheet || !this.canEdit() || this.saving() || !this.dirty()) return;
    const built = buildSaveCells(this.grid());
    if ('error' in built) {
      this.cellError.set(built.error);
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    this.conflict.set(false);
    this.api
      .saveRates({ clientId: sheet.clientId, contractCd: sheet.contractCd, rates: built.cells })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          // Legacy message 136: the number of rows processed.
          this.toasts.success(`${result.processedHours} labor rate row(s) were processed.`);
          this.showSheet(result.sheet);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict) this.conflict.set(true);
          else this.error.set(this.messageOf(error, 'The labor rates could not be saved.'));
        },
      });
  }

  onCopyClient(event: Event): void {
    this.copyClientId.set((event.target as HTMLInputElement).value.replace(/\D/g, '').slice(0, 10));
    (event.target as HTMLInputElement).value = this.copyClientId();
  }

  onCopyContract(event: Event): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.toUpperCase().slice(0, 18);
    input.value = value;
    this.copyContractCd.set(value);
  }

  /** Legacy btnCpyLbrRateFrmAnother_Click ("Do It!"). */
  copy(): void {
    const sheet = this.sheet();
    if (!sheet || !this.canEdit() || this.saving()) return;
    const contract = this.copyContractCd().trim();
    const client = this.copyClientId().trim();
    if (!contract) {
      this.copyError.set('Enter the contract to copy the labor rates from.');
      return;
    }
    if (!client) {
      this.copyError.set('Enter the client to copy the labor rates from.');
      return;
    }
    const fromClientId = Number(client);
    if (!Number.isSafeInteger(fromClientId) || fromClientId > 2147483647) {
      this.copyError.set('The client id is too large.');
      return;
    }
    if (fromClientId === sheet.clientId && contract === sheet.contractCd.trim().toUpperCase()) {
      this.copyError.set('Select a different contract to copy the labor rates from.');
      return;
    }
    this.copyError.set(null);
    this.whenNoChanges(() => this.runCopy(sheet, fromClientId, contract, false));
  }

  close(): void {
    this.whenNoChanges(() => this.dialogRef.close());
  }

  private runCopy(sheet: LaborRateSheet, fromClientId: number | null, fromContractCd: string | null, useStandardRates: boolean): void {
    this.saving.set(true);
    this.api
      .copyRates({ clientId: sheet.clientId, contractCd: sheet.contractCd, fromClientId, fromContractCd, useStandardRates })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => this.copied(result),
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === LaborRateProblemCodes.copySourceNotFound && !useStandardRates) {
            this.confirmations
              .confirm({ title: 'Use the standard labor rates?', message: STANDARD_RATES_QUESTION, confirmLabel: 'Yes', cancelLabel: 'No' })
              .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
              .subscribe(() => this.runCopy(sheet, null, null, true));
            return;
          }
          this.copyError.set(this.messageOf(error, 'The labor rates could not be copied.'));
        },
      });
  }

  private copied(result: LaborRateCopyResult): void {
    // Legacy message 139.
    this.toasts.success(`The labor rates were copied (${result.copiedRates} rates).`);
    this.copyClientId.set('');
    this.copyContractCd.set('');
    this.showSheet(result.sheet);
    this.tab.set('rates');
    const clientId = this.clientId();
    if (clientId !== null) this.loadContracts(clientId);
  }

  private showSheet(sheet: LaborRateSheet): void {
    this.sheet.set(sheet);
    this.grid.set(buildGrid(sheet.rates));
    this.cellError.set(null);
    this.conflict.set(false);
  }

  private resetSheet(): void {
    this.sheet.set(null);
    this.grid.set(buildGrid([]));
  }

  private loadContracts(clientId: number): void {
    this.api
      .rateContracts(clientId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (contracts) => this.contracts.set(contracts),
        error: (error: unknown) => this.error.set(this.messageOf(error, 'The contracts could not be loaded.')),
      });
  }

  /** Runs the action at once, or after the user agrees to discard the unsaved changes (legacy message 10001 on close). */
  private whenNoChanges(action: () => void): void {
    const ask: Observable<boolean> =
      this.dirty() && this.canEdit()
        ? this.confirmations.confirm({ title: 'Discard changes?', message: DISCARD_RATES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
        : of(true);
    ask.pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef)).subscribe(() => action());
  }

  private messageOf(error: unknown, fallback: string): string {
    const problem = toApiProblem(error);
    if (problem.status === 404) return 'The client contract was not found.';
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const messages = Object.values(problem.errors).flat();
      if (messages.length) return messages.join(' ');
    }
    return problemMessage(problem, fallback);
  }
}
