import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, filter, finalize, forkJoin, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../../core/services/toast.service';
import { FlagSwitchComponent } from '../../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../../shared/components/ui/textarea/textarea.directive';
import { applyProblemToForm, serverError } from '../../../../../shared/utils/form-errors';
import { formatLegacyDateTime } from '../../../warehouses/rules/warehouse-form.rules';
import {
  MAX_SERIAL_ATTRIBUTES,
  ReportClientOption,
  ReportCodeOption,
  ReportContractOption,
  ReportLookupOption,
  SerialAttributeOption,
  emailListValidator,
  joinList,
  splitList,
  toggleItem,
} from '../../shared/automated-report.shared';
import { ClientInventoryApiService } from '../services/client-inventory-api.service';
import { Bit, ClientInventoryReportDto, ClientInventoryReportRequest, Flag } from '../models/client-inventory.models';

export type ClientInventoryDialogMode = 'create' | 'edit' | 'view';

export interface ClientInventoryFormDialogData {
  mode: ClientInventoryDialogMode;
  recordId?: number;
}

export type ClientInventoryFormDialogResult = { kind: 'saved'; record: ClientInventoryReportDto } | { kind: 'missing' };

/** Legacy message 7003. */
export const SAVED_MESSAGE = 'Changes saved successfully.';
const CONFLICT_MESSAGE = 'This report was changed by another user after you opened it. Reload it to see the changes, then save again.';

type TextControl = 'clientId' | 'toEmail' | 'bccEmail' | 'rptFreq' | 'rptFormat' | 'comments';
type Option = { value: string; label: string };

const toBit = (flag: string): Bit => (flag === 'Y' ? 1 : 0);
const toFlag = (bit: number | null | undefined): string => (bit === 1 ? 'Y' : 'N');

