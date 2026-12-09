import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { ToastService } from '../../../../core/services/toast.service';
import { ClickOutsideDirective } from '../../../directive/click-outside.directive';
import { exportToExcel, exportToPdf } from './export-documents';
import { ExportColumn, ExportRow } from './export-file';

type ExportFormat = 'pdf' | 'excel';

/**
 * Export button with a PDF / Excel menu. Exports the rows it is given with the columns it is given, so the file
 * matches what the table shows. Files are built in the browser.
 */
@Component({
  selector: 'app-export-menu',
  imports: [ClickOutsideDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'relative inline-block', '(keydown.escape)': 'open.set(false)' },
  template: `
    <div clickOutside [clickOutsideActive]="open()" (clickOutside)="open.set(false)">
      <button
        type="button"
        class="group inline-flex h-9 items-center gap-2 rounded-lg border border-gray-200 bg-white ps-3 pe-2.5 text-sm font-medium text-gray-700 shadow-theme-xs transition hover:border-brand-300 hover:bg-brand-50 hover:text-brand-600 focus-visible:ring-3 focus-visible:ring-brand-500/20 focus-visible:outline-hidden disabled:cursor-not-allowed disabled:opacity-50 disabled:hover:border-gray-200 disabled:hover:bg-white disabled:hover:text-gray-700 dark:border-gray-800 dark:bg-gray-900 dark:text-gray-300 dark:hover:border-brand-500/40 dark:hover:bg-brand-500/10 dark:hover:text-brand-400 dark:disabled:hover:border-gray-800 dark:disabled:hover:bg-gray-900 dark:disabled:hover:text-gray-300"
        aria-haspopup="menu"
        [attr.aria-expanded]="open()"
        [disabled]="disabled() || busy() || !rows().length"
        (click)="open.set(!open())"
        data-testid="export-trigger"
      >
        @if (busy()) {
          <span class="size-4 animate-spin rounded-full border-2 border-brand-500 border-t-transparent" aria-hidden="true"></span>
        } @else {
          <svg class="size-4" viewBox="0 0 20 20" fill="none" aria-hidden="true">
            <path d="M10 3.5v8.75m0 0L6.75 9M10 12.25L13.25 9M4 13.5v1.25c0 .69.56 1.25 1.25 1.25h9.5c.69 0 1.25-.56 1.25-1.25V13.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
          </svg>
        }
        {{ busy() ? 'Preparing...' : 'Export' }}
        <svg class="size-4 text-gray-400 transition-transform group-aria-expanded:rotate-180" viewBox="0 0 20 20" fill="none" aria-hidden="true">
          <path d="M5 8l5 5 5-5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
        </svg>
      </button>

      @if (open()) {
        <div
          role="menu"
          aria-label="Export format"
          class="absolute end-0 top-full z-30 mt-2 w-64 origin-top-right rounded-2xl border border-gray-200 bg-white p-2 shadow-theme-lg dark:border-gray-800 dark:bg-gray-900"
          data-testid="export-menu"
        >
          <p class="px-3 pt-1.5 pb-2 text-theme-xs font-medium tracking-wide text-gray-400 uppercase dark:text-gray-500">Export {{ rows().length }} {{ rows().length === 1 ? 'record' : 'records' }}</p>
          <button type="button" role="menuitem" class="flex w-full items-center gap-3 rounded-xl p-2.5 text-start transition hover:bg-gray-50 focus-visible:bg-gray-50 focus-visible:outline-hidden dark:hover:bg-white/4 dark:focus-visible:bg-white/4" (click)="run('pdf')" data-testid="export-pdf">
            <span class="flex size-10 shrink-0 items-center justify-center rounded-xl bg-error-50 text-error-600 dark:bg-error-500/15 dark:text-error-500">
              <svg class="size-5" viewBox="0 0 20 20" fill="none" aria-hidden="true">
                <path d="M11.5 2.5H6A1.5 1.5 0 004.5 4v12A1.5 1.5 0 006 17.5h8a1.5 1.5 0 001.5-1.5V6.5l-4-4z" stroke="currentColor" stroke-width="1.5" stroke-linejoin="round" />
                <path d="M11.5 2.5v4h4M7.25 13.5h5.5M7.25 10.75h5.5" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round" />
              </svg>
            </span>
            <span class="min-w-0">
              <span class="block text-sm font-medium text-gray-800 dark:text-white/90">PDF document</span>
              <span class="block text-theme-xs text-gray-500 dark:text-gray-400">Formatted for print or sharing</span>
            </span>
          </button>
          <button type="button" role="menuitem" class="mt-1 flex w-full items-center gap-3 rounded-xl p-2.5 text-start transition hover:bg-gray-50 focus-visible:bg-gray-50 focus-visible:outline-hidden dark:hover:bg-white/4 dark:focus-visible:bg-white/4" (click)="run('excel')" data-testid="export-excel">
            <span class="flex size-10 shrink-0 items-center justify-center rounded-xl bg-success-50 text-success-600 dark:bg-success-500/15 dark:text-success-500">
              <svg class="size-5" viewBox="0 0 20 20" fill="none" aria-hidden="true">
                <rect x="3.5" y="3.5" width="13" height="13" rx="2" stroke="currentColor" stroke-width="1.5" />
                <path d="M3.5 8h13M3.5 12h13M8 3.5v13" stroke="currentColor" stroke-width="1.5" />
              </svg>
            </span>
            <span class="min-w-0">
              <span class="block text-sm font-medium text-gray-800 dark:text-white/90">Excel workbook</span>
              <span class="block text-theme-xs text-gray-500 dark:text-gray-400">Editable .xlsx spreadsheet</span>
            </span>
          </button>
        </div>
      }
    </div>
  `,
})
export class ExportMenuComponent {
  /** Document title and file name base, e.g. "Manufacturers". */
  readonly title = input.required<string>();
  readonly columns = input.required<readonly ExportColumn[]>();
  readonly rows = input.required<readonly ExportRow[]>();
  readonly disabled = input(false);

  private readonly toast = inject(ToastService);

  readonly open = signal(false);
  readonly busy = signal(false);

  async run(format: ExportFormat): Promise<void> {
    this.open.set(false);
    if (this.busy()) return;
    this.busy.set(true);
    try {
      if (format === 'pdf') await exportToPdf(this.title(), this.columns(), this.rows());
      else await exportToExcel(this.title(), this.columns(), this.rows());
      this.toast.success(`${format === 'pdf' ? 'PDF' : 'Excel'} file downloaded.`);
    } catch {
      this.toast.error('The file could not be created. Please try again.');
    } finally {
      this.busy.set(false);
    }
  }
}
