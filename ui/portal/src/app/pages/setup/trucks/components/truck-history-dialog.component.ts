import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { TrucksApiService } from '../services/trucks-api.service';
import { TruckHistoryDto } from '../models/trucks.models';

export interface TruckHistoryDialogData {
  truckId: number;
  truckNumber: number | null;
}

/**
 * Truck History popup (legacy btnHistory_Click and TicketHistory "Truck History"): the assignment changes of a truck
 * that usp_Trucks_AssignedTo wrote to truck_chg. Read-only.
 */
@Component({
  selector: 'app-truck-history-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './truck-history-dialog.component.html',
})
export class TruckHistoryDialogComponent implements OnInit {
  private readonly api = inject(TrucksApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<TruckHistoryDialogData>(DIALOG_DATA);

  readonly title = this.data.truckNumber ? `Truck History of Truck ${this.data.truckNumber}` : 'Truck History';
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rows = signal<TruckHistoryDto[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .history(this.data.truckId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The truck history could not be loaded.')),
      });
  }

  dateTime(value: string | null | undefined): string {
    return formatLegacyDateTime(value);
  }
}
