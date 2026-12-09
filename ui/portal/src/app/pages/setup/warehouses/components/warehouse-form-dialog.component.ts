import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, filter, finalize, forkJoin, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FlagSwitchComponent } from '../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import {
  ANGLE_BRACKETS_MESSAGE,
  NONE,
  countryOf,
  defaultCountry,
  employeeOptions,
  evaluateRules,
  formatLegacyDateTime,
  hasAngleBrackets,
  isTechnician,
  phoneMatchesMask,
  zipMatchesMask,
} from '../rules/warehouse-form.rules';
import { WarehousesApiService } from '../services/warehouses-api.service';
import { CountryLookup, EmployeeLookup, Flag, ParentWarehouseLookup, StateLookup, WarehouseCreateRequest, WarehouseDto } from '../models/warehouses.models';

export type WarehouseDialogMode = 'create' | 'edit' | 'view';

export interface WarehouseFormDialogData {
  mode: WarehouseDialogMode;
  /** Warehouse to edit or view. */
  whseId?: number;
}

export type WarehouseFormDialogResult = { kind: 'saved'; record: WarehouseDto } | { kind: 'missing' };

export const PARENT_WAREHOUSE_CONFIRMATION = 'This warehouse will be saved as a parent warehouse. Continue?';
export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
const CONFLICT_MESSAGE = 'This warehouse was changed by another user after you opened it. Reload it to see the changes, then save again.';
const DUPLICATE_MESSAGE = 'A warehouse with these values already exists.';

type ControlName =
  | 'whseId'
  | 'whseDesc'
  | 'whseLocation'
  | 'whseAddr1'
  | 'whseAddr2'
  | 'whseCountry'
  | 'whseState'
  | 'whseCity'
  | 'whseZip'
  | 'whsePhoneNum'
  | 'empId'
  | 'parentWhseId'
  | 'activeInd'
  | 'testroomInd'
  | 'depotInd'
  | 'comments';

type Option = { value: string; label: string };

function upper(value: string | null | undefined): string {
  return (value ?? '').toUpperCase();
}

function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}

