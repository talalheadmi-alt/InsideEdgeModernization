import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, ChangeDetectorRef, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, finalize, map, merge } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { SetupApiService } from '../../../../core/setup/setup-api.service';
import { SetupRecord, SetupTableSchema } from '../../../../core/setup/setup.models';
import { DynamicFormComponent } from '../../../../shared/components/form/dynamic-form/dynamic-form.component';
import { DynamicFormGroup, FormFieldConfig, buildFormGroup } from '../../../../shared/components/form/dynamic-form/dynamic-form.models';
import { LookupOption } from '../../../../shared/components/form/lookup-select/lookup-select.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm } from '../../../../shared/utils/form-errors';
import { formatDateTime } from '../../../../shared/utils/format';
import { isInactive } from '../../adapters/setup-schema.adapter';
import { RecordDialogMode, buildPayload, defaultValues, keyValuesFromForm, toFormFields } from '../../adapters/setup-form.adapter';
import { CLOSED_CONFIRM_ROUTES, closeConfirmMessage, isClosed, periodDates } from '../../adapters/setup-legacy-rules';

export interface RecordDialogData {
  schema: SetupTableSchema;
  mode: RecordDialogMode;
  /** Key of the record to view or edit. */
  keyValues?: unknown[];
}

export type RecordDialogResult =
  | { kind: 'saved'; record: SetupRecord }
  | { kind: 'missing' }
  | { kind: 'open'; keyValues: unknown[] };

const DUPLICATE_MESSAGE = 'A record with this key already exists.';
export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
const CONFLICT_MESSAGE = 'This record was changed by another user after you opened it. Reload it to see the changes, then save again.';

/** View, create or edit one setup record. */
@Component({
  selector: 'app-setup-record-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, DynamicFormComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './setup-record-dialog.component.html',
})
export class SetupRecordDialogComponent implements OnInit {
  private readonly api = inject(SetupApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<RecordDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);
  readonly data = inject<RecordDialogData>(DIALOG_DATA);

  readonly conflictMessage = CONFLICT_MESSAGE;
  readonly schema = this.data.schema;
  readonly mode = this.data.mode;
  readonly fields: FormFieldConfig[] = toFormFields(this.schema, this.mode, (route, query) => this.lookups(route, query));

  readonly loading = signal(this.mode !== 'create');
  readonly saving = signal(false);
  readonly record = signal<SetupRecord | null>(null);
  readonly form = signal<DynamicFormGroup>(buildFormGroup([], {}));
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  /** Key of an inactive record that blocks the create (offer to open it). */
  readonly inactiveDuplicate = signal<unknown[] | null>(null);

  readonly title = computed(() => {
    const verb = this.mode === 'create' ? 'New' : this.mode === 'edit' ? 'Edit' : 'View';
    return `${verb} ${this.schema.title} record`;
  });

  readonly lastUpdated = computed(() => {
    const record = this.record();
    if (!record || this.mode === 'create') return null;
    const by = record['lastUpdateUserId'];
    const at = formatDateTime(record['lastUpdateDt'] as string | null);
    if (!by && !at) return null;
    return `Last updated${by ? ` by employee ${by}` : ''}${at ? ` on ${at}` : ''}`;
  });

  ngOnInit(): void {
    if (this.mode === 'create') {
      const values = defaultValues(this.schema);
      this.record.set(values);
      this.setForm(buildFormGroup(this.fields, values));
      return;
    }
    this.load();
  }

