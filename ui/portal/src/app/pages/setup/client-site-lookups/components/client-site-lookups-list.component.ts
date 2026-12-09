import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, filter, finalize, of } from 'rxjs';
import { ProblemCodes, problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { ClientSiteLookupsApiService } from '../services/client-site-lookups-api.service';
import {
  CLIENT_SITE_LOOKUPS_MENU,
  CherwellClientOption,
  ClientSiteLookupsDto,
  SITE_LOOKUP_LABELS,
  SaveClientSiteCodes,
  SiteLookupCode,
  SiteLookupKind,
} from '../models/client-site-lookups.models';
import { SiteLookupAddDialogComponent, SiteLookupAddDialogData } from './site-lookup-add-dialog.component';

/** Legacy message 1112200. */
export const UNSAVED_CHANGES_MESSAGE = 'You have unsaved changes. Do you want to discard them?';
/** Legacy message 1076 with "Client Site Lookups". */
export const SAVED_MESSAGE = 'Client Site Lookups saved successfully.';

interface CodeList {
  assigned: SiteLookupCode[];
  available: SiteLookupCode[];
  defaultCode: string | null;
  dirty: boolean;
}

function toList(assigned: SiteLookupCode[], available: SiteLookupCode[]): CodeList {
  return { assigned: [...assigned], available: [...available], defaultCode: assigned.find((c) => c.defaultInd === 'Y')?.code ?? null, dirty: false };
}

/** The legacy DEFAULT_REQUIRED check: a list with codes needs one default. */
export function defaultMissing(list: CodeList): boolean {
  return list.assigned.length > 0 && !list.assigned.some((c) => c.code === list.defaultCode);
}

/**
 * Maintain > Clients > Client Site Lookups (legacy ClientSiteInfo): pick a Cherwell client, then keep the site statuses
 * and site types it uses, each with one default. Save sends both changed lists; codes removed here are deleted.
 */
@Component({
  selector: 'app-client-site-lookups-list',
  imports: [AlertComponent, ButtonComponent, PageBreadcrumbComponent, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './client-site-lookups-list.component.html',
})
export class ClientSiteLookupsListComponent {
  private readonly api = inject(ClientSiteLookupsApiService);
  private readonly dialogs = inject(DialogService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly toasts = inject(ToastService);
  private readonly navigation = inject(NavigationService);
  private readonly permissions = inject(MenuPermissionService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Client Site Lookups';
  readonly labels = SITE_LOOKUP_LABELS;
  readonly kinds: SiteLookupKind[] = ['statuses', 'types'];
  readonly tabLabels: Readonly<Record<SiteLookupKind, string>> = { statuses: 'Site Statuses', types: 'Site Types' };
  readonly clients = signal<CherwellClientOption[]>([]);
  readonly selectedUid = signal('');
  readonly lookups = signal<ClientSiteLookupsDto | null>(null);
  readonly lists = signal<Record<SiteLookupKind, CodeList> | null>(null);
  readonly tab = signal<SiteLookupKind>('statuses');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly submitted = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);
  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('client-site-lookups'));
  readonly clientOptions = computed(() => this.clients().map((c) => ({ value: c.clientUid, label: `${c.clientName ?? ''} (${c.clientUid})` })));
  readonly client = computed(() => this.clients().find((c) => c.clientUid === this.selectedUid()) ?? null);
  readonly current = computed(() => this.lists()?.[this.tab()] ?? null);
  readonly dirty = computed(() => !!this.lists() && (this.lists()!.statuses.dirty || this.lists()!.types.dirty));

  constructor() {
    this.permissions
      .levelOf(CLIENT_SITE_LOOKUPS_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api
      .clients()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (clients) => this.clients.set(clients),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The Cherwell clients could not be loaded.')),
      });
  }

  /** Legacy mcmbCherwellClient_SelectedIndexChanged: asks before dropping unsaved changes. */
  selectClient(uid: string): void {
    if (uid === this.selectedUid()) return;
    this.confirmDiscard().subscribe(() => {
      this.selectedUid.set(uid);
      this.reload();
    });
  }

  /** Legacy Reset: reads the client again. */
  reload(): void {
    const client = this.client();
    this.submitted.set(false);
    this.error.set(null);
    if (!client) {
      this.lookups.set(null);
      this.lists.set(null);
      return;
    }
    this.loading.set(true);
    this.api
      .get(client.clientId, client.clientUid)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => this.apply(data),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The site lookups could not be loaded.')),
      });
  }

  isDefault(code: SiteLookupCode): boolean {
    return this.current()?.defaultCode === code.code;
  }

  /** Legacy single check box per list: one default. */
  setDefault(code: string): void {
    this.change((list) => ({ ...list, defaultCode: code }));
  }

  /** Legacy "copy left": the code goes back to the available list. */
  remove(code: string): void {
    this.change((list) => {
      const item = list.assigned.find((c) => c.code === code);
      return {
        ...list,
        assigned: list.assigned.filter((c) => c.code !== code),
        available: item ? [...list.available, { ...item, defaultInd: 'N' }].sort((a, b) => a.code.localeCompare(b.code)) : list.available,
        defaultCode: list.defaultCode === code ? null : list.defaultCode,
      };
    });
  }

  /** Legacy "copy all left". */
  removeAll(): void {
    this.change((list) => ({
      ...list,
      assigned: [],
      available: [...list.available, ...list.assigned.map((c) => ({ ...c, defaultInd: 'N' }))].sort((a, b) => a.code.localeCompare(b.code)),
      defaultCode: null,
    }));
  }

  /** Opens the picker of the codes the client does not use yet. */
  add(): void {
    const kind = this.tab();
    const list = this.current();
    if (!list || !this.canUpdate()) return;
    this.dialogs
      .open<string[], SiteLookupAddDialogData>(SiteLookupAddDialogComponent, {
        data: { label: this.labels[kind], available: list.available },
        size: 'md',
        ariaLabel: `Add ${this.labels[kind]} codes`,
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((codes) => {
        if (codes?.length) this.addCodes(kind, codes);
      });
  }

  addCodes(kind: SiteLookupKind, codes: string[]): void {
    this.change(
      (list) => ({
        ...list,
        assigned: [...list.assigned, ...list.available.filter((c) => codes.includes(c.code))],
        available: list.available.filter((c) => !codes.includes(c.code)),
      }),
      kind,
    );
  }

  missingDefault(kind: SiteLookupKind): boolean {
    const list = this.lists()?.[kind];
    return !!list && defaultMissing(list);
  }

  save(): void {
    const lists = this.lists();
    const client = this.client();
    if (!lists || !client || this.saving() || !this.canUpdate()) return;
    this.submitted.set(true);
    const missing = this.kinds.find((kind) => defaultMissing(lists[kind]));
    if (missing) {
      this.tab.set(missing);
      this.error.set(`Select a default ${this.labels[missing]}.`);
      return;
    }
    this.error.set(null);
    const body = (list: CodeList): SaveClientSiteCodes | null => (list.dirty ? { codes: list.assigned.map((c) => c.code), defaultCode: list.defaultCode } : null);
    this.saving.set(true);
    this.api
      .save(client.clientId, client.clientUid, { statuses: body(lists.statuses), types: body(lists.types) })
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => {
          this.toasts.success(SAVED_MESSAGE);
          this.submitted.set(false);
          this.apply(data);
        },
        error: (error: unknown) => {
          const problem = toApiProblem(error);
          this.error.set(
            problem.code === ProblemCodes.concurrencyConflict
              ? 'The lookups were changed by another user. Reset to see the changes, then save again.'
              : problemMessage(problem, 'The site lookups could not be saved.'),
          );
        },
      });
  }

  private apply(data: ClientSiteLookupsDto): void {
    this.lookups.set(data);
    this.lists.set({ statuses: toList(data.statuses, data.availableStatuses), types: toList(data.types, data.availableTypes) });
  }

  private change(update: (list: CodeList) => CodeList, kind: SiteLookupKind = this.tab()): void {
    const lists = this.lists();
    if (!lists || !this.canUpdate()) return;
    this.lists.set({ ...lists, [kind]: { ...update(lists[kind]), dirty: true } });
  }

  private confirmDiscard(): Observable<boolean> {
    if (!this.dirty()) return of(true);
    return this.confirmations
      .confirm({ title: 'Unsaved changes', message: UNSAVED_CHANGES_MESSAGE, confirmLabel: 'Yes', cancelLabel: 'No', tone: 'danger' })
      .pipe(filter(Boolean), takeUntilDestroyed(this.destroyRef));
  }
}
