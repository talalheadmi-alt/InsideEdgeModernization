import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Observable, filter, finalize, forkJoin, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { FormFieldComponent } from '../../../../shared/components/form/form-field/form-field.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { applyProblemToForm, serverError } from '../../../../shared/utils/form-errors';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { ClientShippingMarkupApiService } from '../services/client-shipping-markup-api.service';
import {
  ClientShippingMarkupDto,
  ClientShippingMarkupKey,
  ShipMarkupClientLookup,
  ShipMarkupContractLookup,
  ShipMarkupMethodLookup,
} from '../models/client-shipping-markup.models';

export type ClientShippingMarkupDialogMode = 'create' | 'edit' | 'view';

export interface ClientShippingMarkupFormDialogData {
  mode: ClientShippingMarkupDialogMode;
  key?: ClientShippingMarkupKey;
}

export type ClientShippingMarkupFormDialogResult = { kind: 'saved'; record: ClientShippingMarkupDto } | { kind: 'missing' };

/** Value of the "every contract" option. */
export const ALL_CONTRACTS = '';
/** Legacy DUPLICATE message of the generic form. */
export const DUPLICATE_MESSAGE = 'This client, contract and shipping code already have a markup.';
const CONFLICT_MESSAGE = 'This markup was changed by another user after you opened it. Reload it to see the changes, then save again.';

type Option = { value: string; label: string };

/** decimal(5,2): at most 3 digits before and 2 after the decimal point. */
export function markupValidator(control: AbstractControl): ValidationErrors | null {
  const text = String(control.value ?? '').trim();
  if (!text) return null;
  return /^-?\d{1,3}(\.\d{1,2})?$/.test(text) ? null : { markup: true };
}

/**
 * Add or edit one client shipping markup (legacy generic grid over cc_ship_method). Client, contract and shipping
 * code are chosen once; afterwards only the markup can change.
 */
