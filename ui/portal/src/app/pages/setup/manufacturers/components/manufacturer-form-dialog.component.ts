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
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { NONE, countryOf, defaultCountry, formatLegacyDateTime, phoneMatchesMask, zipMatchesMask } from '../../warehouses/rules/warehouse-form.rules';
import { ManufacturersApiService } from '../services/manufacturers-api.service';
import { Flag, ManufacturerCountryLookup, ManufacturerCreateRequest, ManufacturerDto, ManufacturerStateLookup } from '../models/manufacturers.models';

export type ManufacturerDialogMode = 'create' | 'edit' | 'view';

export interface ManufacturerFormDialogData {
  mode: ManufacturerDialogMode;
  manufId?: number;
}

export type ManufacturerFormDialogResult = { kind: 'saved'; record: ManufacturerDto } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
/** Legacy message 5 with "Two Characters GL Manufacturer Code". */
export const GL_CODE_MESSAGE = 'Enter a two-digit GL manufacturer code.';
const CONFLICT_MESSAGE = 'This manufacturer was changed by another user after you opened it. Reload it to see the changes, then save again.';

type ControlName =
  | 'manufName'
  | 'manufShortName'
  | 'manufAddr1'
  | 'manufAddr2'
  | 'manufCountry'
  | 'manufState'
  | 'manufCity'
  | 'manufZip'
  | 'manufPhoneNum'
  | 'manufPhoneExt'
  | 'glManufCd';
type UpperControl = 'manufName' | 'manufShortName' | 'manufAddr1' | 'manufAddr2' | 'manufCity';
type Option = { value: string; label: string };

function trimmedOrNull(value: string | null | undefined): string | null {
  const text = (value ?? '').trim();
  return text ? text : null;
}

