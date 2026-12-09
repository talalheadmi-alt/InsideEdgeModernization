import { HttpErrorResponse } from '@angular/common/http';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of, throwError } from 'rxjs';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { SetupApiService } from '../../../core/setup/setup-api.service';
import { PagedResult, SetupRecord } from '../../../core/setup/setup.models';
import { DataTableCellDirective } from '../../../shared/components/ui/data-table/data-table.component';
import { makeSchema } from '../../../testing/setup-testing';
import { RecordDialogData, SetupRecordDialogComponent } from '../components/setup-record-dialog/setup-record-dialog.component';
import { SetupColumnsFn, SetupTableComponent } from './setup-table.component';

function page(items: SetupRecord[], totalCount = items.length): PagedResult<SetupRecord> {
  return { items, page: 1, pageSize: 25, totalCount, totalPages: Math.ceil(totalCount / 25) };
}

/** A table screen that customizes its list, the way a tables/{name}/{name}.component.ts would. */
@Component({
  imports: [SetupTableComponent, DataTableCellDirective],
  template: `
    <app-setup-table [columns]="columns">
      <ng-template appDataTableCell="countryDesc" let-value let-row="row">
        <strong data-testid="custom-cell">{{ row['countryCd'] }} - {{ value }}</strong>
      </ng-template>
    </app-setup-table>
  `,
})
class CustomizedCountriesComponent {
  readonly columns: SetupColumnsFn = (defaults) =>
    defaults
      .filter((column) => column.key !== 'activeInd')
      .map((column) => (column.key === 'countryDesc' ? { ...column, label: 'Country', sortable: false } : column));
}

const ROWS: SetupRecord[] = [
  { countryCd: 'US', countryDesc: 'United States', activeInd: 'Y', rowVersion: 'rv-us' },
  { countryCd: 'XX', countryDesc: 'Old country', activeInd: 'N', rowVersion: 'rv-xx' },
];

