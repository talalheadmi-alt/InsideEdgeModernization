import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, ContentChild, ContentChildren, Directive, EventEmitter, Input, Output, QueryList, TemplateRef, inject } from '@angular/core';
import { ExportMenuComponent } from '../export-menu/export-menu.component';
import { SpinnerComponent } from '../spinner/spinner.component';
import { formatDate, formatDateTime, formatDecimal } from '../../../utils/format';

export type DataTableCellKind = 'text' | 'integer' | 'decimal' | 'flag' | 'boolean' | 'date' | 'dateTime';

export interface DataTableColumn {
  key: string;
  label: string;
  kind?: DataTableCellKind;
  sortable?: boolean;
  /** Decimal places for `decimal` cells. */
  scale?: number | null;
}

export interface DataTableSort {
  key: string;
  direction: 'asc' | 'desc';
}

export interface RowActionsContext<T> {
  $implicit: T;
}

type Row = Record<string, unknown>;

/** What a custom cell template gets: the cell value (`let-value`), the row (`let-row="row"`) and the column. */
export interface DataTableCellContext {
  $implicit: unknown;
  row: Row;
  column: DataTableColumn;
}

/**
 * Custom rendering for the cells of one column:
 * `<ng-template appDataTableCell="countryDesc" let-value let-row="row">...</ng-template>`.
 */
@Directive({ selector: 'ng-template[appDataTableCell]' })
export class DataTableCellDirective {
  /** Key of the column whose cells this template renders. */
  @Input({ alias: 'appDataTableCell', required: true }) column = '';
  readonly template = inject<TemplateRef<DataTableCellContext>>(TemplateRef);

  static ngTemplateContextGuard(_directive: DataTableCellDirective, context: unknown): context is DataTableCellContext {
    return true;
  }
}

/** Display text of a cell. Flags and booleans render as badges in the template. */
export function formatCell(value: unknown, column: DataTableColumn): string {
  if (value === null || value === undefined || value === '') return '';
  switch (column.kind) {
    case 'date':
      return formatDate(String(value));
    case 'dateTime':
      return formatDateTime(String(value));
    case 'decimal':
      return formatDecimal(value as number | string, column.scale);
    default:
      return String(value);
  }
}

/** True/false/null for flag ('Y'/'N') and boolean cells; null when the value is something else. */
export function truthOf(value: unknown): boolean | null {
  if (value === true || value === 'Y' || value === 'y') return true;
  if (value === false || value === 'N' || value === 'n') return false;
  return null;
}

/**
 * Server-driven data table (sorting and paging are done by the caller). Row actions come from an
 * `<ng-template #rowActions let-row>` placed inside the component; a column's cells can be replaced with an
 * `<ng-template appDataTableCell="key">` placed inside it or handed over with `cellTemplates`.
 */