  load(): void {
    const keyValues = this.data.keyValues ?? [];
    this.loading.set(true);
    this.api
      .get(this.schema, keyValues, { handleErrors: true })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (record) => {
          this.record.set(record);
          this.setForm(buildFormGroup(this.fields, record));
          this.conflict.set(false);
          this.formError.set(null);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This record no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The record could not be loaded. Try again.'));
          }
        },
      });
  }

  /** Like the legacy Close (message 10001), unsaved changes are not dropped without asking. */
  close(): void {
    if (this.mode === 'view' || this.saving() || !this.form().dirty) {
      this.dialogRef.close();
      return;
    }
    this.confirmations
      .confirm({ title: 'Discard changes?', message: DISCARD_CHANGES_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.dialogRef.close());
  }

  openInactiveDuplicate(): void {
    const keyValues = this.inactiveDuplicate();
    if (keyValues) this.dialogRef.close({ kind: 'open', keyValues });
  }

  save(): void {
    const form = this.form();
    if (this.saving() || this.mode === 'view') return;
    if (form.invalid) {
      form.markAllAsTouched();
      this.formError.set('Check the highlighted fields.');
      return;
    }

    const formValue = form.getRawValue() as Record<string, unknown>;
    const record = this.record() ?? {};
    this.saving.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    this.inactiveDuplicate.set(null);

    const request: Observable<SetupRecord> =
      this.mode === 'create'
        ? this.api.create(this.schema, buildPayload(this.schema, 'create', formValue, record))
        : this.api.update(this.schema, this.data.keyValues ?? [], buildPayload(this.schema, 'edit', formValue, record));

    request
      .pipe(
        finalize(() => {
          this.saving.set(false);
          this.cdr.markForCheck();
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(this.mode === 'create' ? 'The record was created.' : 'Your changes were saved.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error, formValue),
      });
  }

  private handleSaveError(error: unknown, formValue: Record<string, unknown>): void {
    const problem = toApiProblem(error);
    const form = this.form();

    if (problem.code === ProblemCodes.validationFailed && problem.errors) {
      const unmatched = applyProblemToForm(form, problem);
      this.formError.set(unmatched.length ? unmatched.join(' ') : 'Check the highlighted fields.');
      return;
    }

    if (problem.code === ProblemCodes.duplicate) {
      for (const key of this.schema.keys) {
        const control = form.get(key);
        if (control) {
          control.setErrors({ server: DUPLICATE_MESSAGE });
          control.markAsTouched();
        }
      }
      this.formError.set(DUPLICATE_MESSAGE);
      this.checkInactiveDuplicate(formValue);
      return;
    }

    if (problem.code === ProblemCodes.concurrencyConflict) {
      this.conflict.set(true);
      return;
    }

    if (problem.status === 404) {
      this.toasts.warning('This record no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }

    if (problem.code === ProblemCodes.invalidReference) {
      this.formError.set(problem.detail || 'A value refers to a record that does not exist.');
      return;
    }

    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The record could not be saved. Try again.') + reference);
  }

  /** After a duplicate-key error, offer to open the existing record when it is inactive. */
  private checkInactiveDuplicate(formValue: Record<string, unknown>): void {
    const keyValues = keyValuesFromForm(this.schema, formValue);
    if (!keyValues || !this.schema.hasActiveFlag) return;
    this.api
      .get(this.schema, keyValues, { handleErrors: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (existing) => {
          if (isInactive(this.schema, existing)) this.inactiveDuplicate.set(keyValues);
        },
        error: () => undefined,
      });
  }

  private setForm(form: DynamicFormGroup): void {
    this.form.set(form);
    if (this.mode !== 'view') this.applyLegacyRules(form);
  }

  /** Screen rules of the legacy grid: period dates from year and month, and message 5014 when Closed is ticked. */
  private applyLegacyRules(form: DynamicFormGroup): void {
    const year = form.get('periodYr');
    const month = form.get('periodMo');
    if (this.schema.route === 'billing-periods' && year && month) {
      merge(year.valueChanges, month.valueChanges)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(() => {
          const dates = periodDates(year.value, month.value);
          if (dates) form.patchValue(dates);
        });
    }

    const closed = CLOSED_CONFIRM_ROUTES.has(this.schema.route) ? form.get('closedInd') : null;
    if (!closed) return;
    let previous: unknown = closed.value;
    closed.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((value) => {
      const was = previous;
      previous = value;
      if (!isClosed(value) || isClosed(was)) return;
      this.confirmations
        .confirm({ title: 'Close record?', message: closeConfirmMessage(this.schema.title), confirmLabel: 'Yes', cancelLabel: 'No' })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe((confirmed) => {
          if (confirmed) return;
          closed.setValue(was);
          this.cdr.markForCheck();
        });
    });
  }

  private lookups(route: string, query: { search?: string; value?: string | number }): Observable<LookupOption[]> {
    return this.api.lookups(route, { ...query, take: 20 }).pipe(map((items) => items.map((item) => ({ value: item.value, label: item.label }))));
  }
}
