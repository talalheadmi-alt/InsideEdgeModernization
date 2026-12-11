import { ChangeDetectionStrategy, Component, DestroyRef, Input, computed, contentChildren, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, combineLatest, debounceTime, distinctUntilChanged, map, of, startWith, switchMap, catchError, filter } from 'rxjs';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { keyValuesOf, recordKey } from '../../../core/setup/setup-keys';
import { SetupApiService } from '../../../core/setup/setup-api.service';
import { PagedResult, SetupRecord, SetupTableSchema } from '../../../core/setup/setup.models';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../shared/components/ui/button/button.component';
import { DataTableCellDirective, DataTableColumn, DataTableComponent, DataTableSort } from '../../../shared/components/ui/data-table/data-table.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { InputDirective } from '../../../shared/components/ui/input/input.directive';
import { PaginationComponent } from '../../../shared/components/ui/pagination/pagination.component';
import { SwitchComponent } from '../../../shared/components/ui/switch/switch.component';
import { RecordDialogData, RecordDialogResult, SetupRecordDialogComponent } from '../components/setup-record-dialog/setup-record-dialog.component';
import { RecordDialogMode } from '../adapters/setup-form.adapter';
import { PAGE_SIZE_OPTIONS, SetupListState, readListState, toApiQuery, toQueryParams } from '../state/setup-list-state';
import { deleteActionLabel, isInactive, toColumns } from '../adapters/setup-schema.adapter';

type ListResult = { ok: true; page: PagedResult<SetupRecord> } | { ok: false; message: string };

/** Changes the list columns of one table: gets the default columns (from the schema) and returns the ones to show. */
export type SetupColumnsFn = (defaults: DataTableColumn[], schema: SetupTableSchema) => DataTableColumn[];

/**
 * List page of a setup table: search, sort, paging, the record dialog and delete. Each table has its own screen
 * in ../tables/{name}/ that wraps this component; customize one table in its screen, for example:
 *
 *   <app-setup-table [columns]="columns">
 *     <ng-template appDataTableCell="countryDesc" let-value let-row="row">...</ng-template>
 *   </app-setup-table>
 *
 * `columns` (a SetupColumnsFn) hides, relabels, reorders or adds columns; an `appDataTableCell` template replaces
 * how the cells of one column render. A table without its own screen opens this component directly.
 */
