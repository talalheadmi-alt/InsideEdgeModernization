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
import { MenusApiService } from '../services/menus-api.service';
import { Flag, MENU_DESC_MAX, MENU_NAME_MAX, MenuCreateRequest, MenuMasterDto, MenuOption } from '../models/menus.models';

export type MenuDialogMode = 'create' | 'edit' | 'view';

export interface MenuFormDialogData {
  mode: MenuDialogMode;
  menuId?: number;
}

export type MenuFormDialogResult = { kind: 'saved'; record: MenuMasterDto } | { kind: 'missing' };

export const DISCARD_CHANGES_MESSAGE = 'You have unsaved changes. Discard them?';
/** Legacy message 20001. */
export const MENU_CONFLICT_MESSAGE = 'The data has been updated by other user. Please reload the data.';
/** The "no parent" choice (legacy "--"). */
export const NO_PARENT = '';

type ControlName = 'menuName' | 'displayMenuName' | 'menuDesc' | 'parentMenuId';

/** The menu and every menu under it, which cannot be its parent (the API rejects the loop too). */
export function menuAndDescendants(menus: MenuOption[], menuId: number): Set<number> {
  const result = new Set<number>([menuId]);
  let added = true;
  while (added) {
    added = false;
    for (const menu of menus) {
      if (menu.parentMenuId && result.has(menu.parentMenuId) && !result.has(menu.menuId)) {
        result.add(menu.menuId);
        added = true;
      }
    }
  }
  return result;
}

/** Legacy message 10002 ({0} = Menu). */
export const SAVE_MENU_MESSAGE = 'Do you want to save the menu?';

/** Add or edit one menu item (read-only without Update). Fields and rules of legacy Security\MenuMaster.cs. */
@Component({
  selector: 'app-menu-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FlagSwitchComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './menu-form-dialog.component.html',
})
export class MenuFormDialogComponent implements OnInit {
  private readonly api = inject(MenusApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<MenuFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<MenuFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly conflictMessage = MENU_CONFLICT_MESSAGE;
  readonly nameMax = MENU_NAME_MAX;
  readonly descMax = MENU_DESC_MAX;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<MenuMasterDto | null>(null);
  readonly parents = signal<MenuOption[]>([]);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);

  readonly form = new FormGroup({
    menuId: new FormControl({ value: '', disabled: true }, { nonNullable: true }),
    menuName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(MENU_NAME_MAX)] }),
    displayMenuName: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(MENU_NAME_MAX)] }),
    menuDesc: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(MENU_DESC_MAX)] }),
    parentMenuId: new FormControl(NO_PARENT, { nonNullable: true }),
    // Legacy Add clears both check boxes.
    activeInd: new FormControl<string>('N', { nonNullable: true }),
    displayInd: new FormControl<string>('N', { nonNullable: true }),
  });

  readonly title = computed(() => {
    if (this.mode === 'create') return 'New Menu';
    const record = this.record();
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Menu${record ? ` ${record.menuId} - ${record.menuName}` : ''}`;
  });
  readonly parentOptions = computed<SelectFieldOption[]>(() => {
    const record = this.record();
    const excluded = record ? menuAndDescendants(this.parents(), record.menuId) : new Set<number>();
    return [{ value: NO_PARENT, label: '--' }, ...this.parents().filter((m) => !excluded.has(m.menuId)).map((m) => ({ value: String(m.menuId), label: m.menuName }))];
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
    const record$: Observable<MenuMasterDto | null> = this.mode !== 'create' && this.data.menuId !== undefined ? this.api.get(this.data.menuId) : of(null);
    forkJoin({ parents: this.api.parents(), record: record$ })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ parents, record }) => {
          this.parents.set(parents);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This menu no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The menu could not be loaded. Try again.'));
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

  setParent(value: string): void {
    const control = this.form.controls.parentMenuId;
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
    for (const name of ['menuName', 'displayMenuName'] as const) {
      if (!this.form.controls[name].value.trim()) this.form.controls[name].setErrors({ required: true });
    }
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    // Legacy MenuMaster asks message 10002 (SAVE_MESS) before saving; No leaves the form as it is.
    this.confirmations
      .confirm({ title: 'Save changes?', message: SAVE_MENU_MESSAGE, confirmLabel: 'Save' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.persist());
  }

  /** Sends the validated form to the API. */
  private persist(): void {
    this.conflict.set(false);
    const payload = this.buildPayload();
    const record = this.record();
    this.saving.set(true);
    const request: Observable<MenuMasterDto> = record ? this.api.update(record.menuId, { ...payload, rowVersion: record.rowVersion }) : this.api.create(payload);
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(record ? 'Changes Saved.' : 'Record Saved Successfully.');
          this.dialogRef.close({ kind: 'saved', record: saved });
        },
        error: (error: unknown) => this.handleSaveError(error),
      });
  }

  buildPayload(): MenuCreateRequest {
    const v = this.form.getRawValue();
    const description = v.menuDesc.trim();
    return {
      menuName: v.menuName.trim(),
      displayMenuName: v.displayMenuName.trim(),
      menuDesc: description ? description : null,
      parentMenuId: v.parentMenuId === NO_PARENT ? null : Number(v.parentMenuId),
      activeInd: (v.activeInd === 'Y' ? 'Y' : 'N') as Flag,
      displayInd: (v.displayInd === 'Y' ? 'Y' : 'N') as Flag,
    };
  }

  private initialize(record: MenuMasterDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record) {
      this.form.patchValue(
        {
          menuId: String(record.menuId),
          menuName: record.menuName,
          displayMenuName: record.displayMenuName,
          menuDesc: record.menuDesc && record.menuDesc !== '--' ? record.menuDesc : '',
          parentMenuId: record.parentMenuId ? String(record.parentMenuId) : NO_PARENT,
          activeInd: record.activeInd,
          displayInd: record.displayInd,
        },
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
      this.toasts.warning('This menu no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'Record Not Saved. Try again.') + reference);
  }
}