@Component({
  selector: 'app-data-table',
  imports: [NgTemplateOutlet, ExportMenuComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'flex min-h-0 flex-col' },
  template: `
    @if (exportTitle) {
      <div class="mb-3 flex shrink-0 items-center justify-between gap-3" data-testid="table-toolbar">
        <p class="text-theme-sm text-gray-500 dark:text-gray-400">
          @if (loading && !rows.length) {
<span class="inline-flex items-center gap-2 text-brand-500"><app-spinner size="xs" /><span class="text-gray-500 dark:text-gray-400">Loading records</span></span>
          } @else {
            <span class="font-medium text-gray-800 dark:text-white/90">{{ rows.length }}</span> {{ rows.length === 1 ? 'record' : 'records' }} shown
          }
        </p>
        <app-export-menu [title]="exportTitle" [columns]="columns" [rows]="rows" [disabled]="loading && !rows.length" />
      </div>
    }
    <div class="relative flex min-h-0 flex-1 flex-col overflow-hidden rounded-xl border border-gray-200 bg-white dark:border-gray-800 dark:bg-gray-900">
      @if (loading && rows.length) {
        <div class="absolute inset-x-0 top-0 z-20 h-0.5 overflow-hidden bg-brand-500/10" data-testid="table-refreshing" aria-hidden="true">
          <div class="progress-indeterminate h-full w-full rounded-full bg-brand-500"></div>
        </div>
      }
      <div class="custom-scrollbar max-h-[70dvh] min-h-0 flex-1 overflow-auto xl:max-h-none">
        <table class="min-w-full" [attr.aria-busy]="loading">
          <thead class="sticky top-0 z-10 border-b border-gray-100 bg-white dark:border-gray-800 dark:bg-gray-900">
            <tr>
              @for (column of columns; track column.key) {
                <th
                  scope="col"
                  class="px-5 py-3 text-start text-xs font-medium whitespace-nowrap text-gray-500 sm:px-6 dark:text-gray-400"
                  [attr.aria-sort]="ariaSort(column)"
                >
                  @if (column.sortable) {
                    <button
                      type="button"
                      class="inline-flex items-center gap-1 hover:text-gray-700 dark:hover:text-gray-200"
                      (click)="toggleSort(column)"
                      [attr.data-sort]="column.key"
                    >
                      {{ column.label }}
                      <svg class="size-3.5" viewBox="0 0 20 20" fill="none" aria-hidden="true">
                        @if (sort?.key === column.key && sort.direction === 'desc') {
                          <path d="M5 8l5 5 5-5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
                        } @else if (sort?.key === column.key) {
                          <path d="M5 12l5-5 5 5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
                        } @else {
                          <path d="M6 8l4-4 4 4M6 12l4 4 4-4" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" class="opacity-40" />
                        }
                      </svg>
                    </button>
                  } @else {
                    {{ column.label }}
                  }
                </th>
              }
              @if (actionsTemplate) {
                <th scope="col" class="w-px py-3 ps-2 pe-3 text-end text-xs font-medium text-gray-500 sm:pe-4 dark:text-gray-400">
                  <span class="sr-only">Actions</span>
                </th>
              }
            </tr>
          </thead>
          <tbody class="divide-y divide-gray-100 dark:divide-white/5">
            @if (loading && !rows.length) {
              @for (placeholder of skeletonRows; track placeholder) {
                <tr data-testid="skeleton-row">
                  @for (column of columns; track column.key) {
                    <td class="px-5 py-4 sm:px-6"><div class="skeleton h-3.5" [class]="skeletonWidth(placeholder, $index)"></div></td>
                  }
                  @if (actionsTemplate) {
                    <td class="w-px py-4 ps-2 pe-3 sm:pe-4"><div class="skeleton ms-auto size-6 rounded-full"></div></td>
                  }
                </tr>
              }
            } @else if (!rows.length) {
              <tr>
                <td
                  [attr.colspan]="columns.length + (actionsTemplate ? 1 : 0)"
                  class="px-5 py-10 text-center text-sm text-gray-500 sm:px-6 dark:text-gray-400"
                  data-testid="empty-state"
                >
                  {{ emptyText }}
                </td>
              </tr>
            } @else {
              @for (row of rows; track rowKey(row)) {
                <tr class="transition hover:bg-gray-50/50 dark:hover:bg-white/2" [class.opacity-60]="loading" [class]="rowClass(row)">
                  @for (column of columns; track column.key) {
                    <td class="px-5 py-4 text-start text-sm whitespace-nowrap text-gray-700 sm:px-6 dark:text-gray-300">
                      @if (cellTemplate(column.key); as cell) {
                        <ng-container [ngTemplateOutlet]="cell" [ngTemplateOutletContext]="{ $implicit: row[column.key], row: row, column: column }" />
                      } @else {
                        @switch (column.kind) {
                          @case ('flag') {
                            <ng-container [ngTemplateOutlet]="truthBadge" [ngTemplateOutletContext]="{ $implicit: row[column.key] }" />
                          }
                          @case ('boolean') {
                            <ng-container [ngTemplateOutlet]="truthBadge" [ngTemplateOutletContext]="{ $implicit: row[column.key] }" />
                          }
                          @default {
                            {{ format(row[column.key], column) }}
                          }
                        }
                      }
                    </td>
                  }
                  @if (actionsTemplate) {
                    <td class="w-px py-2 ps-2 pe-3 text-end whitespace-nowrap sm:pe-4">
                      <ng-container [ngTemplateOutlet]="actionsTemplate" [ngTemplateOutletContext]="{ $implicit: row }" />
                    </td>
                  }
                </tr>
              }
            }
          </tbody>
        </table>
      </div>
    </div>

    <ng-template #truthBadge let-value>
      @switch (truth(value)) {
        @case (true) {
          <span class="inline-flex rounded-full bg-success-50 px-2 py-0.5 text-theme-xs font-medium text-success-700 dark:bg-success-500/15 dark:text-success-500">Yes</span>
        }
        @case (false) {
          <span class="inline-flex rounded-full bg-gray-100 px-2 py-0.5 text-theme-xs font-medium text-gray-600 dark:bg-white/5 dark:text-gray-400">No</span>
        }
        @default {
          {{ value ?? '' }}
        }
      }
    </ng-template>
  `,
})
export class DataTableComponent {
  @Input() columns: DataTableColumn[] = [];
  @Input() rows: Row[] = [];
  @Input() loading = false;
  @Input() sort: DataTableSort | null = null;
  @Input() emptyText = 'No records found.';
  /** When set, a toolbar with the PDF / Excel export menu shows above the table; the value names the export. */
  @Input() exportTitle: string | null = null;
  @Input() rowKey: (row: Row) => string = (row) => JSON.stringify(row);
  @Input() rowClass: (row: Row) => string = () => '';
  /** Cell templates handed over by a wrapper component (templates placed directly inside the table are found too). */
  @Input() cellTemplates: readonly DataTableCellDirective[] = [];
  @Output() sortChange = new EventEmitter<DataTableSort | null>();