/** Add or edit one warehouse (read-only without the Update permission). */
@Component({
  selector: 'app-warehouse-form-dialog',
  imports: [
    AlertComponent,
    ButtonComponent,
    DialogShellComponent,
    FlagSwitchComponent,
    FormFieldComponent,
    InputDirective,
    ReactiveFormsModule,
    SelectFieldComponent,
    SpinnerComponent,
    TextareaDirective,
  ],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './warehouse-form-dialog.component.html',
})
export class WarehouseFormDialogComponent implements OnInit {
  private readonly api = inject(WarehousesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<WarehouseFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject<WarehouseFormDialogData>(DIALOG_DATA);

  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly none = NONE;
  readonly conflictMessage = CONFLICT_MESSAGE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<WarehouseDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly parents = signal<ParentWarehouseLookup[]>([]);
  readonly employees = signal<EmployeeLookup[]>([]);
  readonly countries = signal<CountryLookup[]>([]);
  readonly states = signal<StateLookup[]>([]);
  private readonly country = signal<CountryLookup | undefined>(undefined);

  readonly form = new FormGroup({
    whseId: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    whseDesc: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(65), this.noAngleBrackets()] }),
    whseLocation: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(30), this.noAngleBrackets()] }),
    whseAddr1: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    whseAddr2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    whseCountry: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(3)] }),
    whseState: new FormControl(NONE, { nonNullable: true, validators: [this.stateRequired()] }),
    whseCity: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35)] }),
    whseZip: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(9), this.maskValidator('zip')] }),
    whsePhoneNum: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(20), this.maskValidator('phone')] }),
    empId: new FormControl(NONE, { nonNullable: true }),
    parentWhseId: new FormControl(NONE, { nonNullable: true }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
    testroomInd: new FormControl<string>('N', { nonNullable: true }),
    depotInd: new FormControl<string>('N', { nonNullable: true }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] }),
  });

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'Add Warehouse';
    const name = record ? ` ${record.whseId} - ${record.whseDesc}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Warehouse${name}`;
  });

  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));

  readonly zipMask = computed(() => this.country()?.zipMask?.trim() || '');
  readonly phoneMask = computed(() => this.country()?.phoneMask?.trim() || '');
  readonly stateRequiredNow = computed(() => this.country()?.stateReqInd === 'Y');

  readonly countryOptions = computed<Option[]>(() => this.countries().map((c) => ({ value: c.countryCode, label: `${c.countryCode} - ${c.countryName}` })));
  readonly stateOptions = computed<Option[]>(() => [
    { value: NONE, label: 'NONE' },
    ...this.states().map((s) => ({ value: s.stateCode, label: `${s.stateCode} - ${s.stateName}` })),
  ]);
  readonly parentOptions = computed<Option[]>(() => {
    const self = this.record()?.whseId;
    return [
      { value: NONE, label: 'NONE' },
      ...this.parents()
        .filter((p) => p.whseId !== self)
        .map((p) => ({ value: String(p.whseId), label: `${p.whseId} - ${p.whseDesc}` })),
    ];
  });
  private readonly depotChecked = signal(false);
  readonly employeeChoices = computed<Option[]>(() => [{ value: NONE, label: 'NONE' }, ...employeeOptions(this.employees(), this.depotChecked())]);

  ngOnInit(): void {
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.applyRules());
    this.load();
  }

  /** Loads the lookups and, when editing or viewing, the record (also used by "Reload" after a conflict). */
  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<WarehouseDto | null> = this.data.whseId !== undefined && this.mode !== 'create' ? this.api.get(this.data.whseId) : of(null);
    forkJoin({
      parents: this.api.parentWarehouses(),
      employees: this.api.employees(),
      countries: this.api.countries(),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ parents, employees, countries, record }) => {
          this.parents.set(parents);
          this.employees.set(employees);
          this.countries.set(countries);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This warehouse no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The warehouse could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: WarehouseDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record) {
      this.setCountry(record.whseCountry);
      this.form.patchValue(
        {
          whseId: String(record.whseId),
          whseDesc: record.whseDesc ?? '',
          whseLocation: record.whseLocation ?? '',
          whseAddr1: record.whseAddr1 ?? '',
          whseAddr2: record.whseAddr2 ?? '',
          whseCountry: record.whseCountry ?? '',
          whseState: record.whseState?.trim() ? record.whseState : NONE,
          whseCity: record.whseCity ?? '',
          whseZip: record.whseZip ?? '',
          whsePhoneNum: record.whsePhoneNum ?? '',
          empId: record.empId ? String(record.empId) : NONE,
          parentWhseId: record.parentWhseId ? String(record.parentWhseId) : NONE,
          activeInd: record.activeInd,
          testroomInd: record.testroomInd,
          depotInd: record.depotInd,
          comments: record.comments ?? '',
        },
        { emitEvent: false },
      );
      this.loadStates(record.whseCountry);
    } else {
      const code = defaultCountry(this.countries());
      this.setCountry(code);
      this.form.patchValue({ whseCountry: code, whseState: NONE, empId: NONE, parentWhseId: NONE, activeInd: 'Y', testroomInd: 'N', depotInd: 'N' }, { emitEvent: false });
      if (code) this.loadStates(code);
    }
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.applyRules();
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  private setCountry(code: string): void {
    this.country.set(countryOf(this.countries(), code));
  }

  private loadStates(code: string): void {
    this.states.set([]);
    if (!code) return;
    this.api
      .states(code)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (states) => {
          if (this.form.controls.whseCountry.value === code) this.states.set(states);
        },
        error: () => undefined,
      });
  }

  /** Keeps the Depot switch consistent with the employee and parent (legacy behaviour). */
  private applyRules(): void {
    const { depotInd } = this.form.getRawValue();
    this.depotChecked.set(depotInd === 'Y');
    if (this.readOnly) return;
    const allowed = this.depotAllowed();
    const depot = this.form.controls.depotInd;
    if (!allowed) {
      if (depot.value === 'Y') {
        depot.setValue('N', { emitEvent: false });
        this.depotChecked.set(false);
      }
      if (depot.enabled) depot.disable({ emitEvent: false });
    } else if (depot.disabled) {
      depot.enable({ emitEvent: false });
    }
  }

  /** Depot needs an employee of type TECH and no parent. */
  depotAllowed(): boolean {
    const { empId, parentWhseId } = this.form.getRawValue();
    return parentWhseId === NONE && empId !== NONE && isTechnician(this.employees(), Number(empId));
  }

  rules(): Record<string, string> {
    const raw = this.form.getRawValue();
    return evaluateRules({
      whseId: this.record()?.whseId ?? null,
      empId: raw.empId,
      parentWhseId: raw.parentWhseId,
      testroomInd: raw.testroomInd,
      depotInd: raw.depotInd,
      depotAllowed: this.depotAllowed(),
    });
  }

  /** Message shown under a field: the API's message, the field's own rules, then the cross-field rules. */
  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    const rule = this.rules()[name];
    if (rule) return rule;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['angle']) return ANGLE_BRACKETS_MESSAGE;
    if (errors['zipMask']) return `Zip must match ${this.zipMask()}.`;
    if (errors['phoneMask']) return `Phone number must match ${this.phoneMask()}.`;
    return null;
  }

  /** Uppercases what the user types, keeping the cursor where it was. */
  toUpper(event: Event, name: 'whseDesc' | 'whseLocation' | 'whseAddr1' | 'whseAddr2' | 'whseCity'): void {
    const input = event.target as HTMLInputElement;
    const start = input.selectionStart;
    const end = input.selectionEnd;
    const value = input.value.toUpperCase();
    if (value !== input.value) {
      input.value = value;
      input.setSelectionRange(start, end);
    }
    this.form.controls[name].setValue(value);
  }

  setSelect(name: 'whseState' | 'empId' | 'parentWhseId', value: string): void {
    const control = this.form.controls[name];
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  setCountryValue(code: string): void {
    const country = this.form.controls.whseCountry;
    if (country.value === code) return;
    country.setValue(code);
    country.markAsDirty();
    this.setCountry(code);
    this.form.controls.whseState.setValue(NONE);
    this.loadStates(code);
    this.form.controls.whseState.updateValueAndValidity();
    this.form.controls.whseZip.updateValueAndValidity();
    this.form.controls.whsePhoneNum.updateValueAndValidity();
  }

  requestClose(): void {
    if (this.readOnly || !this.form.dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  save(): void {
    if (this.saving() || this.readOnly || this.loading()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid || Object.keys(this.rules()).length) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    const payload = this.buildPayload();

    if (this.mode === 'create' && payload.parentWhseId === null && payload.empId === null) {
      this.confirmations
        .confirm({ title: 'Save warehouse?', message: PARENT_WAREHOUSE_CONFIRMATION, confirmLabel: 'Yes', cancelLabel: 'No' })
        .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
        .subscribe(() => this.send(payload));
      return;
    }
    this.send(payload);
  }

  private send(payload: WarehouseCreateRequest): void {
    const record = this.record();
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<WarehouseDto> =
      this.mode === 'create' || !record
        ? this.api.create(payload)
        : this.api.update(record.whseId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(this.mode === 'create' ? 'Record saved successfully.' : 'Record updated successfully.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: 0/"NONE" become null, text is trimmed and the legacy upper-case fields are upper-cased. */
  buildPayload(): WarehouseCreateRequest {
    const v = this.form.getRawValue();
    const flag = (value: string): Flag => (value === 'Y' ? 'Y' : 'N');
    return {
      whseLocation: upper(v.whseLocation).trim(),
      whseDesc: upper(v.whseDesc).trim(),
      whseAddr1: trimmedOrNull(upper(v.whseAddr1)),
      whseAddr2: trimmedOrNull(upper(v.whseAddr2)),
      whseCity: trimmedOrNull(upper(v.whseCity)),
      whseState: v.whseState === NONE ? null : trimmedOrNull(v.whseState),
      whseZip: v.whseZip.trim(),
      whsePhoneNum: v.whsePhoneNum.trim(),
      whseCountry: v.whseCountry,
      comments: trimmedOrNull(v.comments),
      parentWhseId: v.parentWhseId === NONE || !Number(v.parentWhseId) ? null : Number(v.parentWhseId),
      empId: v.empId === NONE || !Number(v.empId) ? null : Number(v.empId),
      activeInd: flag(v.activeInd),
      testroomInd: flag(v.testroomInd),
      depotInd: flag(v.depotInd),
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
    if (problem.code === ProblemCodes.duplicate) {
      this.formError.set(DUPLICATE_MESSAGE);
      return;
    }
    if (problem.status === 404) {
      this.toasts.warning('This warehouse no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The warehouse could not be saved. Try again.') + reference);
  }

  private noAngleBrackets(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => (hasAngleBrackets(control.value) ? { angle: true } : null);
  }

  private stateRequired(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null =>
      this.country()?.stateReqInd === 'Y' && (!control.value || control.value === NONE) ? { required: true } : null;
  }

  private maskValidator(kind: 'zip' | 'phone'): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const value = String(control.value ?? '');
      if (kind === 'zip') return zipMatchesMask(value, this.country()?.zipMask) ? null : { zipMask: true };
      return phoneMatchesMask(value, this.country()?.phoneMask) ? null : { phoneMask: true };
    };
  }
}
