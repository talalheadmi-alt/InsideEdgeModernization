import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { formatLegacyDateTime } from '../../warehouses/rules/warehouse-form.rules';
import { SitesApiService } from '../services/sites-api.service';
import { SiteHistoryEntry } from '../models/sites.models';

export interface SiteHistoryDialogData {
  siteId: number;
  siteName: string;
}

export interface SiteHistoryColumn {
  key: keyof SiteHistoryEntry;
  label: string;
  /** Legacy SetGridColumnsAlignment MiddleRight. */
  alignEnd?: boolean;
  /** Legacy format MM/dd/yyyy hh:mm tt. */
  dateTime?: boolean;
}

/** The columns of the legacy grid (SiteHistory.cs strGridColumns), in the legacy order. */
export const SITE_HISTORY_COLUMNS: readonly SiteHistoryColumn[] = [
  { key: 'oldSiteName', label: 'Old Site Name' },
  { key: 'newSiteName', label: 'New Site Name' },
  { key: 'oldSiteAddr1', label: 'Old Site Addr 1' },
  { key: 'newSiteAddr1', label: 'New Site Addr 1' },
  { key: 'oldSiteCity', label: 'Old Site City' },
  { key: 'newSiteCity', label: 'New Site City' },
  { key: 'oldSiteState', label: 'Old Site State' },
  { key: 'newSiteState', label: 'New Site State' },
  { key: 'oldSiteZip', label: 'Old Site Zip', alignEnd: true },
  { key: 'newSiteZip', label: 'New Site Zip', alignEnd: true },
  { key: 'oldStoreNum', label: 'Old Store Num', alignEnd: true },
  { key: 'newStoreNum', label: 'New Store Num', alignEnd: true },
  { key: 'oldSitePhoneNum', label: 'Old Site Phone Num', alignEnd: true },
  { key: 'newSitePhoneNum', label: 'New Site Phone Num', alignEnd: true },
  { key: 'oldSiteCountry', label: 'Old Site Country' },
  { key: 'newSiteCountry', label: 'New Site Country' },
  { key: 'oldStatusCd', label: 'Old Status Cd' },
  { key: 'newStatusCd', label: 'New Status Cd' },
  { key: 'reasonCd', label: 'Reason Cd', alignEnd: true },
  { key: 'lastUpdatedBy', label: 'Last Updated By' },
  { key: 'lastUpdateDt', label: 'Last Update Date', dateTime: true },
  { key: 'oldActiveInd', label: 'Old Active Ind' },
  { key: 'newActiveInd', label: 'New Active Ind' },
];

/** Site History popup (legacy Site\SiteHistory.cs): the read-only grid of the changes usp_site kept in site_chg. */
@Component({
  selector: 'app-site-history-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './site-history-dialog.component.html',
})
export class SiteHistoryDialogComponent implements OnInit {
  private readonly api = inject(SitesApiService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<SiteHistoryDialogData>(DIALOG_DATA);

  readonly title = `Site History of ${this.data.siteId} - ${this.data.siteName}`;
  readonly columns = SITE_HISTORY_COLUMNS;
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly rows = signal<SiteHistoryEntry[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .history(this.data.siteId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The site history could not be loaded.')),
      });
  }

  cell(row: SiteHistoryEntry, column: SiteHistoryColumn): string {
    const value = row[column.key];
    if (column.dateTime) return formatLegacyDateTime(value as string | null | undefined);
    return value === null || value === undefined ? '' : String(value);
  }

  rowKey(row: SiteHistoryEntry): string {
    return row.lastChangedDt;
  }
}
