import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { BreadcrumbItem, PageBreadcrumbComponent } from '../../../../shared/components/common/page-breadcrumb/page-breadcrumb.component';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { InputDirective } from '../../../../shared/components/ui/input/input.directive';
import { SelectFieldComponent } from '../../../../shared/components/ui/select/select-field.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatDateTime } from '../../../../shared/utils/format';
import { utilityErrorText } from '../../utility-errors';
import { CherwellClient, SITE_UTILITY_MENU, SiteUtilityData, SiteUtilityRow, UtilityCodeOption } from '../models/site-utility.models';
import { SiteUtilityApiService } from '../services/site-utility-api.service';
import { SITE_COLUMNS, SiteColumn, duplicateMessages, editSite } from './site-utility-columns';

/** Legacy message 1112200 (client change and Reset with unsaved edits). */
export const UNSAVED_CHANGES_MESSAGE = 'You have unsaved changes. Discard and continue?';

/**
 * Utilities > Site Utility (legacy SiteUtility). Pick a Cherwell client and Retrieve its active sites, edit them in the
 * grid, add an active site that belongs to no client by its Site ID, and Save the changed rows through
 * usp_i_u_site_siteclient. Locked sites are read only without Sites / Edit Locked Sites. Editing needs the Update
 * permission.
 */
