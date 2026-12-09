import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of, throwError } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { SubWarehousesDialogComponent } from './sub-warehouses-dialog.component';
import { WarehouseFormDialogComponent, WarehouseFormDialogData } from './warehouse-form-dialog.component';
import { WarehousesListComponent } from './warehouses-list.component';
import { WarehousesApiService } from './warehouses-api.service';
import { WarehouseDto } from './warehouses.models';

function row(overrides: Partial<WarehouseDto>): WarehouseDto {
  return {
    whseId: 1,
    whseLocation: 'DALLAS',
    whseDesc: 'MAIN',
    whsePhoneNum: '555',
    whseCountry: 'US',
    activeInd: 'Y',
    testroomInd: 'N',
    depotInd: 'N',
    parentWhseId: null,
    empId: null,
    lastUpdateUserId: 1,
    lastUpdateDt: '2024-12-25T14:05:00',
    rowVersion: 'rv',
    lastUpdateUserName: 'Admin, Sys',
    ...overrides,
  };
}

function page(items: WarehouseDto[]): PagedResult<WarehouseDto> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('WarehousesListComponent', () => {
  let list: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;
  let dialogClosed: Subject<unknown>;

  async function render(url = '/setup/warehouses'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function openMenu(harness: RouterTestingHarness, element: HTMLElement, index = 0): void {
    element.querySelectorAll<HTMLButtonElement>('[data-testid="row-menu"]')[index].click();
    harness.detectChanges();
  }

  function closeMenu(harness: RouterTestingHarness): void {
    document.querySelector<HTMLElement>('.cdk-overlay-backdrop')?.click();
    harness.detectChanges();
  }

  beforeEach(() => {
    level = 'Update';
    list = jasmine.createSpy('list').and.returnValue(
      of(page([row({ whseId: 1, whseDesc: 'MAIN' }), row({ whseId: 2, whseDesc: 'CHILD', parentWhseId: 1, parentWhseDesc: 'MAIN' })])),
    );
    dialogClosed = new Subject();
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: dialogClosed, close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/warehouses', component: WarehousesListComponent }]),
        { provide: WarehousesApiService, useValue: { list } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Setup' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads active warehouses and shows the legacy columns', async () => {
    const { element } = await render();
    expect(list).toHaveBeenCalledWith({ page: 1, pageSize: 25, search: undefined, sortBy: undefined, desc: undefined, activeOnly: true });
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual([
      'Warehouse ID',
      'Warehouse Description',
      'Location',
      'City',
      'State',
      'Country',
      'Phone',
      'Employee',
      'Parent Warehouse',
      'Test Room',
      'Depot',
      'Active',
      'Last Updated By',
      'Last Updated',
      'Actions',
    ]);
    expect(element.textContent).toContain('Warehouses');
    expect(element.textContent).toContain('CHILD');
  });

  it('does not offer sorting on display fields', async () => {
    const { element } = await render();
    expect(element.querySelector('[data-sort="whseDesc"]')).not.toBeNull();
    expect(element.querySelector('[data-sort="employeeName"]')).toBeNull();
    expect(element.querySelector('[data-sort="parentWhseDesc"]')).toBeNull();
    expect(element.querySelector('[data-sort="lastUpdateUserName"]')).toBeNull();
  });

  it('keeps search, sort and the Active only filter in the URL', async () => {
    const { harness } = await render('/setup/warehouses?q=main&sort=-whseDesc&all=1&page=2');
    expect(list).toHaveBeenCalledWith({ page: 2, pageSize: 25, search: 'main', sortBy: 'whseDesc', desc: true, activeOnly: undefined });
    harness.routeDebugElement!.componentInstance.onActiveOnlyChange(true);
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/setup/warehouses?q=main&sort=-whseDesc');
  });

  it('searches after a short pause', async () => {
    const { harness, element } = await render();
    const input = element.querySelector<HTMLInputElement>('[data-testid="warehouses-search"]')!;
    input.value = 'dal';
    input.dispatchEvent(new Event('input'));
    await new Promise((resolve) => setTimeout(resolve, 350));
    await harness.fixture.whenStable();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ search: 'dal', page: 1 }));
  });

  it('adds and edits with the Update permission and reloads after a save', async () => {
    const { harness, element } = await render();
    element.querySelector<HTMLButtonElement>('[data-testid="warehouses-add"]')!.click();
    expect(openDialog).toHaveBeenCalledWith(WarehouseFormDialogComponent, jasmine.objectContaining({ size: 'xl' }));
    expect((openDialog.calls.mostRecent().args[1].data as WarehouseFormDialogData).mode).toBe('create');
    dialogClosed.next({ kind: 'saved' });
    expect(list).toHaveBeenCalledTimes(2);

    openMenu(harness, element);
    expect(document.querySelector('[data-testid="row-open"]')!.textContent).toContain('Edit');
    document.querySelector<HTMLButtonElement>('[data-testid="row-open"]')!.click();
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'edit', whseId: 1 });
  });

  it('hides Add and opens rows read-only without the Update permission', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="warehouses-add"]')).toBeNull();
    openMenu(harness, element);
    expect(document.querySelector('[data-testid="row-open"]')!.textContent).toContain('View');
    document.querySelector<HTMLButtonElement>('[data-testid="row-open"]')!.click();
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'view', whseId: 1 });
  });

  it('enables View Sub Warehouses only for warehouses without parent and employee', async () => {
    const { harness, element } = await render();
    openMenu(harness, element, 0);
    const enabled = document.querySelector<HTMLButtonElement>('[data-testid="row-sub"]')!;
    expect(enabled.disabled).toBeFalse();
    enabled.click();
    expect(openDialog).toHaveBeenCalledWith(SubWarehousesDialogComponent, jasmine.objectContaining({ data: { whseId: 1, whseDesc: 'MAIN' } }));
    closeMenu(harness);

    openDialog.calls.reset();
    openMenu(harness, element, 1);
    const disabled = document.querySelector<HTMLButtonElement>('[data-testid="row-sub"]')!;
    expect(disabled.disabled).toBeTrue();
    harness.routeDebugElement!.componentInstance.onRowAction('sub', row({ whseId: 2, parentWhseId: 1 }));
    expect(openDialog).not.toHaveBeenCalled();
  });

  it('shows an error with a retry', async () => {
    list.and.returnValues(throwError(() => new HttpErrorResponse({ status: 500 })), of(page([row({})])));
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="warehouses-error"]')!.textContent).toContain('The warehouses could not be loaded.');
    element.querySelector<HTMLButtonElement>('[data-testid="warehouses-error"] button')!.click();
    harness.detectChanges();
    expect(element.querySelector('[data-testid="warehouses-error"]')).toBeNull();
  });
});