@Component({
  selector: 'app-client-shipping-markup-form-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, FormFieldComponent, InputDirective, ReactiveFormsModule, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.Default,
  templateUrl: './client-shipping-markup-form-dialog.component.html',
})
export class ClientShippingMarkupFormDialogComponent implements OnInit {
  private readonly api = inject(ClientShippingMarkupApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogRef = inject<DialogRef<ClientShippingMarkupFormDialogResult>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly data = inject<ClientShippingMarkupFormDialogData>(DIALOG_DATA);
  readonly mode = this.data.mode;
  readonly readOnly = this.mode === 'view';
  readonly creating = this.mode === 'create';
  readonly conflictMessage = CONFLICT_MESSAGE;

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly record = signal<ClientShippingMarkupDto | null>(null);
  readonly formError = signal<string | null>(null);
  readonly conflict = signal(false);
  readonly clients = signal<ShipMarkupClientLookup[]>([]);
  readonly contracts = signal<ShipMarkupContractLookup[]>([]);
  readonly shipMethods = signal<ShipMarkupMethodLookup[]>([]);

  readonly form = new FormGroup({
    clientId: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    contractCd: new FormControl(ALL_CONTRACTS, { nonNullable: true }),
    shipCd: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    markupPct: new FormControl('', { nonNullable: true, validators: [Validators.required, markupValidator] }),
  });

  readonly title = computed(() => (this.creating ? 'Add Client Shipping Markup' : `${this.mode === 'edit' ? 'Edit' : 'View'} Client Shipping Markup`));
  readonly lastUpdatedBy = computed(() => this.record()?.lastUpdateUserName ?? '');
  readonly lastUpdated = computed(() => formatLegacyDateTime(this.record()?.lastUpdateDt));
  readonly clientOptions = computed<Option[]>(() => this.clients().map((c) => ({ value: String(c.clientId), label: `${c.clientId} - ${c.clientName}` })));
  readonly contractOptions = computed<Option[]>(() => [
    { value: ALL_CONTRACTS, label: '(every contract)' },
    ...this.contracts().map((c) => ({ value: c.contractCd, label: `${c.contractCd} - ${c.contractName ?? ''}` })),
  ]);
  readonly shipOptions = computed<Option[]>(() => this.shipMethods().map((m) => ({ value: m.shipCd, label: `${m.shipCd} - ${m.shipDesc}` })));
  readonly shipMethod = computed(() => this.shipMethods().find((m) => m.shipCd === this.selectedShipCd()));
  private readonly selectedShipCd = signal('');

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.formError.set(null);
    this.conflict.set(false);
    const record$: Observable<ClientShippingMarkupDto | null> = this.data.key && !this.creating ? this.api.get(this.data.key) : of(null);
    forkJoin({
      clients: this.creating ? this.api.clients() : of<ShipMarkupClientLookup[]>([]),
      shipMethods: this.api.shipMethods(),
      record: record$,
    })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ clients, shipMethods, record }) => {
          this.clients.set(clients);
          this.shipMethods.set(shipMethods);
          this.initialize(record);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.status === 404) {
            this.toasts.warning('This shipping markup no longer exists.');
            this.dialogRef.close({ kind: 'missing' });
          } else {
            this.formError.set(problemMessage(problem, 'The shipping markup could not be loaded. Try again.'));
          }
        },
      });
  }

  private initialize(record: ClientShippingMarkupDto | null): void {
    this.record.set(record);
    this.form.reset(undefined, { emitEvent: false });
    if (record) {
      this.form.patchValue(
        { clientId: String(record.clientId), contractCd: record.contractCd ?? ALL_CONTRACTS, shipCd: record.shipCd, markupPct: String(record.markupPct) },
        { emitEvent: false },
      );
      this.selectedShipCd.set(record.shipCd);
      // The key columns were read-only once saved (legacy isReadOnly on client, contract and shipping code).
      this.form.controls.clientId.disable({ emitEvent: false });
      this.form.controls.contractCd.disable({ emitEvent: false });
      this.form.controls.shipCd.disable({ emitEvent: false });
    }
    if (this.readOnly) this.form.disable({ emitEvent: false });
    this.form.markAsPristine();
  }

  setClient(value: string): void {
    const control = this.form.controls.clientId;
    if (control.value === value) return;
    control.setValue(value);
    control.markAsDirty();
    this.form.controls.contractCd.setValue(ALL_CONTRACTS);
    this.contracts.set([]);
    if (value) {
      this.api
        .contracts(Number(value))
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({ next: (list) => this.contracts.set(list), error: () => undefined });
    }
  }

  setContract(value: string): void {
    this.form.controls.contractCd.setValue(value);
    this.form.controls.contractCd.markAsDirty();
  }

  setShip(value: string): void {
    this.form.controls.shipCd.setValue(value);
    this.form.controls.shipCd.markAsDirty();
    this.selectedShipCd.set(value);
  }

  errorOf(name: 'clientId' | 'contractCd' | 'shipCd' | 'markupPct', label: string): string | null {
    const control = this.form.controls[name];
    const server = serverError(control);
    if (server) return server;
    if (!(control.touched || control.dirty)) return null;
    const errors = control.errors ?? {};
    if (errors['required']) return `${label} is required.`;
    if (errors['markup']) return `${label} allows at most 3 digits before and 2 after the decimal point.`;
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
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.formError.set('Check the highlighted fields.');
      return;
    }
    this.formError.set(null);
    const v = this.form.getRawValue();
    const markupPct = Number(v.markupPct);
    const record = this.record();
    this.saving.set(true);
    this.conflict.set(false);
    const request: Observable<ClientShippingMarkupDto> =
      this.creating || !record
        ? this.api.create({ clientId: Number(v.clientId), contractCd: v.contractCd || null, shipCd: v.shipCd, markupPct })
        : this.api.update({ clientId: record.clientId, contractCd: record.contractCd, shipCd: record.shipCd }, { markupPct, rowVersion: record.rowVersion });
    request
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          this.toasts.success(this.creating ? 'Record saved successfully.' : 'Record updated successfully.');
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
      this.toasts.warning('This shipping markup no longer exists.');
      this.dialogRef.close({ kind: 'missing' });
      return;
    }
    this.formError.set(problemMessage(problem, 'The shipping markup could not be saved. Try again.'));
  }
}