@Component({
  selector: 'app-site-utility',
  imports: [AlertComponent, ButtonComponent, InputDirective, PageBreadcrumbComponent, RouterLink, SelectFieldComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block xl:flex xl:min-h-0 xl:flex-1 xl:flex-col' },
  templateUrl: './site-utility.component.html',
})
export class SiteUtilityComponent {
  private readonly api = inject(SiteUtilityApiService);
  private readonly navigation = inject(NavigationService);
  private readonly confirmDialog = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);

  readonly title = 'Site Utility';
  readonly columns = SITE_COLUMNS;
  readonly yesNoOptions = [
    { value: 'Y', label: 'Yes' },
    { value: 'N', label: 'No' },
  ];

  readonly clients = signal<CherwellClient[]>([]);
  readonly zones = signal<UtilityCodeOption[]>([]);
  readonly countries = signal<UtilityCodeOption[]>([]);
  readonly selectedUid = signal<string | undefined>(undefined);
  readonly data = signal<SiteUtilityData | null>(null);
  readonly rows = signal<SiteUtilityRow[]>([]);
  readonly addSiteText = signal('');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly canUpdate = signal(false);

  readonly trail = computed<BreadcrumbItem[]>(() => this.navigation.trailFor('utilities/site-utility'));
  readonly client = computed(() => this.clients().find((c) => c.clientUid === this.selectedUid()) ?? null);
  readonly clientOptions = computed(() =>
    this.clients().map((c) => ({ value: c.clientUid, label: `${c.clientName ?? c.clientUid} (${c.clientId})` })),
  );
  readonly statusOptions = computed(() => (this.data()?.statuses ?? []).map((s) => ({ value: s.code, label: s.description })));
  readonly siteTypeOptions = computed(() => (this.data()?.siteTypes ?? []).map((s) => ({ value: s.code, label: s.description })));
  readonly changedCount = computed(() => this.rows().filter((r) => r.siteUpdated || r.siteClientUpdated || r.newSiteClient).length);
  private readonly zoneNames = computed(() => new Map(this.zones().map((z) => [z.code, z.description])));
  private readonly countryNames = computed(() => new Map(this.countries().map((c) => [c.code, c.description])));

  constructor() {
    inject(MenuPermissionService)
      .levelOf(SITE_UTILITY_MENU)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((level) => this.canUpdate.set(level === 'Update'));
    this.api
      .lookups()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (lookups) => {
          this.clients.set(lookups.clients);
          this.zones.set(lookups.zones);
          this.countries.set(lookups.countries);
        },
        error: () => undefined,
      });
  }

  /** Legacy mcmbCherwellClient_SelectedIndexChanged: unsaved edits are dropped only when the user agrees. */
  selectClient(uid: string): void {
    const previous = this.selectedUid();
    if (uid === previous) return;
    this.selectedUid.set(uid);
    this.discardChanges(
      () => {
        this.error.set(null);
        this.clearGrid();
      },
      () => this.selectedUid.set(previous),
    );
  }

  /** Legacy btnCopyUID_Click. */
  copyUid(): void {
    const uid = this.client()?.clientUid;
    if (uid) void navigator.clipboard?.writeText(uid);
  }

  /** Legacy Retrieve (enabled once a client is picked). */
  retrieve(): void {
    const client = this.client();
    if (!client) return;
    this.error.set(null);
    this.loading.set(true);
    this.api
      .get(client.clientId, client.clientUid)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => this.show(data),
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The sites could not be loaded.')),
      });
  }

  /** Locked sites stay read only without the Sites / Edit Locked Sites permission. */
  isReadOnly(row: SiteUtilityRow, column: SiteColumn): boolean {
    return column.editor === 'none' || !this.canUpdate() || (row.siteLockedIndicator === 'Y' && !this.data()?.canEditLockedSites);
  }

  display(row: SiteUtilityRow, column: SiteColumn): string {
    const value = row[column.key];
    if (value === null || value === undefined || value === '') return '';
    switch (column.display) {
      case 'dateTime':
        return formatDateTime(String(value));
      case 'zone':
        return this.zoneNames().get(String(value)) ?? String(value);
      case 'country':
        return this.countryNames().get(String(value).trim()) ?? String(value);
      default:
        return typeof value === 'boolean' ? (value ? 'Yes' : 'No') : String(value);
    }
  }

  textOf(row: SiteUtilityRow, column: SiteColumn): string {
    const value = row[column.key];
    return value === null || value === undefined ? '' : String(value);
  }

  onText(index: number, column: SiteColumn, event: Event): void {
    const text = (event.target as HTMLInputElement).value;
    this.edit(index, column, text === '' ? null : text);
  }

  onNumber(index: number, column: SiteColumn, event: Event): void {
    const text = (event.target as HTMLInputElement).value.trim();
    const number = Number(text);
    this.edit(index, column, text === '' || !Number.isFinite(number) ? null : number);
  }

  onChoice(index: number, column: SiteColumn, value: string): void {
    this.edit(index, column, value);
  }

  onBoolean(index: number, column: SiteColumn, event: Event): void {
    this.edit(index, column, (event.target as HTMLInputElement).checked);
  }

  onAddSiteInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = input.value.replace(/\D/g, '').slice(0, 9);
    if (digits !== input.value) input.value = digits;
    this.addSiteText.set(digits);
  }

  /** Legacy Add Site: an active site that belongs to no client joins the client on Save. */
  addSite(): void {
    const siteId = Number(this.addSiteText());
    const client = this.client();
    if (!client || !this.data() || !(siteId > 0)) return;
    if (this.rows().some((r) => r.siteId === siteId)) {
      this.error.set(`Site ${siteId} is already in the list.`);
      return;
    }
    this.error.set(null);
    this.api
      .siteToAdd(siteId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (site) => {
          this.rows.set([...this.rows(), { ...site, clientUserId: client.clientUid, newSiteClient: true, siteUpdated: false, siteClientUpdated: false }]);
          this.addSiteText.set('');
        },
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The site could not be added.')),
      });
  }

  /** Legacy Save: the changed rows, then Retrieve again (no message). Duplicate Store Num / Site Code are refused. */
  save(): void {
    const client = this.client();
    const changed = this.rows().filter((r) => r.siteUpdated || r.siteClientUpdated || r.newSiteClient);
    if (!client || !changed.length || !this.canUpdate()) return;
    const duplicates = duplicateMessages(this.rows());
    if (duplicates.length) {
      this.error.set(duplicates.join(' '));
      return;
    }
    this.error.set(null);
    this.saving.set(true);
    this.api
      .save(client.clientId, client.clientUid, changed)
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (data) => this.show(data),
        error: (error: unknown) => this.error.set(utilityErrorText(error, 'The sites could not be saved.')),
      });
  }

  /** Legacy Reset. */
  reset(): void {
    this.discardChanges(() => {
      this.selectedUid.set(undefined);
      this.error.set(null);
      this.clearGrid();
    });
  }

  /** Runs discard at once without edits, otherwise after legacy message 1112200 is answered Yes. */
  private discardChanges(discard: () => void, keep: () => void = () => undefined): void {
    if (!this.changedCount()) {
      discard();
      return;
    }
    this.confirmDialog
      .confirm({ title: this.title, message: UNSAVED_CHANGES_MESSAGE, confirmLabel: 'Yes', cancelLabel: 'No' })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((yes) => (yes ? discard() : keep()));
  }

  readonly rowKey = (row: SiteUtilityRow): number => row.siteId;

  private edit(index: number, column: SiteColumn, value: SiteUtilityRow[keyof SiteUtilityRow]): void {
    const rows = [...this.rows()];
    rows[index] = editSite(rows[index], column, value);
    this.rows.set(rows);
  }

  private show(data: SiteUtilityData): void {
    this.data.set(data);
    this.rows.set(data.sites.map((s) => ({ ...s, siteUpdated: false, siteClientUpdated: false, newSiteClient: false })));
  }

  private clearGrid(): void {
    this.data.set(null);
    this.rows.set([]);
    this.addSiteText.set('');
  }
}
