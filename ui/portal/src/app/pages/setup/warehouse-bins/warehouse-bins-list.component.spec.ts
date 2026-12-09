import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { WarehouseBinFormDialogComponent, WarehouseBinFormDialogData } from './warehouse-bin-form-dialog.component';
import { WarehouseBinsApiService } from './warehouse-bins-api.service';
import { ALL, WarehouseBinsListComponent } from './warehouse-bins-list.component';
import { WhseBinDto } from './warehouse-bins.models';

const ROW: WhseBinDto = {
  whseId: 4,
  rack: 'A',
  upright: 2,
  shelf: 'C',
  comments: 'Top shelf',
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'rv',
  lastUpdateUserName: 'Admin, Sys',
};

describe('WarehouseBinsListComponent', () => {
  let list: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;
  let dialogClosed: Subject<unknown>;

  async function render(url = '/setup/warehouse-bins'): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: WarehouseBinsListComponent }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component: harness.routeDebugElement!.componentInstance };
  }

  beforeEach(() => {
    level = 'Update';
    list = jasmine.createSpy('list').and.returnValue(of({ items: [ROW], page: 1, pageSize: 25, totalCount: 1, totalPages: 1 }));
    dialogClosed = new Subject();
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: dialogClosed, close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/warehouse-bins', component: WarehouseBinsListComponent }]),
        {
          provide: WarehouseBinsApiService,
          useValue: { list, warehouses: () => of([{ whseId: 4, whseDesc: 'MAIN' }]), racks: () => of(['A', 'B']) },
        },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Setup' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads active bins sorted by warehouse and shows the legacy columns', async () => {
    const { element, component } = await render();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, sortBy: 'whseId', activeOnly: true, whseId: undefined, rack: undefined }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['Warehouse Id', 'Rack', 'Upright', 'Shelf', 'Comments', 'Active', 'Last Updated By', 'Last Updated', 'Actions']);
    expect(element.textContent).toContain('Warehouse Bin Locations');
    expect(component.warehouseOptions()).toEqual([
      { value: ALL, label: 'All warehouses' },
      { value: '4', label: '4 - MAIN' },
    ]);
    expect(element.querySelector('[data-sort="lastUpdateUserName"]')).toBeNull();
  });

  it('filters by warehouse and rack through the URL', async () => {
    const { harness, component } = await render();
    component.onWarehouseChange('4');
    await harness.fixture.whenStable();
    component.onRackChange('A');
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/setup/warehouse-bins?whse=4&rack=A');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ whseId: 4, rack: 'A', page: 1 }));
    component.onWarehouseChange(ALL);
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/setup/warehouse-bins?rack=A');
  });

  it('adds and edits with the Update permission and reloads after a save', async () => {
    const { harness, element } = await render();
    element.querySelector<HTMLButtonElement>('[data-testid="bins-add"]')!.click();
    expect(openDialog).toHaveBeenCalledWith(WarehouseBinFormDialogComponent, jasmine.objectContaining({ size: 'lg' }));
    expect((openDialog.calls.mostRecent().args[1].data as WarehouseBinFormDialogData).mode).toBe('create');
    dialogClosed.next({ kind: 'saved' });
    expect(list).toHaveBeenCalledTimes(2);

    element.querySelector<HTMLButtonElement>('[data-testid="row-menu"]')!.click();
    harness.detectChanges();
    expect(document.querySelector('[data-testid="row-delete"]')).toBeNull();
    document.querySelector<HTMLButtonElement>('[data-testid="row-open"]')!.click();
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'edit', key: { whseId: 4, rack: 'A', upright: 2, shelf: 'C' } });
  });

  it('hides Add and opens rows read-only without the Update permission', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="bins-add"]')).toBeNull();
    element.querySelector<HTMLButtonElement>('[data-testid="row-menu"]')!.click();
    harness.detectChanges();
    document.querySelector<HTMLButtonElement>('[data-testid="row-open"]')!.click();
    expect((openDialog.calls.mostRecent().args[1].data as WarehouseBinFormDialogData).mode).toBe('view');
  });
});
