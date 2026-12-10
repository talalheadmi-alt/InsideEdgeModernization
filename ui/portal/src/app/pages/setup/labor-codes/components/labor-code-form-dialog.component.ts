import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Observable, filter, finalize, forkJoin, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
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
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { LABOR_CODE_COMMENTS_MAX_LENGTH, LaborCodeCommentsDialogComponent, LaborCodeCommentsDialogData } from './labor-code-comments-dialog.component';
import { LaborCodesApiService } from '../services/labor-codes-api.service';
import { Flag, LABOR_CODE_NOTE, LaborCodeCreateRequest, LaborCodeDto, LaborCodeOption, LaborCodeUpdateRequest, LaborTaxCodeOption } from '../models/labor-codes.models';

export type LaborCodeDialogMode = 'create' | 'edit' | 'view';

export interface LaborCodeFormDialogData {
  mode: LaborCodeDialogMode;
  laborCd?: string;
}

export type LaborCodeFormDialogResult = { kind: 'saved'; record: LaborCodeDto } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
export const LABOR_CODE_CHARACTERS_MESSAGE = 'A labor code can contain only letters, digits, spaces, hyphens (-), periods (.) and underscores (_).';
export const ANGLE_BRACKETS_MESSAGE = 'A labor description cannot contain the characters < or >.';
const CONFLICT_MESSAGE = 'This labor code was changed by another user after you opened it. Reload it to see the changes, then save again.';

/** Legacy txtLaborCode.InvalidChars leave letters, digits, spaces and - . _ only. */
const LABOR_CODE_PATTERN = /^[A-Za-z0-9 ._-]*$/;

type ControlName = 'laborCd' | 'laborDesc' | 'listPrice' | 'laborTypeCd' | 'etc' | 'laborClassCd' | 'taxCdType' | 'numOfTrips' | 'comments';
type Option = { value: string; label: string };

/** "$1,250.50", "1250.5" or "" (legacy CurrencyTextBox / NumericTextBox text) without the currency sign and separators. */
function amountText(value: unknown): string {
  return String(value ?? '')
    .trim()
    .replace(/^\$/, '')
    .replace(/,/g, '')
    .trim();
}

/** Legacy ctxtListPrice / ctxtETC: blank (and ".") is 0; otherwise 0 or more with the whole digits and 2 decimals of the column. */
export function amountValidator(wholeDigits: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const text = amountText(control.value);
    if (!text || text === '.') return null;
    if (!/^\d*(\.\d*)?$/.test(text)) return { amount: true };
    const [whole, fraction = ''] = text.split('.');
    return whole.replace(/^0+/, '').length > wholeDigits || fraction.replace(/0+$/, '').length > 2 ? { amount: true } : null;
  };
}

/** Legacy ntxtNoofTrips: blank is 0; otherwise a whole number of at most two digits. */
export function tripsValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const text = String(control.value ?? '').trim();
    return !text || /^\d{1,2}$/.test(text) ? null : { trips: true };
  };
}

export function laborCodeCharactersValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => (LABOR_CODE_PATTERN.test(String(control.value ?? '')) ? null : { characters: true });
}

export function noAngleBracketsValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => (/[<>]/.test(String(control.value ?? '')) ? { angleBrackets: true } : null);
}

/** The amount the legacy SaveLabor sends: 0 for a blank text box. */
export function parseAmount(value: unknown): number {
  const text = amountText(value);
  const number = text && text !== '.' ? Number(text) : 0;
  return Number.isFinite(number) ? number : 0;
}

/** "150.00" for a stored decimal(9,2) or decimal(5,2) (legacy Get_String of the value); blank when null. */
export function formatAmount(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : Number(value).toFixed(2);
}

/** The update body: the create body without the code (the key cannot change) plus the row version that was read. */
export function toUpdateRequest(payload: LaborCodeCreateRequest, rowVersion: string): LaborCodeUpdateRequest {
  const { laborDesc, laborTypeCd, laborClassCd, taxCdType, listPrice, etc, numOfTrips, comments, commonInd, restrictedInd, activeInd } = payload;
  return { laborDesc, laborTypeCd, laborClassCd, taxCdType, listPrice, etc, numOfTrips, comments, commonInd, restrictedInd, activeInd, rowVersion };
}

/**
 * Add or edit one labor code (read-only without the Update permission). Fields, captions and rules of legacy
 * Labor\LaborCodesandRates.cs: Labor Code (new codes only), Labor Description, Labor Type Code, Labor Class Code and Tax
 * Code are required; text boxes are upper case; List Price, ETC and Number of Trips are 0 when blank; Active is checked
 * on a new code; comments are edited in the Comments popup.
 */
