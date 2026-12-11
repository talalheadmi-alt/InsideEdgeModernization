import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable, filter, finalize, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FlagSwitchComponent } from '../../../../shared/components/form/flag-switch/flag-switch.component';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { formatDateTime } from '../../../../shared/utils/format';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { RolesApiService } from '../services/roles-api.service';
import { Flag, ROLE_COMMENTS_MAX, ROLE_DESC_MAX, ROLE_NAME_MAX, RoleCreateRequest, RoleDto } from '../models/roles.models';

export type RoleDialogMode = 'create' | 'edit' | 'view';

export interface RoleFormDialogData {
  mode: RoleDialogMode;
  roleId?: number;
}

export type RoleFormDialogResult = { kind: 'saved'; record: RoleDto } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
/** Legacy message 20001. */
export const ROLE_CONFLICT_MESSAGE = 'The data has been updated by other user. Please reload the data.';

type ControlName = 'roleName' | 'roleDesc' | 'comments';

function trimmedOrNull(value: string): string | null {
  const text = value.trim();
  return text ? text : null;
}

/** Legacy message 10002 ({0} = Role). */
export const SAVE_ROLE_MESSAGE = 'Do you want to save the role?';

/** Add or edit one role (read-only without Update). Fields and rules of legacy Security\RoleMaster.cs. */
@Component({
  selector: 'app-role-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SpinnerComponent, TextareaDirective],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './role-form-dialog.component.html',
})
export class RoleFormDialogComponent implements OnInit {
  private readonly api = inject(RolesApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<RoleFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<RoleFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = ROLE_CONFLICT_MESSAGE;
  readonly nameMax = ROLE_NAME_MAX;
  readonly descMax = ROLE_DESC_MAX;
  readonly commentsMax = ROLE_COMMENTS_MAX;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<RoleDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  readonly form = new FormGroup({
    roleId: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    roleName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(ROLE_NAME_MAX)] }),
    roleDesc: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(ROLE_DESC_MAX)] }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(ROLE_COMMENTS_MAX)] }),
    // Legacy Add clears the Active check box.
    activeInd: new FormControl<string>('N', { nonNullable: true }),
  });

  readonly title = computed(() => {
    if (this.mode === 'create') return 'New Role';
    const record = this.record();
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Role${record ? ` ${record.roleId} - ${record.roleName}` : ''}`;
  });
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
    const record$: Observable<RoleDto | null> = this.mode !== 'create' && this.data.roleId !== undefined ? this.api.get(this.data.roleId) : of(null);
    record$
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (record) => this.initialize(record),
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This role no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The role could not be loaded. Try again.'));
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
    if (this.form.invalid || !this.form.controls.roleName.value.trim()) {
      if (!this.form.controls.roleName.value.trim()) this.form.controls.roleName.setErrors({ required: true });
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    // Legacy RoleMaster asks message 10002 (SAVE_MESS) before saving; No leaves the form as it is.
    this.confirmations
      .confirm({ title: 'Save changes?', message: SAVE_ROLE_MESSAGE, confirmLabel: 'Save' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.persist());
  }

  /** Sends the validated form to the API. */
  private persist(): void {
    this.conflict.set(false);
    const payload = this.buildPayload();
    const record = this.record();
    this.saving.set(true);
    const request: Observable<RoleDto> = record ? this.api.update(record.roleId, { ...payload, rowVersion: record.rowVersion }) : this.api.create(payload);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          // Legacy messages 5004 (add) and 607 (change).
          this.toasts.success(record ? 'Changes Saved.' : 'Record Saved Successfully.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  buildPayload(): RoleCreateRequest {
    const v = this.form.getRawValue();
    return {
      roleName: v.roleName.trim(),
      roleDesc: trimmedOrNull(v.roleDesc),
      comments: trimmedOrNull(v.comments),
      activeInd: (v.activeInd === 'Y' ? 'Y' : 'N') as Flag,
    };
  }

  private initialize(record: RoleDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record) {
      this.form.patchValue(
        { roleId: String(record.roleId), roleName: record.roleName, roleDesc: record.roleDesc ?? '', comments: record.comments ?? '', activeInd: record.activeInd },
        { emitEvent: false },
      );
    }
    if (this.readOnly) this.form.disable({ emitEvent: false });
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
      this.toasts.warning('This role no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Record Not Saved. Try again.') + reference);
  }
}
