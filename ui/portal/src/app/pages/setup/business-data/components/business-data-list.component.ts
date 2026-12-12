import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize, forkJoin } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import {
  BUSINESS_DATA_MENU,
  BusinessDataRoot,
  BusinessDataRow,
  CONFIRM_SAVE_TEXT,
  CONFIRM_SAVE_TITLE,
  ENTER_NODE_NAME,
  SAVED_TEXT,
} from '../models/business-data.models';
import { BusinessDataApiService } from '../services/business-data-api.service';

type RowField = keyof BusinessDataRow;

/** A root name must be a valid XML element name, because the data is stored as XML. */
const XML_NAME = /^[A-Za-z_][A-Za-z0-9_.-]*$/;

/** Legacy XmlMaintenance row check; the row number is the 0-based grid row index. */
export function firstRowError(rows: BusinessDataRow[]): string | null {
  for (let index = 0; index < rows.length; index++) {
    if (!rows[index].displayMember.trim()) return `Please Enter Display Member in row ${index}`;
    if (!rows[index].valueMember.trim()) return `Please Enter Value Member in row ${index}`;
  }
  return null;
}

/**
 * Utilities > Business Data Maintenance (legacy XmlMaintenance): pick a root of the business data, edit its rows
 * (Seq Num, Display Member, Value Member, Comment), add rows and new roots. There is no root delete, as in legacy.
 * Edits stay in memory per root; Save writes every root that changed.
 */
@Component({
  selector: 'app-business-data-list',
  imports: [AlertComponent, ButtonComponent, InputDirective, PageBreadcrumbComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './business-data-list.component.html',
})
export class BusinessDataListComponent {
  private readonly api = inject(BusinessDataApiService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Business Data Maintenance';
  readonly columns: ReadonlyArray<{ field: RowField; caption: string }> = [
    { field: 'seqNum', caption: 'Seq Num' },
    { field: 'displayMember', caption: 'Display Member' },
    { field: 'valueMember', caption: 'Value Member' },
    { field: 'comment', caption: 'Comment' },
  ];
  readonly roots = signal<BusinessDataRoot[]>([]);
  readonly selected = signal('');
  /** Rows being edited, by root name (only roots opened so far). */
  readonly drafts = signal<Record<string, BusinessDataRow[]>>({});
  private readonly originals = signal<Record<string, string>>({});
  readonly nodeName = signal('');
  readonly nodeError = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly canUpdate = signal(false);
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('business-data'));
  readonly rootOptions = computed(() => this.roots().map((root) => ({ value: root.name, label: root.name })));
  readonly rows = computed(() => this.drafts()[this.selected()] ?? []);

  constructor() {
    this.permissions
      .levelOf(BUSINESS_DATA_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.loadRoots();
  }

  /** Legacy combo "Business Data Roots": the grid shows the chosen root; edits of other roots are kept. */
  selectRoot(name: string): void {
    if (!name || name === this.selected()) return;
    this.selected.set(name);
    this.error.set(null);
    if (this.drafts()[name]) return;
    this.loading.set(true);
    this.api
      .root(name)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (detail) => this.remember(name, detail.rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The business data could not be loaded.')),
      });
  }

  /** Legacy "Add Value": one blank row at the end. */
  addValue(): void {
    this.editRows((rows) => [...rows, { seqNum: '', displayMember: '', valueMember: '', comment: '' }]);
  }

  /** Legacy grid Delete key. */
  removeRow(index: number): void {
    this.editRows((rows) => rows.filter((_, position) => position !== index));
  }

  setCell(index: number, field: RowField, value: string): void {
    this.editRows((rows) => rows.map((row, position) => (position === index ? { ...row, [field]: value } : row)));
  }

  /** Legacy " Add Node": a new empty root, selected. It is stored by Save once it has rows. */
  addNode(): void {
    if (!this.canUpdate()) return;
    const name = this.nodeName().trim();
    if (!name) {
      this.nodeError.set(ENTER_NODE_NAME);
      return;
    }
    if (!XML_NAME.test(name)) {
      this.nodeError.set(`"${name}" is not a valid node name. Use letters, digits, "_", "-" and "."; start with a letter or "_".`);
      return;
    }
    if (this.roots().some((root) => root.name.toLowerCase() === name.toLowerCase())) {
      this.nodeError.set(`The node "${name}" already exists.`);
      return;
    }
    this.nodeError.set(null);
    this.nodeName.set('');
    this.roots.update((roots) => [...roots, { name, rowCount: 0 }]);
    this.remember(name, []);
    this.selected.set(name);
    this.error.set(null);
  }

  hasChanges(): boolean {
    return this.changedRoots().length > 0;
  }

  save(): void {
    if (!this.canUpdate() || this.saving()) return;
    const changed = this.changedRoots();
    const order = [this.selected(), ...changed.filter((name) => name !== this.selected())].filter((name) => changed.includes(name));
    for (const name of order) {
      const message = firstRowError(this.drafts()[name]);
      if (message) {
        this.selected.set(name);
        this.error.set(message);
        return;
      }
    }
    this.error.set(null);
    this.confirmations
      .confirm({ title: CONFIRM_SAVE_TITLE, message: CONFIRM_SAVE_TEXT, confirmLabel: 'Yes', cancelLabel: 'No', tone: 'danger' })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((confirmed) => {
        if (confirmed) this.persist(changed);
      });
  }

  private persist(names: string[]): void {
    if (!names.length) {
      this.toasts.success(SAVED_TEXT);
      return;
    }
    this.saving.set(true);
    forkJoin(names.map((name) => this.api.save(name, this.drafts()[name])))
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success(SAVED_TEXT);
          const current = this.selected();
          this.drafts.set({});
          this.originals.set({});
          this.loadRoots(current);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The business data could not be saved.')),
      });
  }

  private loadRoots(keep = ''): void {
    this.api
      .roots()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (roots) => {
          this.roots.set(roots);
          this.selected.set('');
          const target = roots.find((root) => root.name === keep) ?? roots[0];
          if (target) this.selectRoot(target.name);
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The business data roots could not be loaded.')),
      });
  }

  private remember(name: string, rows: BusinessDataRow[]): void {
    this.drafts.update((all) => ({ ...all, [name]: rows }));
    this.originals.update((all) => ({ ...all, [name]: JSON.stringify(rows) }));
  }

  private editRows(update: (rows: BusinessDataRow[]) => BusinessDataRow[]): void {
    const name = this.selected();
    if (!name || !this.canUpdate() || !this.drafts()[name]) return;
    this.drafts.update((all) => ({ ...all, [name]: update(all[name]) }));
  }

  private changedRoots(): string[] {
    const originals = this.originals();
    const drafts = this.drafts();
    return Object.keys(drafts).filter((name) => JSON.stringify(drafts[name]) !== originals[name]);
  }
}