/** Add or edit one manufacturer (read-only without the Update permission). Fields and rules of legacy Manufacturers.cs. */
@Component({
  selector: 'app-manufacturer-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './manufacturer-form-dialog.component.html',
})
export class ManufacturerFormDialogComponent implements OnInit {
  private readonly api = inject(ManufacturersApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<ManufacturerFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ManufacturerFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<ManufacturerDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly countries = signal<ManufacturerCountryLookup[]>([]);
  readonly states = signal<ManufacturerStateLookup[]>([]);
  private readonly country = signal<ManufacturerCountryLookup | undefined>(undefined);

  readonly form = new FormGroup({
    manufId: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    manufName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(35)] }),
    manufShortName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(8)] }),
    manufAddr1: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    manufAddr2: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    manufCountry: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(3)] }),
    manufState: new FormControl(NONE, { nonNullable: true }),
    manufCity: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(35)] }),
    manufZip: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(9), this.maskValidator('zip')] }),
    manufPhoneNum: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(20), this.maskValidator('phone')] }),
    manufPhoneExt: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(10), Validators.pattern(/^\d*$/)] }),
    glManufCd: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.pattern(/^\d{2}$/)] }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
  });

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'New Manufacturer';
    const name = record ? ` ${record.manufId} - ${record.manufName}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Manufacturer${name}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly zipMask = computed(() => this.country()?.zipMask?.trim() || '');
  readonly phoneMask = computed(() => this.country()?.phoneMask?.trim() || '');
  readonly countryOptions = computed<Option[]>(() => this.countries().map((c) => ({ value: c.countryCode, label: `${c.countryCode} - ${c.countryName}` })));
  readonly stateOptions = computed<Option[]>(() => [
    { value: NONE, label: 'NONE' },
    ...this.states().map((s) => ({ value: s.stateCode, label: `${s.stateCode} - ${s.stateName}` })),
  ]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<ManufacturerDto | null> = this.data.manufId !== undefined && this.mode !== 'create' ? this.api.get(this.data.manufId) : of(null);
    forkJoin({ countries: this.api.countries(), record: record$ })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ countries, record }) => {
          this.countries.set(countries);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This manufacturer no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The manufacturer could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: ManufacturerDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    // Legacy ClearAddress: a new record starts with country US; Active is checked.
    const code = record ? record.manufCountry : defaultCountry(this.countries());
    this.country.set(countryOf(this.countries(), code));
    this.form.patchValue(
      record
        ? {
            manufId: String(record.manufId),
            manufName: record.manufName ?? '',
            manufShortName: record.manufShortName ?? '',
            manufAddr1: record.manufAddr1 ?? '',
            manufAddr2: record.manufAddr2 ?? '',
            manufCountry: record.manufCountry ?? '',
            manufState: record.manufState?.trim() ? record.manufState : NONE,
            manufCity: record.manufCity ?? '',
            manufZip: record.manufZip ?? '',
            manufPhoneNum: record.manufPhoneNum ?? '',
            manufPhoneExt: record.manufPhoneExt ?? '',
            glManufCd: record.glManufCd ?? '',
            activeInd: record.activeInd,
          }
        : { manufCountry: code, manufState: NONE, activeInd: 'Y' },
      { emitEvent: false },
    );
    if (code) this.loadStates(code);
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  private loadStates(code: string): void {
    this.states.set([]);
    this.api
      .states(code)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (states) => {
          if (this.form.controls.manufCountry.value === code) this.states.set(states);
        },
        error: () => undefined,
      });
  }

  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['pattern']) return name === 'glManufCd' ? GL_CODE_MESSAGE : 'Use digits only.';
    if (errors['zipMask']) return `Zip must match ${this.zipMask()}.`;
    if (errors['phoneMask']) return `Phone number must match ${this.phoneMask()}.`;
    return null;
  }

  /** The legacy text boxes are CharacterCasing.Upper. */
  toUpper(event: Event, name: UpperControl): void {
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

  /** Numeric text boxes (extension, GL code) drop anything but digits. */
  digitsOnly(event: Event, name: 'manufPhoneExt' | 'glManufCd'): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.replace(/\D/g, '');
    if (value !== input.value) input.value = value;
    this.form.controls[name].setValue(value);
  }

  setState(value: string): void {
    const control = this.form.controls.manufState;
    control.setValue(value);
    control.markAsDirty();
  }

  /** Changing the country changes the zip and phone masks and the state list (legacy address control). */
  setCountryValue(code: string): void {
    const country = this.form.controls.manufCountry;
    if (country.value === code) return;
    country.setValue(code);
    country.markAsDirty();
    this.country.set(countryOf(this.countries(), code));
    this.form.controls.manufState.setValue(NONE);
    this.loadStates(code);
    this.form.controls.manufZip.updateValueAndValidity();
    this.form.controls.manufPhoneNum.updateValueAndValidity();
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
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    const payload = this.buildPayload();
    const record = this.record();
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<ManufacturerDto> =
      this.mode === 'create' || !record ? this.api.create(payload) : this.api.update(record.manufId, { ...payload, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Manufacturer Record Saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed, the legacy upper-case fields upper-cased, "NONE" and blanks as null. */
  buildPayload(): ManufacturerCreateRequest {
    const v = this.form.getRawValue();
    const upper = (value: string): string => value.toUpperCase().trim();
    return {
      manufName: upper(v.manufName),
      manufShortName: upper(v.manufShortName),
      manufAddr1: trimmedOrNull(upper(v.manufAddr1)),
      manufAddr2: trimmedOrNull(upper(v.manufAddr2)),
      manufCity: trimmedOrNull(upper(v.manufCity)),
      manufState: v.manufState === NONE ? null : trimmedOrNull(v.manufState),
      manufZip: v.manufZip.trim(),
      manufPhoneNum: v.manufPhoneNum.trim(),
      manufPhoneExt: trimmedOrNull(v.manufPhoneExt),
      manufCountry: v.manufCountry,
      glManufCd: v.glManufCd.trim(),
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
      this.toasts.warning('This manufacturer no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Manufacturer save failed. Try again.') + reference);
  }

  private maskValidator(kind: 'zip' | 'phone'): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null => {
      const value = String(control.value ?? '');
      if (kind === 'zip') return zipMatchesMask(value, this.country()?.zipMask) ? null : { zipMask: true };
      return phoneMatchesMask(value, this.country()?.phoneMask) ? null : { phoneMask: true };
    };
  }
}
