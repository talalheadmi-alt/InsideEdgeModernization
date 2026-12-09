import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { ManufacturerFormDialogComponent } from './manufacturer-form-dialog.component';
import { ManufacturersListComponent, manufacturerIdOf } from './manufacturers-list.component';
import { ManufacturersApiService } from './manufacturers-api.service';
import { ManufacturerDto } from './manufacturers.models';

function row(overrides: Partial<ManufacturerDto>): ManufacturerDto {
  return {
    manufId: 801,
    manufName: 'TECNOWARE',
    manufShortName: 'TECNOW',
    manufPhoneNum: '6789189904',
    manufCountry: 'IT',
    glManufCd: '00',
    activeInd: 'Y',
    allowCodeoffInd: 'Y',
    lastUpdateUserId: 1,
    lastUpdateDt: '2024-12-25T14:05:00',
    rowVersion: 'rv',
    lastUpdateUserName: '1 - Admin, Sys',
    ...overrides,
  };
}

function page(items: ManufacturerDto[]): PagedResult<ManufacturerDto> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('ManufacturersListComponent', () => {
  let list: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;

  async function render(url = '/setup/manufacturers'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  beforeEach(() => {
    level = 'Update';
    list = jasmine.createSpy('list').and.returnValue(of(page([row({}), row({ manufId: 2, manufName: 'OLD', activeInd: 'N' })])));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/manufacturers', component: ManufacturersListComponent }]),
        { provide: ManufacturersApiService, useValue: { list } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads active manufacturers with the legacy captions', async () => {
    const { element } = await render();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, pageSize: 25, activeOnly: true, manufId: undefined }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Manuf Long Name');
    expect(headers).toContain('GL Manuf Code');
    expect(element.textContent).toContain('TECNOWARE');
  });

  it('searches by Manuf ID when the text is a number (legacy search by id)', async () => {
    await render('/setup/manufacturers?q=801');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ manufId: 801, search: undefined }));
    expect(manufacturerIdOf(' 12 ')).toBe(12);
    expect(manufacturerIdOf('3M')).toBeUndefined();
  });

  it('offers New and Edit with Update', async () => {
    const { harness, element } = await render();
    element.querySelector<HTMLButtonElement>('[data-testid="manufacturers-add"]')!.click();
    expect(openDialog).toHaveBeenCalledWith(ManufacturerFormDialogComponent, jasmine.objectContaining({ data: { mode: 'create', manufId: undefined } }));
    harness.routeDebugElement!.componentInstance.onRowAction('open', { manufId: 801 });
    expect(openDialog).toHaveBeenCalledWith(ManufacturerFormDialogComponent, jasmine.objectContaining({ data: { mode: 'edit', manufId: 801 } }));
  });

  it('is read-only with View only and has no delete action', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="manufacturers-add"]')).toBeNull();
    const component = harness.routeDebugElement!.componentInstance as ManufacturersListComponent;
    expect(component.actionsFor().map((a) => a.label)).toEqual(['View']);
    component.onRowAction('open', { manufId: 801 });
    expect(openDialog).toHaveBeenCalledWith(ManufacturerFormDialogComponent, jasmine.objectContaining({ data: { mode: 'view', manufId: 801 } }));
  });
});
