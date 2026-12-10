import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, finalize, switchMap } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatLegacyDate } from '../rules/truck-form.rules';
import {
  TruckMaintenanceRecordDialogComponent,
  TruckMaintenanceRecordDialogData,
  TruckMaintenanceRecordMode,
  TruckMaintenanceRecordResult,
} from './truck-maintenance-record-dialog.component';
import { TrucksApiService } from '../services/trucks-api.service';
import { SubFormPermission, TruckMaintenanceDto } from '../models/trucks.models';

export interface TruckMaintenanceDialogData {
  truckId: number;
  truckNumber: number | null;
  /** The legacy sub-form permission "TruckMaintain". */
  permission: SubFormPermission;
}

const currency = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

/** "$1,234.50" (the legacy currency cell). */
export function formatAmount(value: number | null | undefined): string {
  return currency.format(value ?? 0);
}

/**
 * Truck Maintenance popup (legacy Trucks\TruckMaintain.cs): the maintenance records of a truck, newest first. With the
 * Update level of the sub-form permission "TruckMaintain" the user adds, edits and deletes records (Delete asks
 * first); with View the records open read-only.
 */
@Component({
  selector: 'app-truck-maintenance-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './truck-maintenance-dialog.component.html',
})
export class TruckMaintenanceDialogComponent implements OnInit {
  private readonly api = inject(TrucksApiService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly dialogs = inject(DialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<TruckMaintenanceDialogData>(DIALOG_DATA);

  readonly title = this.data.truckNumber ? `Truck Maintenance of Truck ${this.data.truckNumber}` : 'Truck Maintenance';
  readonly canUpdate = this.data.permission === 'Update';
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly rows = signal<TruckMaintenanceDto[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .maintenance(this.data.truckId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The truck maintenance records could not be loaded.')),
      });
  }

  date(row: TruckMaintenanceDto): string {
    return formatLegacyDate(row.maintenanceDate);
  }

  amount(row: TruckMaintenanceDto): string {
    return formatAmount(row.maintenanceAmount);
  }

  add(): void {
    if (this.canUpdate) this.openRecord('create');
  }

  open(row: TruckMaintenanceDto): void {
    this.openRecord(this.canUpdate ? 'edit' : 'view', row);
  }

  remove(row: TruckMaintenanceDto): void {
    if (!this.canUpdate || this.busy()) return;
    this.confirmations
      .confirm({
        title: 'Delete maintenance record?',
        message: `Delete the maintenance record of ${this.date(row)}?`,
        confirmLabel: 'Delete',
        tone: 'danger',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          this.error.set(null);
          return this.api.deleteMaintenance(this.data.truckId, row.maintenanceDate, row.rowVersion).pipe(finalize(() => this.busy.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Truck Maintenance record deleted.');
          this.load();
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict || problem.status === 404) {
            this.load();
            this.error.set('The record was changed or deleted by another user. The list was reloaded.');
            return;
          }
          this.error.set(problemMessage(problem, 'The maintenance record could not be deleted.'));
        },
      });
  }

  private openRecord(mode: TruckMaintenanceRecordMode, record?: TruckMaintenanceDto): void {
    this.dialogs
      .open<TruckMaintenanceRecordResult, TruckMaintenanceRecordDialogData>(TruckMaintenanceRecordDialogComponent, {
        data: { truckId: this.data.truckId, mode, record },
        size: 'lg',
        ariaLabel: mode === 'create' ? 'New Maintenance Record' : 'Maintenance Record',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.load();
      });
  }
}
