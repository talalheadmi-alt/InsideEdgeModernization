import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { WarehousesApiService } from '../services/warehouses-api.service';
import { SubWarehouseDto } from '../models/warehouses.models';

export interface SubWarehousesDialogData {
  whseId: number;
  whseDesc: string;
}

/** Read-only list of the warehouses that have this warehouse as their parent. */
@Component({
  selector: 'app-sub-warehouses-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sub-warehouses-dialog.component.html',
})
export class SubWarehousesDialogComponent implements OnInit {
  private readonly api = inject(WarehousesApiService);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  private readonly destroyRef = inject(DestroyRef);
  readonly data = inject<SubWarehousesDialogData>(DIALOG_DATA);

  readonly title = `Sub Warehouses of ${this.data.whseId} - ${this.data.whseDesc}`;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rows = signal<SubWarehouseDto[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .subWarehouses(this.data.whseId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The sub warehouses could not be loaded.')),
      });
  }

  isTestroom(row: SubWarehouseDto): boolean {
    return (row.testroomInd ?? '').toUpperCase() === 'Y';
  }
}