  @ContentChild('rowActions', { read: TemplateRef }) actionsTemplate?: TemplateRef<RowActionsContext<Row>>;
  @ContentChildren(DataTableCellDirective) projectedCellTemplates?: QueryList<DataTableCellDirective>;

  readonly skeletonRows = [1, 2, 3, 4, 5, 6];

  private static readonly skeletonWidths = ['w-24', 'w-32', 'w-16', 'w-28', 'w-20', 'w-36'];

  /** Varied placeholder widths so skeleton rows read like real data. */
  skeletonWidth(row: number, column: number): string {
    const widths = DataTableComponent.skeletonWidths;
    return widths[(row * 3 + column * 5) % widths.length];
  }

  /** The custom template of a column, or null for the default rendering by kind. */
  cellTemplate(key: string): TemplateRef<DataTableCellContext> | null {
    const cell = this.cellTemplates.find((item) => item.column === key) ?? this.projectedCellTemplates?.find((item) => item.column === key);
    return cell?.template ?? null;
  }

  format(value: unknown, column: DataTableColumn): string {
    return formatCell(value, column);
  }

  truth(value: unknown): boolean | null {
    return truthOf(value);
  }

  ariaSort(column: DataTableColumn): string | null {
    if (!column.sortable) return null;
    if (this.sort?.key !== column.key) return 'none';
    return this.sort.direction === 'asc' ? 'ascending' : 'descending';
  }

  /** Ascending, then descending, then back to the default order. */
  toggleSort(column: DataTableColumn): void {
    if (this.sort?.key !== column.key) {
      this.sortChange.emit({ key: column.key, direction: 'asc' });
    } else if (this.sort.direction === 'asc') {
      this.sortChange.emit({ key: column.key, direction: 'desc' });
    } else {
      this.sortChange.emit(null);
    }
  }
}
