import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { utilityErrorText } from '../../utility-errors';
import { EXPORT_INVOICES_MENU } from '../models/export-invoices.models';
import { ExportInvoicesApiService } from '../services/export-invoices-api.service';

/**
 * Utilities > Export Invoices (legacy UtilExportInvoices): the "Export All Invoices" check box and Go, which exports
 * the GL data and notifications and shows "Invoices Exported Successfully". Needs the Update permission.
 */
@Component({
  selector: 'app-export-invoices',
  imports: [AlertComponent, ButtonComponent, PageBreadcrumbComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './export-invoices.component.html',
})
export class ExportInvoicesComponent {
  private readonly api = inject(ExportInvoicesApiService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Export Invoices';
  readonly exportAll = signal(false);
  readonly running = signal(false);
  readonly notice = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('utilities/export-invoices'));

  constructor() {
    inject(MenuPermissionService)
      .levelOf(EXPORT_INVOICES_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
  }

  toggleExportAll(event: Event): void {
    this.exportAll.set((event.target as HTMLInputElement).checked);
  }

  /** Legacy Go. */
  go(): void {
    if (!this.canUpdate() || this.running()) return;
    this.notice.set(null);
    this.error.set(null);
    this.running.set(true);
    this.api
      .export({ exportAll: this.exportAll() })
      .pipe(
        finalize(() => this.running.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => this.notice.set(result.message),
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The invoices could not be exported.')),
      });
  }
}
