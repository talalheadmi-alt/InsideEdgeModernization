import { ChangeDetectionStrategy, Component, EventEmitter, Input, Output } from '@angular/core';
import { ButtonComponent } from '../button/button.component';

export type PageItem = number | 'ellipsis-start' | 'ellipsis-end';

/** Page window with ellipses, like the TailAdmin table footer: 1 … 4 5 6 … 20. */
export function pageItems(currentPage: number, totalPages: number): PageItem[] {
  if (totalPages <= 7) return Array.from({ length: totalPages }, (_, i) => i + 1);
  if (currentPage <= 4) return [1, 2, 3, 4, 5, 'ellipsis-end', totalPages];
  if (currentPage >= totalPages - 3) {
    return [1, 'ellipsis-start', totalPages - 4, totalPages - 3, totalPages - 2, totalPages - 1, totalPages];
  }
  return [1, 'ellipsis-start', currentPage - 1, currentPage, currentPage + 1, 'ellipsis-end', totalPages];
}

/** Pager with "Showing x-y of n" and a page size picker. */
@Component({
  selector: 'app-pagination',
  imports: [ButtonComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block' },
  template: `
    <div class="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
      <div class="flex items-center gap-3 text-sm text-gray-500 dark:text-gray-400">
        <span data-testid="pagination-summary">
          @if (totalCount > 0) {
            Showing {{ firstItem }}-{{ lastItem }} of {{ totalCount }}
          } @else {
            No records
          }
        </span>
        <label class="flex items-center gap-2">
          <span class="sr-only sm:not-sr-only">Rows</span>
          <select
            class="h-9 rounded-lg border border-gray-300 bg-white px-2 text-sm text-gray-700 shadow-theme-xs focus:border-brand-300 focus:outline-hidden focus:ring-3 focus:ring-brand-500/20 dark:border-gray-700 dark:bg-gray-900 dark:text-gray-300"
            [value]="pageSize"
            (change)="changeSize($event)"
            aria-label="Rows per page"
          >
            @for (size of pageSizeOptions; track size) {
              <option [value]="size" [selected]="size === pageSize">{{ size }}</option>
            }
          </select>
        </label>
      </div>

      <nav class="flex items-center gap-1.5" aria-label="Pagination">
        <button
          app-button
          variant="unstyled"
          type="button"
          [disabled]="page <= 1"
          (click)="go(page - 1)"
          aria-label="Previous page"
          class="flex size-9 cursor-pointer items-center justify-center rounded-lg border border-gray-300 bg-white text-gray-700 shadow-theme-xs transition hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300 dark:hover:bg-white/5"
        >
          <svg class="size-4 rtl:rotate-180" viewBox="0 0 20 20" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
            <path d="M12.5 15L7.5 10L12.5 5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
          </svg>
        </button>

        <span class="px-2 text-sm font-medium text-gray-700 sm:hidden dark:text-gray-400">{{ page }}/{{ totalPages }}</span>

        @for (item of items; track $index) {
          @if (item === 'ellipsis-start' || item === 'ellipsis-end') {
            <span class="hidden size-9 items-center justify-center text-sm text-gray-500 sm:flex dark:text-gray-400">...</span>
          } @else {
            <button
              app-button
              variant="unstyled"
              type="button"
              (click)="go(item)"
              [attr.aria-current]="item === page ? 'page' : null"
              class="hidden size-9 cursor-pointer items-center justify-center rounded-lg border text-sm font-medium transition sm:flex"
              [className]="
                item === page
                  ? 'border-brand-500 bg-brand-500 text-white shadow-theme-xs dark:border-brand-500 dark:bg-brand-500'
                  : 'border-gray-300 bg-white text-gray-700 shadow-theme-xs hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300 dark:hover:bg-white/5'
              "
            >
              {{ item }}
            </button>
          }
        }

        <button
          app-button
          variant="unstyled"
          type="button"
          [disabled]="page >= totalPages"
          (click)="go(page + 1)"
          aria-label="Next page"
          class="flex size-9 cursor-pointer items-center justify-center rounded-lg border border-gray-300 bg-white text-gray-700 shadow-theme-xs transition hover:bg-gray-50 disabled:cursor-not-allowed disabled:opacity-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300 dark:hover:bg-white/5"
        >
          <svg class="size-4 rtl:rotate-180" viewBox="0 0 20 20" fill="none" xmlns="http://www.w3.org/2000/svg" aria-hidden="true">
            <path d="M7.5 15L12.5 10L7.5 5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
          </svg>
        </button>
      </nav>
    </div>
  `,
})
export class PaginationComponent {
  @Input() page = 1;
  @Input() pageSize = 25;
  @Input() totalCount = 0;
  @Input() pageSizeOptions: number[] = [10, 25, 50, 100];
  @Output() pageChange = new EventEmitter<number>();
  @Output() pageSizeChange = new EventEmitter<number>();

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / Math.max(1, this.pageSize)));
  }

  get firstItem(): number {
    return this.totalCount === 0 ? 0 : (this.page - 1) * this.pageSize + 1;
  }

  get lastItem(): number {
    return Math.min(this.totalCount, this.page * this.pageSize);
  }

  get items(): PageItem[] {
    return pageItems(this.page, this.totalPages);
  }

  go(page: number): void {
    if (page >= 1 && page <= this.totalPages && page !== this.page) {
      this.pageChange.emit(page);
    }
  }

  changeSize(event: Event): void {
    const size = Number((event.target as HTMLSelectElement).value);
    if (Number.isFinite(size) && size > 0 && size !== this.pageSize) {
      this.pageSizeChange.emit(size);
    }
  }
}
