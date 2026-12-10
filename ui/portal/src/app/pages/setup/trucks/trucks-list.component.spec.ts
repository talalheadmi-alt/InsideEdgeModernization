import { TestBed } from '@angular/core/testing';
import { convertToParamMap, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { TruckFormDialogComponent } from './truck-form-dialog.component';
import { TruckHistoryDialogComponent } from './truck-history-dialog.component';
import { TruckMaintenanceDialogComponent } from './truck-maintenance-dialog.component';
import { TrucksApiService } from './trucks-api.service';
import { TrucksListComponent, cleanSearch, readTruckListState, toTruckQueryParams } from './trucks-list.component';
import { SubFormPermission, TruckDto } from './trucks.models';

function truck(overrides: Partial<TruckDto>): TruckDto {
  return {
    truckId: 716,
    assignedTruckNumber: 645,
    vin: '1GTW7AFP9P1137667',
    year: 2023,
    make: 'GMC',
    model: 'SAVANA 2500',
    mileage: 100,
    acIndicator: 'Y',
    activeIndicator: 'Y',
    gpsEnabled: true,
    assignedEmployeeId: 14743,
    assignedEmployeeLastName: 'GROSSMANN',
    assignedEmployeeFirstName: 'NATHAN',
    lastUpdateUserId: 1,
    lastUpdateDate: '2026-07-16T11:17:12',
    rowVersion: 'rv',
    ...overrides,
  };
}

function page(items: TruckDto[]): PagedResult<TruckDto> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('TrucksListComponent', () => {
  let list: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;
  let maintenancePermission: SubFormPermission;

  async function render(url = '/setup/trucks'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function component(harness: RouterTestingHarness): TrucksListComponent {
    return harness.routeDebugElement!.componentInstance as TrucksListComponent;
  }

  const row = (overrides: Partial<TruckDto> = {}): Record<string, unknown> => truck(overrides) as unknown as Record<string, unknown>;

  beforeEach(() => {
    level = 'Update';
    maintenancePermission = 'Update';
    list = jasmine.createSpy('list').and.returnValue(of(page([truck({}), truck({ truckId: 2, assignedTruckNumber: 3, activeIndicator: 'N', assignedEmployeeId: null, assignedEmployeeLastName: null, assignedEmployeeFirstName: null })])));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/trucks', component: TrucksListComponent }]),
        { provide: TrucksApiService, useValue: { list, options: () => of({ maintenancePermission }) } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads the active trucks with the legacy captions and the assigned employee', async () => {
    const { element } = await render();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, pageSize: 25, activeOnly: true, searchBy: undefined, search: undefined }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Assigned Truck Num');
    expect(headers).toContain('VIN');
    expect(headers).toContain('Assigned To');
    expect(headers).toContain('GPS Enabled?');
    expect(element.textContent).toContain('GROSSMANN, NATHAN');
    expect(element.textContent).toContain('1GTW7AFP9P1137667');
  });

  it('searches with the legacy Search By mode of the URL and includes inactive trucks on request', async () => {
    await render('/setup/trucks?by=vin&q=1gtw&all=1');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ searchBy: 'vin', search: '1gtw', activeOnly: undefined }));
  });

  it('defaults to Employee ID and keeps digits only for the numeric modes', () => {
    const state = readTruckListState(convertToParamMap({ by: 'color', q: '12ab3', sort: '-vin', page: '2' }));
    expect(state).toEqual({ page: 2, pageSize: 25, searchBy: 'employeeId', search: '123', sortBy: 'vin', desc: true, includeInactive: false });
    expect(cleanSearch('truckNumber', '1234567')).toBe('12345');
    expect(cleanSearch('employeeLastName', 'O\'NEIL')).toBe('O\'NEIL');
    expect(toTruckQueryParams({ ...state, searchBy: 'vin', page: 1 })).toEqual({ page: null, size: null, by: 'vin', q: '123', sort: '-vin', all: null });
  });

  it('clears the search text when the Search By mode changes', async () => {
    const { harness } = await render('/setup/trucks?q=14743');
    const screen = component(harness);
    screen.onSearchByChange('vin');
    await harness.fixture.whenStable();
    expect(screen.state().searchBy).toBe('vin');
    expect(screen.state().search).toBe('');
  });

  it('offers Truck Maintenance by its sub-form permission and History always', async () => {
    const { harness } = await render();
    expect(component(harness).actionsFor(row()).map((a) => a.id)).toEqual(['open', 'maintenance', 'history']);
  });

  it('hides Truck Maintenance without the sub-form permission', async () => {
    maintenancePermission = 'None';
    const { harness } = await render();
    expect(component(harness).actionsFor(row()).map((a) => a.id)).toEqual(['open', 'history']);
  });

  it('opens the dialogs with the truck and the sub-form permission', async () => {
    const { harness } = await render();
    const screen = component(harness);
    screen.onRowAction('open', row());
    screen.onRowAction('maintenance', row());
    screen.onRowAction('history', row());
    expect(openDialog.calls.argsFor(0)[0]).toBe(TruckFormDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ mode: 'edit', truckId: 716, maintenancePermission: 'Update' });
    expect(openDialog.calls.argsFor(1)[0]).toBe(TruckMaintenanceDialogComponent);
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ truckId: 716, truckNumber: 645, permission: 'Update' });
    expect(openDialog.calls.argsFor(2)[0]).toBe(TruckHistoryDialogComponent);
    expect(openDialog.calls.argsFor(2)[1].data).toEqual({ truckId: 716, truckNumber: 645 });
  });

  it('shows New Truck only with Update and opens trucks read-only otherwise', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="trucks-add"]')).toBeNull();
    component(harness).onRowAction('open', row());
    expect(openDialog.calls.mostRecent().args[1].data.mode).toBe('view');
  });

  it('creates a truck with Update', async () => {
    const { element } = await render();
    (element.querySelector('[data-testid="trucks-add"]') as HTMLButtonElement).click();
    expect(openDialog.calls.mostRecent().args[0]).toBe(TruckFormDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data.mode).toBe('create');
  });
});