@Component({
  selector: 'app-labor-code-form-dialog',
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
  templateUrl: './labor-code-form-dialog.component.html',
})
export class LaborCodeFormDialogComponent implements OnInit {
  private readonly api = inject(LaborCodesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogs = inject(DialogService);
  private readonly dialogRef = inject<DialogRef<LaborCodeFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<LaborCodeFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly commentsMaxLength = LABOR_CODE_COMMENTS_MAX_LENGTH;
  /** Legacy information icon (Instructions.xml LABORCODE/NOTE). */
  readonly note = LABOR_CODE_NOTE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<LaborCodeDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly laborTypes = signal<LaborCodeOption[]>([]);
  readonly laborClasses = signal<LaborCodeOption[]>([]);
  readonly taxCodes = signal<LaborTaxCodeOption[]>([]);

  readonly form = new FormGroup({
    laborCd: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(24), laborCodeCharactersValidator()] }),
    laborDesc: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(80), noAngleBracketsValidator()] }),
    listPrice: new FormControl('', { nonNullable: true, validators: [amountValidator(7)] }),
    laborTypeCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    etc: new FormControl('', { nonNullable: true, validators: [amountValidator(3)] }),
    laborClassCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    commonInd: new FormControl<string>('N', { nonNullable: true }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
    taxCdType: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    restrictedInd: new FormControl<string>('N', { nonNullable: true }),
    numOfTrips: new FormControl('', { nonNullable: true, validators: [tripsValidator()] }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(LABOR_CODE_COMMENTS_MAX_LENGTH)] }),
  });

  readonly title = computed(() => {
    if (this.mode === 'create') return 'New Labor Code';
    const record = this.record();
    const name = record ? ` ${record.laborCd}` : this.data.laborCd ? ` ${this.data.laborCd}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Labor Code${name}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly typeOptions = computed<Option[]>(() =>
    this.withCurrent(
      this.laborTypes().map((o) => ({ value: o.code.trim(), label: `${o.code.trim()} - ${o.description}` })),
      this.record()?.laborTypeCd,
      this.record()?.laborTypeDesc,
    ),
  );
  readonly classOptions = computed<Option[]>(() =>
    this.withCurrent(
      this.laborClasses().map((o) => ({ value: o.code.trim(), label: `${o.code.trim()} - ${o.description}` })),
      this.record()?.laborClassCd,
      this.record()?.laborClassDesc,
    ),
  );
  /** Legacy mlbrTaxTypeCode columns: Tax Code (the saved tax code type), Accounting Code and Tax Code Desc. */
  readonly taxOptions = computed<Option[]>(() => {
    const seen = new Set<string>();
    const options: Option[] = [];
    for (const tax of this.taxCodes()) {
      const value = tax.taxCdType.trim();
      if (seen.has(value)) continue;
      seen.add(value);
      options.push({ value, label: `${value} (${tax.taxCd.trim()})${tax.taxCdTypeDesc ? ' - ' + tax.taxCdTypeDesc.trim() : ''}` });
    }
    return this.withCurrent(options, this.record()?.taxCdType, this.record()?.taxCdTypeDesc);
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<LaborCodeDto | null> = this.data.laborCd && this.mode !== 'create' ? this.api.get(this.data.laborCd) : of(null);
    forkJoin({
      types: this.api.laborTypes(),
      classes: this.api.laborClasses(),
      taxes: this.api.taxCodes(),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ types, classes, taxes, record }) => {
          this.laborTypes.set(types);
          this.laborClasses.set(classes);
          this.taxCodes.set(taxes);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This labor code no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The labor code could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: LaborCodeDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    // Legacy ControlVisible / btnAdd_Click: a new code starts with Active checked and the other boxes empty.
    this.form.patchValue(
      record
        ? {
            laborCd: record.laborCd,
            laborDesc: record.laborDesc ?? '',
            listPrice: formatAmount(record.listPrice),
            laborTypeCd: record.laborTypeCd?.trim() ?? '',
            etc: formatAmount(record.etc),
            laborClassCd: record.laborClassCd?.trim() ?? '',
            commonInd: record.commonInd?.trim() === 'Y' ? 'Y' : 'N',
            activeInd: record.activeInd?.trim() === 'N' ? 'N' : 'Y',
            taxCdType: record.taxCdType?.trim() ?? '',
            restrictedInd: record.restrictedInd?.trim() === 'Y' ? 'Y' : 'N',
            numOfTrips: record.numOfTrips === null || record.numOfTrips === undefined ? '' : String(record.numOfTrips),
            comments: record.comments ?? '',
          }
        : { activeInd: 'Y', commonInd: 'N', restrictedInd: 'N' },
      { emitEvent: false },
    );
    if (record) this.form.controls.laborCd.disable({ emitEvent: false });
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
    this.form.markAsUntouched();
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  errorOf(name: ControlName, label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['maxlength']) return `${label} can have at most ${(errors['maxlength'] as { requiredLength: number }).requiredLength} characters.`;
    if (errors['characters']) return LABOR_CODE_CHARACTERS_MESSAGE;
    if (errors['angleBrackets']) return ANGLE_BRACKETS_MESSAGE;
    if (errors['amount'] && name === 'listPrice') return 'Enter a valid List Price: 0 or more, with at most 7 digits before and 2 after the decimal point.';
    if (errors['amount']) return 'Enter a valid ETC: 0 or more, with at most 3 digits before and 2 after the decimal point.';
    if (errors['trips']) return 'Enter a valid Number of Trips: a whole number from 0 to 99.';
    return null;
  }

  /** The legacy text boxes are CharacterCasing.Upper. */
  toUpper(event: Event, name: 'laborCd' | 'laborDesc'): void {
    const input = event.target as HTMLInputElement | HTMLTextAreaElement;
    const start = input.selectionStart;
    const end = input.selectionEnd;
    const value = input.value.toUpperCase();
    if (value !== input.value) {
      input.value = value;
      input.setSelectionRange(start, end);
    }
    this.form.controls[name].setValue(value);
  }

  setSelect(name: 'laborTypeCd' | 'laborClassCd' | 'taxCdType', value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  /** Legacy btnComments_Click: the Comments popup in save mode with Update, in view mode otherwise. */
  openComments(): void {
    const control = this.form.controls.comments;
    this.dialogs
      .open<string, LaborCodeCommentsDialogData>(LaborCodeCommentsDialogComponent, {
        data: { comments: control.value, readOnly: this.readOnly },
        size: 'lg',
        ariaLabel: 'Labor Codes Comments',
      })
      .closed.pipe(
        filter((text): text is string => typeof text === 'string'),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((text) => {
        // Legacy UpdateComment_MainDt: a changed text enables Save.
        if (this.readOnly || text.trim() === control.value.trim()) return;
        control.setValue(text);
        control.markAsDirty();
      });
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
    const request: Observable<LaborCodeDto> =
      this.mode === 'create' || !record ? this.api.create(payload) : this.api.update(record.laborCd, toUpdateRequest(payload, record.rowVersion));
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success('Labor record saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  /** The request body: text trimmed and upper case, blank numbers as 0 and blank comments as null (legacy SaveLabor). */
  buildPayload(): LaborCodeCreateRequest {
    const v = this.form.getRawValue();
    const comments = v.comments.trim();
    return {
      laborCd: v.laborCd.trim().toUpperCase(),
      laborDesc: v.laborDesc.trim().toUpperCase(),
      laborTypeCd: v.laborTypeCd.trim(),
      laborClassCd: v.laborClassCd.trim(),
      taxCdType: v.taxCdType.trim(),
      listPrice: parseAmount(v.listPrice),
      etc: parseAmount(v.etc),
      numOfTrips: v.numOfTrips.trim() ? Number(v.numOfTrips.trim()) : 0,
      comments: comments ? v.comments : null,
      commonInd: (v.commonInd === 'Y' ? 'Y' : 'N') as Flag,
      restrictedInd: (v.restrictedInd === 'Y' ? 'Y' : 'N') as Flag,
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
    if (problem.code === ProblemCodes.duplicate) {
      this.formError.set('This labor code already exists.');
      return;
    }
    if (problem.status === 404) {
      this.toasts.warning('This labor code no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The labor code could not be saved. Try again.') + reference);
  }

  /** The active options plus the stored code when it is no longer active (the legacy dropdowns keep the stored text). */
  private withCurrent(options: Option[], code: string | null | undefined, description: string | null | undefined): Option[] {
    const current = (code ?? '').trim();
    if (current && !options.some((o) => o.value === current)) {
      return [...options, { value: current, label: `${current}${description?.trim() ? ' - ' + description.trim() : ''} (inactive)` }];
    }
    return options;
  }
}