/** Add or edit one Client Inventory report (legacy MaintainUnified, ClientInventoryReport mode, one grid row). */
@Component({
  selector: 'app-client-inventory-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent, TextareaDirective],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './client-inventory-form-dialog.component.html',
})
export class ClientInventoryFormDialogComponent implements OnInit {
  private readonly api = inject(ClientInventoryApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<ClientInventoryFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ClientInventoryFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly maxAttributes = MAX_SERIAL_ATTRIBUTES;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<ClientInventoryReportDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly submitted = signal(false);
  readonly allowMultipleContracts = signal(false);
  readonly clients = signal<ReportClientOption[]>([]);
  readonly contracts = signal<ReportContractOption[]>([]);
  readonly attributes = signal<SerialAttributeOption[]>([]);
  readonly reportTypes = signal<ReportLookupOption[]>([]);
  readonly shortageTypes = signal<ReportLookupOption[]>([]);
  readonly frequencies = signal<ReportCodeOption[]>([]);
  readonly formats = signal<ReportCodeOption[]>([]);
  readonly pickedContracts = signal<string[]>([]);
  readonly pickedAttributes = signal<string[]>([]);

  readonly form = new FormGroup({
    clientId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    toEmail: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(1500), emailListValidator()] }),
    bccEmail: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(250), emailListValidator()] }),
    rptFreq: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    rptFormat: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    reportType: new FormControl('0', { nonNullable: true }),
    onlyShortages: new FormControl('0', { nonNullable: true }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(300)] }),
    includeSubWhse: new FormControl('N', { nonNullable: true }),
    includeField: new FormControl('Y', { nonNullable: true }),
    includeVendor: new FormControl('N', { nonNullable: true }),
    includeClientPo: new FormControl('N', { nonNullable: true }),
    excelFriendly: new FormControl('N', { nonNullable: true }),
    activeInd: new FormControl('Y', { nonNullable: true }),
  });

  readonly title = computed(() => (this.mode === 'create' ? 'Add Client Inventory Report' : `${this.mode === 'edit' ? 'Edit' : 'View'} Client Inventory Report`));
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly clientOptions = computed<Option[]>(() => this.clients().map((c) => ({ value: String(c.clientId), label: `${c.clientId} - ${c.clientName}` })));
  readonly frequencyOptions = computed<Option[]>(() => this.frequencies().map((f) => ({ value: f.value, label: f.label })));
  readonly formatOptions = computed<Option[]>(() => this.formats().map((f) => ({ value: f.value, label: f.label })));
  readonly reportTypeOptions = computed<Option[]>(() => this.reportTypes().map((t) => ({ value: String(t.value), label: t.label })));
  readonly shortageOptions = computed<Option[]>(() => this.shortageTypes().map((t) => ({ value: String(t.value), label: t.label })));
  /** Contract codes saved on the row that the picker no longer lists (expired); kept until unticked. */
  readonly otherContracts = computed(() => this.pickedContracts().filter((code) => !this.contracts().some((c) => c.contractCd === code)));

  readonly contractError = computed(() => {
    if (!this.submitted()) return null;
    const count = this.pickedContracts().length;
    if (!this.allowMultipleContracts() && count === 0) return 'Contract Cd is required.';
    if (!this.allowMultipleContracts() && count > 1) return 'Select only one contract.';
    return null;
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<ClientInventoryReportDto | null> = this.data.recordId !== undefined && this.mode !== 'create' ? this.api.get(this.data.recordId) : of(null);
    forkJoin({
      options: this.api.options(),
      clients: this.api.clients(),
      attributes: this.api.serialAttributes(),
      reportTypes: this.api.reportTypes(),
      shortageTypes: this.api.shortageTypes(),
      frequencies: this.api.frequencies(),
      formats: this.api.formats(),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.allowMultipleContracts.set(result.options.allowMultipleContracts);
          this.clients.set(result.clients);
          this.attributes.set(result.attributes);
          this.reportTypes.set(result.reportTypes);
          this.shortageTypes.set(result.shortageTypes);
          this.frequencies.set(result.frequencies);
          this.formats.set(result.formats);
          this.initialize(result.record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This report no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The report could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: ClientInventoryReportDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record) {
      this.form.patchValue(
        {
          clientId: String(record.clientId),
          toEmail: record.toEmail ?? '',
          bccEmail: record.bccEmail ?? '',
          rptFreq: record.rptFreq?.trim() ?? '',
          rptFormat: record.rptFormat?.trim() ?? '',
          reportType: String(record.reportType ?? 0),
          onlyShortages: String(record.onlyShortages ?? 0),
          comments: record.comments ?? '',
          includeSubWhse: toFlag(record.includeSubWhse),
          includeField: toFlag(record.includeField),
          includeVendor: toFlag(record.includeVendor),
          includeClientPo: toFlag(record.includeClientPo),
          excelFriendly: toFlag(record.excelFriendly),
          activeInd: record.activeInd,
        },
        { emitEvent: false },
      );
      this.pickedContracts.set(splitList(record.contractCd));
      this.pickedAttributes.set(splitList(record.appAttributes));
      this.loadContracts(record.clientId);
    }
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
  }

  private loadContracts(clientId: number): void {
    this.contracts.set([]);
    this.api
      .contracts(clientId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (list) => this.contracts.set(list), error: () => undefined });
  }

  /** Legacy CellValueChanged: a new client clears the contract. */
  setClient(value: string): void {
    const control = this.form.controls.clientId;
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    this.pickedContracts.set([]);
    if (value) this.loadContracts(Number(value));
  }

  setSelect(name: 'rptFreq' | 'rptFormat' | 'reportType' | 'onlyShortages', value: string): void {
    const control = this.form.controls[name];
    control.setValue(value);
    control.markAsDirty();
  }

  /** One contract without the AllowMultipleContracts permission (the legacy picker's MaxItems = 1). */
  toggleContract(code: string, checked: boolean): void {
    this.form.markAsDirty();
    this.pickedContracts.set(this.allowMultipleContracts() ? toggleItem(this.pickedContracts(), code, checked) : checked ? [code] : this.pickedContracts().filter((c) => c !== code));
  }

  toggleAttribute(id: string, checked: boolean): void {
    this.form.markAsDirty();
    this.pickedAttributes.set(toggleItem(this.pickedAttributes(), id, checked, MAX_SERIAL_ATTRIBUTES));
  }

  attributeDisabled(id: string): boolean {
    return this.readOnly || (!this.pickedAttributes().includes(id) && this.pickedAttributes().length >= MAX_SERIAL_ATTRIBUTES);
  }

  errorOf(name: TextControl, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty || this.submitted())) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['email']) return `Invalid Email Address: ${errors['email'] as string}`;
    return null;
  }

  requestClose(): void {
    if (this.readOnly || !this.form.dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: 'You have unsaved changes. Discard them?', confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  save(): void {
    if (this.saving() || this.readOnly || this.loading()) return;
    this.submitted.set(true);
    this.form.markAllAsTouched();
    if (this.form.invalid || this.contractError()) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    const payload = this.buildPayload();
    const record = this.record();
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<ClientInventoryReportDto> =
      this.mode === 'create' || !record ? this.api.create(payload) : this.api.update(record.recordId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(SAVED_MESSAGE);
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  buildPayload(): ClientInventoryReportRequest {
    const v = this.form.getRawValue();
    const text = (value: string): string | null => (value.trim() ? value.trim() : null);
    return {
      clientId: Number(v.clientId),
      contractCd: joinList(this.pickedContracts()),
      toEmail: v.toEmail.trim(),
      bccEmail: text(v.bccEmail),
      rptFreq: v.rptFreq,
      rptFormat: v.rptFormat,
      includeSubWhse: toBit(v.includeSubWhse),
      reportType: Number(v.reportType || 0),
      includeField: toBit(v.includeField),
      includeVendor: toBit(v.includeVendor),
      includeClientPo: toBit(v.includeClientPo),
      onlyShortages: Number(v.onlyShortages || 0),
      appAttributes: joinList(this.pickedAttributes()),
      excelFriendly: toBit(v.excelFriendly),
      comments: text(v.comments),
      activeInd: (v.activeInd === 'N' ? 'N' : 'Y') as Flag,
    };
  }

  private handleSaveError(error: unknown): void {
    const problem = toApiProblem(error);
    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(this.form, problem);
      this.formError.set(unmatched.length ? unmatched.join(' ') : 'Check the highlighted fields.');
      return;
    }
    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(true);
      return;
    }
    if (problem.status === 404) {
      this.toasts.warning('This report no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    this.formError.set(problemMessage(problem, 'The report could not be saved. Try again.'));
  }
}
