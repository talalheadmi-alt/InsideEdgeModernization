import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, finalize, switchMap } from 'rxjs';
import { problemMessage, toApiProblem } from '../../../../core/http/api-problem';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { AlertComponent } from '../../../../shared/components/ui/alert/alert.component';
import { ButtonComponent } from '../../../../shared/components/ui/button/button.component';
import { DialogShellComponent } from '../../../../shared/components/ui/dialog-shell/dialog-shell.component';
import { RowActionItem, RowActionsMenuComponent } from '../../../../shared/components/ui/row-actions-menu/row-actions-menu.component';
import { SpinnerComponent } from '../../../../shared/components/ui/spinner/spinner.component';
import { SiteContactFormDialogComponent, SiteContactFormDialogData, SiteContactFormDialogResult } from './site-contact-form-dialog.component';
import { SitesApiService } from '../services/sites-api.service';
import { SiteContactSummary, SubFormPermission } from '../models/sites.models';

export interface SiteContactsDialogData {
  siteId: number;
  siteName: string;
  /** Update with the Sites menu at Update on an unlocked site; View otherwise (legacy GetFormMode). */
  permission: SubFormPermission;
}

/** Legacy message 1072 with "Contact". */
export const DELETE_CONTACT_MESSAGE = 'Are you sure you want to delete this Contact?';

/**
 * Site Contacts popup (legacy ContactScreen in SiteContact mode): the Site Contact Summary of the site with New Contact,
 * edit and delete. The legacy site contact has no external e-mail address. A contact still used by another record is
 * not deleted.
 */
@Component({
  selector: 'app-site-contacts-dialog',
  imports: [AlertComponent, ButtonComponent, DialogShellComponent, RowActionsMenuComponent, SpinnerComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './site-contacts-dialog.component.html',
})
export class SiteContactsDialogComponent implements OnInit {
  private readonly api = inject(SitesApiService);
  private readonly dialogs = inject(DialogService);
  private readonly toasts = inject(ToastService);
  private readonly confirmations = inject(ConfirmDialogService);
  private readonly destroyRef = inject(DestroyRef);
  readonly dialogRef = inject<DialogRef<void>>(DialogRef);
  readonly data = inject<SiteContactsDialogData>(DIALOG_DATA);

  readonly title = `Site Contacts of ${this.data.siteId} - ${this.data.siteName}`;
  readonly canUpdate = this.data.permission === 'Update';
  readonly loading = signal(true);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly rows = signal<SiteContactSummary[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api
      .contacts(this.data.siteId)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (rows) => this.rows.set(rows),
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The site contacts could not be loaded.')),
      });
  }

  isActive(row: SiteContactSummary): boolean {
    return (row.activeInd ?? 'Y').trim().toUpperCase() !== 'N';
  }

  actionsFor(): RowActionItem[] {
    const items: RowActionItem[] = [
      { id: 'open', label: this.canUpdate ? 'Edit' : 'View', icon: this.canUpdate ? 'edit' : 'view', testId: 'contact-open' },
    ];
    if (this.canUpdate) items.push({ id: 'delete', label: 'Delete', icon: 'delete', tone: 'danger', testId: 'contact-delete' });
    return items;
  }

  onAction(id: string, row: SiteContactSummary): void {
    if (id === 'open') this.openForm(this.canUpdate ? 'edit' : 'view', row.contactId);
    else if (id === 'delete') this.delete(row);
  }

  create(): void {
    if (this.canUpdate) this.openForm('create');
  }

  private openForm(mode: SiteContactFormDialogData['mode'], contactId?: number): void {
    this.dialogs
      .open<SiteContactFormDialogResult, SiteContactFormDialogData>(SiteContactFormDialogComponent, {
        data: { mode, siteId: this.data.siteId, contactId },
        size: 'xl',
        ariaLabel: mode === 'create' ? 'New Site Contact' : 'Site Contact',
        disableClose: mode !== 'view',
      })
      .closed.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((result) => {
        if (result) this.load();
      });
  }

  private delete(row: SiteContactSummary): void {
    if (!this.canUpdate || this.busy()) return;
    this.confirmations
      .confirm({ title: 'Delete contact?', message: DELETE_CONTACT_MESSAGE, confirmLabel: 'Delete', tone: 'danger' })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busy.set(true);
          this.error.set(null);
          return this.api.deleteContact(this.data.siteId, row.contactId).pipe(finalize(() => this.busy.set(false)));
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          this.toasts.success('Contact deleted.');
          this.load();
        },
        error: (error: unknown) => this.error.set(problemMessage(toApiProblem(error), 'The contact could not be deleted.')),
      });
  }
}
