import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent } from '../../../../shared/components/ui/data-table/data-table.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { TextareaDirective } from '../../../../shared/components/ui/textarea/textarea.directive';
import { utilityErrorText } from '../../utility-errors';
import { ALL, LABOR_COMMENTS_MENU, LaborCommentTicket, UtilityCodeOption } from '../models/labor-comments.models';
import { LaborCommentsApiService } from '../services/labor-comments-api.service';

/** Legacy message 111. */
export const enterValue = (caption: string): string => `Please Enter ${caption}.`;
/** Legacy message 3 with "selected filter.". */
export const NO_TICKETS_MESSAGE = 'No Records Found for selected filter.';
/** Legacy message 235 (Save with an empty grid). */
export const NO_DATA_MESSAGE = 'No data Found.';
/** Legacy message 1076 with "Comments". */
export const SAVED_MESSAGE = 'Comments Saved Successfully.';
/** Legacy btnSave_Click text when some tickets changed since Retrieve. */
export const CONCURRENCY_MESSAGE = 'Problem Comments Saved, Following ticket failed to update problem comments due to concurrency error:';
/** usp_UpdateOrderLaborComment @comment varchar(3000). */
export const COMMENT_MAX_LENGTH = 3000;

export const TICKET_COLUMNS: DataTableColumn[] = [
  { key: 'selected', label: ' ' },
  { key: 'siteName', label: 'Site Name' },
  { key: 'siteAddress', label: 'Site Add 1' },
  { key: 'siteCity', label: 'City' },
  { key: 'siteState', label: 'State' },
  { key: 'siteZip', label: 'Zip' },
  { key: 'ticketNumber', label: 'Labor Ticket #', kind: 'integer' },
  { key: 'orderNumber', label: 'Order#', kind: 'integer' },
  { key: 'serviceTypeDescription', label: 'Service Type' },
  { key: 'statusDescription', label: 'Status' },
  { key: 'clientId', label: 'Client ID', kind: 'integer' },
  { key: 'contractCode', label: 'Contract Cd' },
  { key: 'laborTypeCode', label: 'Labor Type' },
  { key: 'comments', label: 'Comment' },
];

/**
 * Utilities > Mass Update Labor Comments (legacy UpdateLaborComments, "Mass Update Labor Ticket"). Retrieve lists the
 * open labor tickets of a client contract with their Problem or Dispatch comment; Save replaces that comment on the
 * checked tickets. Changing a filter clears the grid, as in the legacy form. Saving needs the Update permission.
 */
