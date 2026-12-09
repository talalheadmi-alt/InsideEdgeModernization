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
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { WarehouseBinsApiService } from '../services/warehouse-bins-api.service';
import { BinLocationLookup, Flag, WarehouseLookup, WhseBinDto, WhseBinKey } from '../models/warehouse-bins.models';

export type WarehouseBinDialogMode = 'create' | 'edit' | 'view';

export interface WarehouseBinFormDialogData {
  mode: WarehouseBinDialogMode;
  /** Bin to edit or view. */
  key?: WhseBinKey;
}

export type WarehouseBinFormDialogResult = { kind: 'saved'; record: WhseBinDto } | { kind: 'missing' };

export const BIN_DISCARD_MESSAGE = 'You have unsaved changes. Discard them?';
const CONFLICT_MESSAGE = 'This bin was changed by another user after you opened it. Reload it to see the changes, then save again.';
const DUPLICATE_MESSAGE = 'This bin location already exists.';

type ControlName = 'whseId' | 'rack' | 'upright' | 'shelf' | 'comments' | 'activeInd';
type Option = { value: string; label: string };

/** Add or edit one warehouse bin (read-only without the Update permission). The key cannot change on edit. */
@Component({
  selector: 'app-warehouse-bin-form-dialog',
  imports: [
    AlertComponent,
    ButtonComponent,
    DialogShellComponent,
    FlagSwitchComponent,
    FormFieldComponent,
    ReactiveFormsModule,
    SelectFieldComponent,
    SpinnerComponent,
    TextareaDirective,
  ],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './warehouse-bin-form-dialog.component.html',
})
export class WarehouseBinFormDialogComponent implements OnInit {
  private readonly api = inject(WarehouseBinsApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<WarehouseBinFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject<WarehouseBinFormDialogData>(DIALOG_DATA);

  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  /** Key fields are fixed once the bin exists. */
  readonly keyLocked = this.mode !== 'create';
  readonly conflictMessage = CONFLICT_MESSAGE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<WhseBinDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly warehouses = signal<WarehouseLookup[]>([]);
  readonly racks = signal<string[]>([]);
  readonly uprights = signal<number[]>([]);
  readonly locations = signal<BinLocationLookup[]>([]);

  readonly form = new FormGroup({
    whseId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    rack: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(1)] }),
    upright: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    shelf: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(1)] }),
    comments: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(255)] }),
    activeInd: new FormControl<string>('Y', { nonNullable: true }),
  });

  readonly title = computed(() => {
    const record = this.record();
    if (this.mode === 'create') return 'Add Warehouse Bin Location';
    const name = record ? ` ${record.whseId} / ${record.rack} / ${record.upright} / ${record.shelf}` : '';
    return `${this.mode === 'edit' ? 'Edit' : 'View'} Warehouse Bin Location${name}`;
  });
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));

  readonly warehouseOptions = computed<Option[]>(() => this.warehouses().map((w) => ({ value: String(w.whseId), label: `${w.whseId} - ${w.whseDesc}` })));
  readonly rackOptions = computed<Option[]>(() => this.racks().map((rack) => ({ value: rack, label: rack })));
  readonly uprightOptions = computed<Option[]>(() => this.uprights().map((upright) => ({ value: String(upright), label: String(upright) })));
  readonly shelfOptions = computed<Option[]>(() => [...new Set(this.locations().map((location) => location.shelf))].map((shelf) => ({ value: shelf, label: shelf })));

  ngOnInit(): void {
    this.load();
  }

  /** Loads the lookups and, when editing or viewing, the bin (also used by "Reload" after a conflict). */
  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const key = this.data.key;
    const record$: Observable<WhseBinDto | null> = key && this.mode !== 'create' ? this.api.get(key) : of(null);
    forkJoin({
      warehouses: this.api.warehouses(),
      racks: this.api.racks(),
      uprights: this.api.uprights(),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ warehouses, racks, uprights, record }) => {
          this.warehouses.set(warehouses);
          this.racks.set(racks);
          this.uprights.set(uprights);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This bin no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The bin could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: WhseBinDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record) {
      this.form.patchValue(
        {
          whseId: String(record.whseId),
          rack: record.rack,
          upright: String(record.upright),
          shelf: record.shelf,
          comments: record.comments ?? '',
          activeInd: record.activeInd,
        },
        { emitEvent: false },
      );
      this.loadLocations();
    }
    if (this.readOnly) this.form.disable({ emitEvent: false });
    else if (this.keyLocked) {
      for (const name of ['whseId', 'rack', 'upright', 'shelf'] as const) this.form.controls[name].disable({ emitEvent: false });
    }
    this.form.markAsPristine();
    this.form.markAsUntouched();
  }

  /** The shelves of the chosen rack and upright (valid bin locations only). */
  private loadLocations(): void {
    const { rack, upright } = this.form.getRawValue();
    this.locations.set([]);
    if (!rack || upright === '') return;
    this.api
      .binLocations(rack, Number(upright))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (locations) => {
          const current = this.form.getRawValue();
          if (current.rack === rack && current.upright === upright) this.locations.set(locations);
        },
        error: () => undefined,
      });
  }

  setKey(name: 'whseId' | 'rack' | 'upright' | 'shelf', value: string): void {
    const control = this.form.controls[name];
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
    if (name === 'rack' || name === 'upright') {
      this.form.controls.shelf.setValue('');
      this.loadLocations();
    }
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
      .confirm({ title: 'Discard changes?', message: BIN_DISCARD_MESSAGE, confirmLabel: 'Discard', tone: 'danger' })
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
    this.conflict.set(false);

    const v = this.form.getRawValue();
    const comments = v.comments.trim() ? v.comments.trim() : null;
    const activeInd: Flag = v.activeInd === 'N' ? 'N' : 'Y';
    const record = this.record();
    const request: Observable<WhseBinDto> =
      this.mode === 'create' || !record
        ? this.api.create({ whseId: Number(v.whseId), rack: v.rack, upright: Number(v.upright), shelf: v.shelf, comments, activeInd })
        : this.api.update(record, { comments, activeInd, rowVersion: record.rowVersion });

    this.saving.set(true);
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
      this.toasts.warning('This bin no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    const reference = problem.traceId ? ` (Reference: ${problem.traceId})` : '';
    this.formError.set(problemMessage(problem, 'The bin could not be saved. Try again.') + reference);
  }
}
