import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { VendorContactsDialogComponent } from './vendor-contacts-dialog.component';
import { VendorEmployeesDialogComponent } from './vendor-employees-dialog.component';
import { VendorFormDialogComponent } from './vendor-form-dialog.component';
import { VendorsListComponent, vendorIdOf } from './vendors-list.component';
import { VendorsApiService } from './vendors-api.service';
import { VendorDto, VendorOptions } from './vendors.models';

function row(overrides: Partial<VendorDto>): VendorDto {
  return {
    vndrId: 449279,
    vndrName: 'ACME PARTS',
    vndrCountry: 'US',
    vndrPhoneNum: '7242401740',
    activeInd: 'Y',
    termsCd: 'NET 30',
    enteredDt: '2026-09-25T00:00:00',
    vndrTypeCd: 'L',
    vndrTypeDesc: 'LABOR ONLY',
    lastUpdateUserId: 1,
    lastUpdateDt: '2026-09-25T10:00:00',
    rowVersion: 'rv',
    lastUpdateUserName: '1 - Admin, Sys',
    ...overrides,
  };
}

function page(items: VendorDto[]): PagedResult<VendorDto> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('VendorsListComponent', () => {
  let list: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;
  let options: VendorOptions;

  async function render(url = '/setup/vendors'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function component(harness: RouterTestingHarness): VendorsListComponent {
    return harness.routeDebugElement!.componentInstance as VendorsListComponent;
  }

  beforeEach(() => {
    level = 'Update';
    options = { employeePermission: 'Update', contactPermission: 'View' };
    list = jasmine.createSpy('list').and.returnValue(of(page([row({}), row({ vndrId: 2, vndrName: 'PRODUCTS INC', vndrTypeCd: 'P', activeInd: 'N' })])));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/vendors', component: VendorsListComponent }]),
        { provide: VendorsApiService, useValue: { list, options: () => of(options) } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads active vendors with the legacy captions', async () => {
    const { element } = await render();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, pageSize: 25, activeOnly: true, vndrId: undefined }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Vendor Name');
    expect(headers).toContain('Vendor Type');
    expect(element.textContent).toContain('ACME PARTS');
    expect(element.textContent).toContain('LABOR ONLY');
  });

  it('searches by Vendor ID when the text is a number (legacy search by id)', async () => {
    await render('/setup/vendors?q=449279');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ vndrId: 449279, search: undefined }));
    expect(vendorIdOf(' 12 ')).toBe(12);
    expect(vendorIdOf('acme')).toBeUndefined();
  });

  it('offers contacts and employees by sub-form permission, without employees for Product Only', async () => {
    const { harness } = await render();
    const screen = component(harness);
    const labor = screen.actionsFor(row({}) as unknown as Record<string, unknown>).map((a) => a.id);
    const product = screen.actionsFor(row({ vndrTypeCd: 'P' }) as unknown as Record<string, unknown>).map((a) => a.id);
    expect(labor).toEqual(['open', 'contacts', 'employees']);
    expect(product).toEqual(['open', 'contacts']);
  });

  it('hides the popups the user has no sub-form permission for', async () => {
    options = { employeePermission: 'None', contactPermission: 'None' };
    const { harness } = await render();
    expect(component(harness).actionsFor(row({}) as unknown as Record<string, unknown>).map((a) => a.id)).toEqual(['open']);
  });

  it('opens the dialogs', async () => {
    const { harness } = await render();
    const screen = component(harness);
    screen.onRowAction('open', row({}) as unknown as Record<string, unknown>);
    screen.onRowAction('contacts', row({}) as unknown as Record<string, unknown>);
    screen.onRowAction('employees', row({}) as unknown as Record<string, unknown>);
    expect(openDialog.calls.argsFor(0)[0]).toBe(VendorFormDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ mode: 'edit', vndrId: 449279 });
    expect(openDialog.calls.argsFor(1)[0]).toBe(VendorContactsDialogComponent);
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ vndrId: 449279, vndrName: 'ACME PARTS', permission: 'View' });
    expect(openDialog.calls.argsFor(2)[0]).toBe(VendorEmployeesDialogComponent);
  });

  it('shows New Vendor only with Update and opens records read-only otherwise', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="vendors-add"]')).toBeNull();
    component(harness).onRowAction('open', row({}) as unknown as Record<string, unknown>);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'view', vndrId: 449279 });
  });
});
