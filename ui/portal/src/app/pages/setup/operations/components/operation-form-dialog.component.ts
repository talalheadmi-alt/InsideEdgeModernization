import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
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
import { SelectFieldComponent, SelectFieldOption } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatDateTime } from '../../../../shared/utils/format';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { OperationsApiService } from '../services/operations-api.service';
import { Flag, OPERATION_NAME_MAX, OperationCreateRequest, OperationDto, OperationMenuOption } from '../models/operations.models';

export type OperationDialogMode = 'create' | 'edit' | 'view';

export interface OperationFormDialogData {
  mode: OperationDialogMode;
  operId?: number;
}

export type OperationFormDialogResult = { kind: 'saved'; record: OperationDto } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
export const OPERATION_CONFLICT_MESSAGE = 'The data has been updated by other user. Please reload the data.';
export const MENU_OPERATION_NOTE = "This is the menu's own permission. Rename, move or delete it in Menu Master; here only Active can change.";

type ControlName = 'menuId' | 'operName';

/** Legacy message 10002 ({0} = Operation). */
export const SAVE_OPERATION_MESSAGE = 'Do you want to save the operation?';

/** Add or edit one operation (read-only without Update). Fields and rules of legacy Security\OperationMaster.cs. */
@Component({
  selector: 'app-operation-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './operation-form-dialog.component.html',
})
export class OperationFormDialogComponent implements OnInit {
  private readonly api = inject(OperationsApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<OperationFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<OperationFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = OPERATION_CONFLICT_MESSAGE;
  readonly menuOperationNote = MENU_OPERATION_NOTE;
  readonly nameMax = OPERATION_NAME_MAX;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<OperationDto | null>(null);
  readonly menus = signal<OperationMenuOption[]>([]);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  readonly form = new FormGroup({
    operId: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    menuId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    operName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(OPERATION_NAME_MAX)] }),
    // Legacy Add clears the Active check box.
    activeInd: new FormControl<string>('N', { nonNullable: true }),
  });

  readonly isMenuOperation = computed(() => this.record()?.isMenuOperation ?? false);
  readonly title = computed(() => {
    if (this.mode === 'create') return 'New Operation';
    const record = this.record();
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Operation${record ? ` ${record.operId} - ${record.operName}` : ''}`;
  });
  readonly menuOptions = computed<SelectFieldOption[]>(() => this.menus().map((m) => ({ value: String(m.menuId), label: m.menuName })));
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => {
    const value = this.record()?.lastUpdateDt;
    return value ? formatDateTime(value) : '';
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<OperationDto | null> = this.mode !== 'create' && this.data.operId !== undefined ? this.api.get(this.data.operId) : of(null);
    forkJoin({ menus: this.api.menus(), record: record$ })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ menus, record }) => {
          this.menus.set(menus);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This operation no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The operation could not be loaded. Try again.'));
          }
        },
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
    return null;
  }

  setMenu(value: string): void {
    const control = this.form.controls.menuId;
    control.setValue(value);
    control.markAsDirty();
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
    if (!this.form.controls.operName.value.trim()) this.form.controls.operName.setErrors({ required: true });
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    // Legacy OperationMaster asks message 10002 (SAVE_MESS) before saving; No leaves the form as it is.
    this.confirmations
      .confirm({ title: 'Save changes?', message: SAVE_OPERATION_MESSAGE, confirmLabel: 'Save' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.persist());
  }

  /** Sends the validated form to the API. */
  private persist(): void {
    this.conflict.set(false);
    const payload = this.buildPayload();
    const record = this.record();
    this.saving.set(true);
    const request: Observable<OperationDto> = record ? this.api.update(record.operId, { ...payload, rowVersion: record.rowVersion }) : this.api.create(payload);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(record ? 'Changes Saved.' : 'Operation Record Saved Successfully.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  buildPayload(): OperationCreateRequest {
    const v = this.form.getRawValue();
    return { menuId: Number(v.menuId), operName: v.operName.trim(), activeInd: (v.activeInd === 'Y' ? 'Y' : 'N') as Flag };
  }

  private initialize(record: OperationDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record) {
      this.form.patchValue({ operId: String(record.operId), menuId: String(record.menuId), operName: record.operName, activeInd: record.activeInd }, { emitEvent: false });
    }
    if (this.readOnly) {
      this.form.disable({ emitEvent: false });
    } else if (record?.isMenuOperation) {
      // The menu's own operation: Menu Master renames and moves it.
      this.form.controls.menuId.disable({ emitEvent: false });
      this.form.controls.operName.disable({ emitEvent: false });
    }
    this.form.markAsPristine();
    this.form.markAsUntouched();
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
      this.toasts.warning('This operation no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Record Not Saved. Try again.') + reference);
  }
}
