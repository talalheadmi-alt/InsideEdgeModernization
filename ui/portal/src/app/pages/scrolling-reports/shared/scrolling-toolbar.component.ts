import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output } from '@angular/core';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { SelectFieldComponent, SelectFieldOption } from '../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../shared/components/ui/spinner/spinner.component';
import { ScrollingWarehouse } from './scrolling-report.models';

/**
 * The legacy Select Warehouse group of every scrolling report: the warehouse, Retrieve, the refresh countdown
 * ("Screen Will Refresh In m:ss Minutes" or "Automatic Refresh Stopped.") and Stop Automatic Refresh for the users
 * allowed to stop it. Screen buttons go in the projected content.
 */
@Component({
  selector: 'app-scrolling-toolbar',
  imports: [ButtonComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <form class="flex flex-wrap items-end gap-4" (submit)="$event.preventDefault(); retrieve.emit()">
      <div class="w-full sm:w-72">
        <span class="mb-1.5 block text-sm font-medium text-gray-700 dark:text-gray-400" id="scrolling-warehouse-label">
          Warehouse: <span class="text-error-500" aria-hidden="true">*</span>
        </span>
        <app-select-field
          [options]="options"
          [value]="warehouseId === null ? undefined : '' + warehouseId"
          ariaLabel="Warehouse"
          placeholder="Select Warehouse"
          (valueChange)="warehouseChange.emit(+$event)"
          data-testid="warehouse"
        />
      </div>
      <button app-button size="sm" type="submit" [disabled]="loading" data-testid="retrieve">
        @if (loading) {
          <app-spinner size="sm" label="Loading" />
        }
        Retrieve
      </button>
      <ng-content />
      <div class="ms-auto flex flex-wrap items-center gap-4 text-sm text-gray-600 dark:text-gray-400">
        @if (refreshSeconds > 0) {
          @if (running) {
            <span data-testid="refresh-countdown">Screen Will Refresh In {{ remainingText }} Minutes</span>
          } @else if (stopped) {
            <span data-testid="refresh-stopped">Automatic Refresh Stopped.</span>
          }
          @if (canStopRefresh) {
            <label class="flex items-center gap-2 text-gray-700 dark:text-gray-300">
              <input type="checkbox" class="size-4" [checked]="stopped" (change)="stoppedChange.emit($any($event.target).checked)" data-testid="stop-refresh" />
              Stop Automatic Refresh
            </label>
          }
        }
      </div>
    </form>
  `,
})
export class ScrollingToolbarComponent {
  @Input() set warehouses(value: ScrollingWarehouse[]) {
    this.options = value.map((w) => ({ value: String(w.whseId), label: w.whseDesc }));
  }
  @Input() warehouseId: number | null = null;
  @Input() loading = false;
  @Input() refreshSeconds = 0;
  @Input() canStopRefresh = false;
  @Input() running = false;
  @Input() stopped = false;
  @Input() remainingText = '';
  @Output() warehouseChange = new EventEmitter<number>();
  @Output() retrieve = new EventEmitter<void>();
  @Output() stoppedChange = new EventEmitter<boolean>();

  options: SelectFieldOption[] = [];
}