@Component({
  selector: 'app-labor-comments',
  imports: [AlertComponent, ButtonComponent, DataTableCellDirective, DataTableComponent, InputDirective, PageBreadcrumbComponent, SelectFieldComponent, SpinnerComponent, TextareaDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './labor-comments.component.html',
})
export class LaborCommentsComponent {
  private readonly api = inject(LaborCommentsApiService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Mass Update Labor Ticket';
  readonly columns = TICKET_COLUMNS;
  readonly commentMaxLength = COMMENT_MAX_LENGTH;

  readonly clientIdText = signal('');
  readonly contractCode = signal('');
  readonly serviceTypeCode = signal(ALL);
  readonly statusCode = signal(ALL);
  readonly commentTypeCode = signal('LAB-PROB');
  readonly serviceTypes = signal<UtilityCodeOption[]>([]);
  readonly statuses = signal<UtilityCodeOption[]>([]);
  readonly commentTypes = signal<UtilityCodeOption[]>([]);

  readonly tickets = signal<LaborCommentTicket[]>([]);
  readonly selected = signal<ReadonlySet<number>>(new Set());
  /** The client and contract of the rows shown (the grid's Client ID and Contract Cd columns). */
  readonly retrievedFor = signal<{ clientId: number; contractCode: string } | null>(null);
  readonly comment = signal('');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly canUpdate = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('utilities/labor-comments'));
  readonly serviceTypeOptions = computed(() => [{ value: ALL, label: '---ALL---' }, ...this.serviceTypes().map((t) => ({ value: t.code, label: t.description }))]);
  readonly statusOptions = computed(() => [{ value: ALL, label: '---ALL---' }, ...this.statuses().map((s) => ({ value: s.code, label: s.description }))]);
  readonly commentTypeOptions = computed(() => this.commentTypes().map((t) => ({ value: t.code, label: t.description })));
  readonly rows = computed(() => {
    const scope = this.retrievedFor();
    return this.tickets().map((t) => ({ ...t, clientId: scope?.clientId, contractCode: scope?.contractCode })) as unknown as Record<string, unknown>[];
  });
  readonly allSelected = computed(() => this.tickets().length > 0 && this.selected().size === this.tickets().length);
  readonly statusText = computed(() => {
    const count = this.tickets().length;
    return count ? `${count} rows (${this.selected().size} selected)` : `${count} rows`;
  });
  readonly canSave = computed(() => this.canUpdate() && this.tickets().length > 0 && this.comment().trim().length > 0 && !this.saving());
  readonly rowKey = (row: Record<string, unknown>): string => String(row['ticketNumber']);

  constructor() {
    inject(MenuPermissionService)
      .levelOf(LABOR_COMMENTS_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api.statuses().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (s) => this.statuses.set(s), error: () => undefined });
    this.api.commentTypes().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (t) => this.commentTypes.set(t), error: () => undefined });
  }

  onClientIdInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 9);
    if (digits !== input.value) input.value = digits;
    this.clientIdText.set(digits);
    this.clearTickets();
  }

  onContractInput(event: Event): void {
    this.contractCode.set((event.target as HTMLInputElement).value);
    this.clearTickets();
  }

  /** Legacy txtContractCd_Leave: loads the labor service types of the client contract. */
  loadServiceTypes(): void {
    const clientId = Number(this.clientIdText());
    const contract = this.contractCode().trim();
    this.serviceTypeCode.set(ALL);
    if (!(clientId > 0) || !contract) {
      this.serviceTypes.set([]);
      return;
    }
    this.api
      .serviceTypes(clientId, contract)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (types) => this.serviceTypes.set(types), error: () => this.serviceTypes.set([]) });
  }

  setServiceType(code: string): void {
    this.serviceTypeCode.set(code);
    this.clearTickets();
  }

  setStatus(code: string): void {
    this.statusCode.set(code);
    this.clearTickets();
  }

  setCommentType(code: string): void {
    this.commentTypeCode.set(code);
    this.clearTickets();
  }

  /** Legacy Retrieve. */
  retrieve(): void {
    const clientId = Number(this.clientIdText());
    const contract = this.contractCode().trim();
    this.notice.set(null);
    if (!(clientId > 0)) {
      this.error.set(enterValue('Client Id'));
      return;
    }
    if (!contract) {
      this.error.set(enterValue('Contract Cd'));
      return;
    }
    this.error.set(null);
    this.loading.set(true);
    this.api
      .tickets({ clientId, contractCode: contract, serviceTypeCode: this.serviceTypeCode(), statusCode: this.statusCode(), commentTypeCode: this.commentTypeCode() })
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (tickets) => {
          this.tickets.set(tickets);
          this.selected.set(new Set());
          this.retrievedFor.set({ clientId, contractCode: contract });
          if (!tickets.length) this.error.set(NO_TICKETS_MESSAGE);
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The labor tickets could not be loaded.')),
      });
  }

  toggle(ticketNumber: number, event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    const next = new Set(this.selected());
    if (checked) next.add(ticketNumber);
    else next.delete(ticketNumber);
    this.selected.set(next);
  }

  toggleAll(event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    this.selected.set(checked ? new Set(this.tickets().map((t) => t.ticketNumber)) : new Set());
  }

  isSelected(ticketNumber: unknown): boolean {
    return this.selected().has(Number(ticketNumber));
  }

  onCommentInput(event: Event): void {
    this.comment.set((event.target as HTMLTextAreaElement).value);
  }

  /** Legacy Save: replaces the comment of the checked tickets, then retrieves again. */
  save(): void {
    if (!this.canUpdate()) return;
    if (!this.tickets().length) {
      this.error.set(NO_DATA_MESSAGE);
      return;
    }
    if (!this.comment().trim()) {
      this.error.set(enterValue('Problem Comments'));
      return;
    }
    const tickets = this.tickets()
      .filter((t) => this.selected().has(t.ticketNumber))
      .map((t) => ({ ticketNumber: t.ticketNumber, rowVersion: t.rowVersion }));
    if (!tickets.length) {
      this.error.set('Please Select Ticket(s) to Update Problem Comment.');
      return;
    }
    this.error.set(null);
    this.notice.set(null);
    this.saving.set(true);
    this.api
      .update({ commentTypeCode: this.commentTypeCode(), comment: this.comment(), tickets })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          if (result.failedTickets.length) {
            this.error.set(`${CONCURRENCY_MESSAGE} ${result.failedTickets.join(', ')}`);
            return;
          }
          // Legacy: message 1076, then Retrieve again.
          this.comment.set('');
          this.retrieve();
          this.notice.set(SAVED_MESSAGE);
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The comments could not be saved.')),
      });
  }

  /** Legacy Reset. */
  reset(): void {
    this.clientIdText.set('');
    this.contractCode.set('');
    this.serviceTypeCode.set(ALL);
    this.statusCode.set(ALL);
    this.serviceTypes.set([]);
    this.comment.set('');
    this.error.set(null);
    this.notice.set(null);
    this.clearTickets();
  }

  private clearTickets(): void {
    this.tickets.set([]);
    this.selected.set(new Set());
    this.retrievedFor.set(null);
  }
}