describe('SetupTableComponent', () => {
  const schema = makeSchema();
  let list: jasmine.Spy;
  let remove: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let dialogClosed: Subject<unknown>;

  async function render(url = '/setup/countries'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function openMenu(harness: RouterTestingHarness, element: HTMLElement, index = 0): void {
    element.querySelectorAll<HTMLButtonElement>('[data-testid="row-menu"]')[index].click();
    harness.detectChanges();
  }

  beforeEach(() => {
    list = jasmine.createSpy('list').and.returnValue(of(page(ROWS)));
    remove = jasmine.createSpy('delete').and.returnValue(of(undefined));
    dialogClosed = new Subject();
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: dialogClosed, close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/countries', component: SetupTableComponent, data: { schema } }]),
        { provide: SetupApiService, useValue: { list, delete: remove } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Admin' }] } },
      ],
    });
  });

  it('loads the first page of active rows and shows them', async () => {
    const { element } = await render();

    expect(list).toHaveBeenCalledWith('countries', {
      page: 1,
      pageSize: 25,
      search: undefined,
      sortBy: undefined,
      desc: undefined,
      activeOnly: true,
    });
    expect(element.textContent).toContain('United States');
    expect(element.textContent).toContain('Admin');
    expect(element.querySelector('[data-testid="pagination-summary"]')!.textContent).toContain('Showing 1-2 of 2');
  });

  it('marks inactive rows and offers no deactivate for them', async () => {
    const { harness, element } = await render();
    const rows = Array.from(element.querySelectorAll('tbody tr'));

    openMenu(harness, element);
    expect(document.querySelector('[data-testid="row-delete"]')!.textContent).toContain('Deactivate');
    expect(rows[1].querySelector('[data-testid="inactive-badge"]')).not.toBeNull();
    document.querySelector<HTMLElement>('.cdk-overlay-backdrop')!.click();
    harness.detectChanges();
    openMenu(harness, element, 1);
    expect(document.querySelector('[data-testid="row-delete"]')).toBeNull();
  });

  it('reads the list state from the URL', async () => {
    await render('/setup/countries?page=2&size=50&q=uni&sort=-countryDesc&inactive=1');

    expect(list).toHaveBeenCalledWith('countries', {
      page: 2,
      pageSize: 50,
      search: 'uni',
      sortBy: 'countryDesc',
      desc: true,
      activeOnly: undefined,
    });
  });

  it('keeps sorting in the URL', async () => {
    const { harness, element } = await render();
    element.querySelector<HTMLButtonElement>('[data-sort="countryDesc"]')!.click();
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/setup/countries?sort=countryDesc');
    expect(list).toHaveBeenCalledWith('countries', jasmine.objectContaining({ sortBy: 'countryDesc', desc: false }));
  });

  it('searches after a short pause', async () => {
    const { harness, element } = await render();
    const input = element.querySelector<HTMLInputElement>('[data-testid="setup-search"]')!;
    input.value = 'uni';
    input.dispatchEvent(new Event('input'));
    await new Promise((resolve) => setTimeout(resolve, 350));
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/setup/countries?q=uni');
    expect(list).toHaveBeenCalledWith('countries', jasmine.objectContaining({ search: 'uni', page: 1 }));
  });

  it('deactivates a row after confirmation and reloads the list', async () => {
    const success = spyOn(TestBed.inject(ToastService), 'success').and.returnValue(1);
    const { harness, element } = await render();
    openMenu(harness, element);
    document.querySelector<HTMLButtonElement>('[data-testid="row-delete"]')!.click();
    harness.detectChanges();

    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ title: 'Deactivate record?', tone: 'danger' }));
    expect(remove).toHaveBeenCalledWith(schema, ['US'], 'rv-us');
    expect(success).toHaveBeenCalledWith('The record was deactivated.');
    expect(list).toHaveBeenCalledTimes(2);
  });

  it('does nothing when the deactivation is cancelled', async () => {
    confirm.and.returnValue(of(false));
    const { harness, element } = await render();
    openMenu(harness, element);
    document.querySelector<HTMLButtonElement>('[data-testid="row-delete"]')!.click();
    harness.detectChanges();

    expect(remove).not.toHaveBeenCalled();
  });

  it('explains a conflict when deleting', async () => {
    remove.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    const warning = spyOn(TestBed.inject(ToastService), 'warning').and.returnValue(1);
    const { harness, element } = await render();
    openMenu(harness, element);
    document.querySelector<HTMLButtonElement>('[data-testid="row-delete"]')!.click();
    harness.detectChanges();

    expect(warning).toHaveBeenCalledWith(jasmine.stringContaining('changed by another user'));
    expect(list).toHaveBeenCalledTimes(2);
  });

  it('opens the create dialog and reloads after a save', async () => {
    const { harness, element } = await render();
    element.querySelector<HTMLButtonElement>('[data-testid="setup-create"]')!.click();
    harness.detectChanges();

    expect(openDialog).toHaveBeenCalledWith(SetupRecordDialogComponent, jasmine.objectContaining({ size: 'lg' }));
    expect((openDialog.calls.mostRecent().args[1].data as RecordDialogData).mode).toBe('create');

    dialogClosed.next({ kind: 'saved', record: {} });
    expect(list).toHaveBeenCalledTimes(2);
  });

  it('opens an existing inactive record when the create dialog asks for it', async () => {
    const { harness, element } = await render();
    element.querySelector<HTMLButtonElement>('[data-testid="setup-create"]')!.click();
    harness.detectChanges();
    dialogClosed.next({ kind: 'open', keyValues: ['XX'] });

    const data = openDialog.calls.mostRecent().args[1].data as RecordDialogData;
    expect(data.mode).toBe('edit');
    expect(data.keyValues).toEqual(['XX']);
  });

  it('opens rows read-only without edit permission', async () => {
    const readOnly = makeSchema({ canEdit: false, canCreate: false, canDelete: false, permission: 'View' });
    TestBed.inject(Router).resetConfig([{ path: 'setup/countries', component: SetupTableComponent, data: { schema: readOnly } }]);
    const { harness, element } = await render();

    expect(element.querySelector('[data-testid="setup-create"]')).toBeNull();
    expect(element.querySelector('[data-testid="row-delete"]')).toBeNull();
    openMenu(harness, element);
    document.querySelector<HTMLButtonElement>('[data-testid="row-open"]')!.click();
    harness.detectChanges();

    expect((openDialog.calls.mostRecent().args[1].data as RecordDialogData).mode).toBe('view');
  });

  it('lets a table screen change its columns and render its own cells', async () => {
    TestBed.inject(Router).resetConfig([{ path: 'setup/countries', component: CustomizedCountriesComponent, data: { schema } }]);
    const { element } = await render();
    const headers = Array.from(element.querySelectorAll('thead th')).map((header) => header.textContent!.trim());

    expect(headers).toEqual(['Country code', 'Country', 'Actions']);
    expect(element.querySelector('tbody tr [data-testid="custom-cell"]')!.textContent!.trim()).toBe('US - United States');
    expect(element.querySelector('[data-sort="countryDesc"]')).toBeNull();
    expect(element.querySelector('[data-sort="countryCd"]')).not.toBeNull();
    expect(list).toHaveBeenCalledOnceWith('countries', jasmine.objectContaining({ page: 1, activeOnly: true }));
  });

  it('shows an error with a retry when the list cannot be loaded', async () => {
    list.and.returnValues(throwError(() => new HttpErrorResponse({ status: 500 })), of(page(ROWS)));
    const { harness, element } = await render();

    expect(element.querySelector('[data-testid="setup-error"]')!.textContent).toContain('The records could not be loaded.');
    element.querySelector<HTMLButtonElement>('[data-testid="setup-error"] button')!.click();
    harness.detectChanges();

    expect(element.querySelector('[data-testid="setup-error"]')).toBeNull();
    expect(element.textContent).toContain('United States');
  });
});