@Component({
  selector: 'app-setup-table',
  imports: [AlertComponent, ButtonComponent, DataTableComponent, InputDirective, PageBreadcrumbComponent, PaginationComponent, RowActionsMenuComponent, SwitchComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './setup-table.component.html',
})
export class SetupTableComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(SetupApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly pageSizeOptions = PAGE_SIZE_OPTIONS;
  readonly schema = signal<SetupTableSchema | null>(null);
  readonly state = signal<SetupListState | null>(null);
  readonly result = signal<PagedResult<SetupRecord> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly searchText = signal('');
  private readonly customizeColumns = signal<SetupColumnsFn | null>(null);

  /** Optional: changes the list columns of this table (see SetupColumnsFn). */
  @Input() set columns(customize: SetupColumnsFn | null) {
    this.customizeColumns.set(customize);
  }

  /** Optional `<ng-template appDataTableCell="{field}">` children; handed over to the data table. */
  readonly cellTemplates = contentChildren(DataTableCellDirective);

  readonly listColumns = computed<DataTableColumn[]>(() => {
    const schema = this.schema();
    if (!schema) return [];
    const defaults = toColumns(schema);
    const customize = this.customizeColumns();
    return customize ? customize(defaults, schema) : defaults;
  });
  readonly sort = computed<DataTableSort | null>(() => {
    const state = this.state();
    return state?.sortBy ? { key: state.sortBy, direction: state.desc ? 'desc' : 'asc' } : null;
  });
  readonly deleteLabel = computed(() => {
    const schema = this.schema();
    return schema ? deleteActionLabel(schema) : null;
  });
  readonly trail = computed<BreadcrumbItem[]>(() => {
    const schema = this.schema();
    return schema ? this.navigation.trailFor(schema.route) : [];
  });
  readonly rows = computed(() => this.result()?.items ?? []);

  readonly rowKey = (row: Record<string, unknown>): string => {
    const schema = this.schema();
    return schema ? recordKey(schema, row as SetupRecord) : JSON.stringify(row);
  };
  readonly rowClass = (row: Record<string, unknown>): string => {
    const schema = this.schema();
    return schema && isInactive(schema, row as SetupRecord) ? 'text-gray-400 dark:text-gray-500' : '';
  };

  constructor() {
    const schema$ = this.route.data.pipe(map((data) => data['schema'] as SetupTableSchema));

    combineLatest([schema$, this.route.queryParamMap, this.refresh$.pipe(startWith(undefined))])
      .pipe(
        map(([schema, params]) => ({ schema, state: readListState(params, schema) })),
        switchMap(({ schema, state }) => {
          if (this.schema()?.route !== schema.route) this.result.set(null);
          this.schema.set(schema);
          this.state.set(state);
          this.searchText.set(state.search);
          this.loading.set(true);
          this.error.set(null);
          return this.api.list(schema.route, toApiQuery(state, schema)).pipe(
            map((page): ListResult => ({ ok: true, page })),
            catchError((error: unknown) => {
              const problem = toApiProblem(error);
              const message = problem.status === 0 || problem.status >= 500 || problem.status === 403
                ? 'The records could not be loaded.'
                : problemMessage(problem, 'The records could not be loaded.');
              return of<ListResult>({ ok: false, message });
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => {
        this.loading.set(false);
        if (result.ok) {
          this.result.set(result.page);
          // The page is past the end (rows were removed): go to the last page.
          if (!result.page.items.length && result.page.totalCount > 0 && result.page.page > 1) {
            this.updateState({ page: Math.max(1, Math.ceil(result.page.totalCount / result.page.pageSize)) });
          }
        } else {
          this.error.set(result.message);
        }
      });

    this.search$
      .pipe(
        debounceTime(300),
        map((text) => text.trim()),
        distinctUntilChanged(),
        filter((text) => text !== (this.state()?.search ?? '')),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((search) => this.updateState({ search, page: 1 }));
  }

  onSearch(event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.searchText.set(text);
    this.search$.next(text);
  }

  onSortChange(sort: DataTableSort | null): void {
    this.updateState({ sortBy: sort?.key ?? null, desc: sort?.direction === 'desc', page: 1 });
  }

  onPageChange(page: number): void {
    this.updateState({ page });
  }

  onPageSizeChange(pageSize: number): void {
    this.updateState({ pageSize, page: 1 });
  }

  onShowInactiveChange(showInactive: boolean): void {
    this.updateState({ showInactive, page: 1 });
  }

  refresh(): void {
    this.refresh$.next();
  }

  actionsFor(row: Record<string, unknown>): RowActionItem[] {
    const schema = this.schema();
    if (!schema) return [];
    const items: RowActionItem[] = [
      { id: 'open', label: schema.canEdit ? 'Edit' : 'View', icon: schema.canEdit ? 'edit' : 'view', testId: 'row-open' },
    ];
    const label = this.deleteLabel();
    if (label && !this.isInactiveRow(row)) {
      items.push({ id: 'remove', label, icon: schema.deleteMode === 'Soft' ? 'deactivate' : 'delete', tone: 'danger', testId: 'row-delete' });
    }
    return items;
  }

  onRowAction(id: string, row: Record<string, unknown>): void {
    if (id === 'open') this.open(row);
    else if (id === 'remove') this.remove(row);
  }

  isInactiveRow(row: Record<string, unknown>): boolean {
    const schema = this.schema();
    return !!schema && isInactive(schema, row as SetupRecord);
  }

  create(): void {
    this.openDialog('create');
  }

  open(row: Record<string, unknown>): void {
    const schema = this.schema();
    if (!schema) return;
    this.openDialog(schema.canEdit ? 'edit' : 'view', keyValuesOf(schema, row as SetupRecord));
  }

  remove(row: Record<string, unknown>): void {
    const schema = this.schema();
    const label = this.deleteLabel();
    if (!schema || !label) return;
    const record = row as SetupRecord;
    const name = schema.keys.map((key) => String(record[key] ?? '')).join(' / ');
    const soft = schema.deleteMode === 'Soft';

    this.confirmations
      .confirm({
        title: `${label} record?`,
        message: soft
          ? `${name} will be marked inactive. You can reactivate it later with Edit.`
          : `${name} will be deleted. This cannot be undone.`,
        confirmLabel: label,
        tone: 'danger',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(schema, keyValuesOf(schema, record), record.rowVersion ?? '')),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success(soft ? 'The record was deactivated.' : 'The record was deleted.');
          this.refresh();
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          if (problem.code === ProblemCodes.concurrencyConflict) {
            this.toasts.warning('This record was changed by another user. The list was refreshed; try again.');
          } else if (problem.status === 404) {
            this.toasts.warning('This record no longer exists.');
          } else if (problem.code === ProblemCodes.invalidReference) {
            this.toasts.error('This record is still used by other records and cannot be deleted.');
          } else {
            this.toasts.error(problemMessage(problem, 'The record could not be removed.'), {
              description: problem.traceId ? `Reference: ${problem.traceId}` : undefined,
            });
          }
          this.refresh();
        },
      });
  }

  private openDialog(mode: RecordDialogMode, keyValues?: unknown[]): void {
    const schema = this.schema();
    if (!schema) return;
    this.dialogs
      .open<RecordDialogResult, RecordDialogData>(SetupRecordDialogComponent, {
        data: { schema, mode, keyValues },
        size: 'lg',
        disableClose: mode !== 'view',
        ariaLabel: `${mode === 'create' ? 'New' : mode === 'edit' ? 'Edit' : 'View'} ${schema.title} record`,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (!result) return;
        if (result.kind === 'open') {
          this.openDialog('edit', result.keyValues);
          return;
        }
        this.refresh();
      });
  }

  private updateState(change: Partial<SetupListState>): void {
    const current = this.state();
    if (!current) return;
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams({ ...current, ...change }),
      replaceUrl: change.search !== undefined && change.search !== current.search,
    });
  }
}
