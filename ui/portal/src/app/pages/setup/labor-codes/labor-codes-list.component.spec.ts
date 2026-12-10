import { TestBed } from '@angular/core/testing';
import { Router, convertToParamMap, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { LaborCodeFormDialogComponent } from './labor-code-form-dialog.component';
import { LaborCodesListComponent, readLaborCodeListState, toLaborCodeQueryParams } from './labor-codes-list.component';
import { LaborCodesApiService } from './labor-codes-api.service';
import { LaborCodeListItem, LaborCodeScreenOptions } from './labor-codes.models';
import { LaborRatesDialogComponent } from './labor-rates-dialog.component';

function row(overrides: Partial<LaborCodeListItem>): LaborCodeListItem {
  return {
    laborCd: 'T-INSTALL-01',
    laborDesc: 'INSTALL A ROUTER',
    laborTypeCd: 'SRV',
    laborTypeDesc: 'SERVICE',
    laborClassCd: 'IN',
    laborClassDesc: 'INSTALLATION',
    taxCdType: 'INSTALL-NO-HDW-SALE',
    listPrice: 150,
    etc: 1.5,
    numOfTrips: 2,
    activeInd: 'Y',
    commonInd: 'N',
    restrictedInd: 'N',
    lastUpdateUserId: 1,
    lastUpdateDt: '2026-09-25T10:00:00',
    lastUpdateUserName: '1 - Admin, Sys',
    ...overrides,
  };
}

function page(items: LaborCodeListItem[]): PagedResult<LaborCodeListItem> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('LaborCodesListComponent', () => {
  let list: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;
  let options: LaborCodeScreenOptions;

  async function render(url = '/setup/labor-codes'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function component(harness: RouterTestingHarness): LaborCodesListComponent {
    return harness.routeDebugElement!.componentInstance as LaborCodesListComponent;
  }

  beforeEach(() => {
    level = 'Update';
    options = { laborRatesPermission: 'Update' };
    list = jasmine.createSpy('list').and.returnValue(of(page([row({}), row({ laborCd: 'T-OLD', laborClassCd: null, laborClassDesc: null, activeInd: 'N' })])));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/labor-codes', component: LaborCodesListComponent }]),
        {
          provide: LaborCodesApiService,
          useValue: { list, options: () => of(options), laborClasses: () => of([{ code: 'IN', description: 'INSTALLATION' }]) },
        },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }, { label: 'Labor' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads every labor code by code with the legacy captions', async () => {
    const { element } = await render();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, pageSize: 25, searchBy: 'code', search: undefined, activeOnly: undefined }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Labor CD');
    expect(headers).toContain('Labor Description');
    expect(headers).toContain('Labor Type');
    expect(headers).toContain('Labor Class');
    expect(headers).toContain('Tax Code');
    expect(headers).toContain('List Price');
    expect(headers).toContain('ETC');
    expect(element.textContent).toContain('T-INSTALL-01');
    expect(element.textContent).toContain('SRV - SERVICE');
    expect(element.textContent).toContain('IN - INSTALLATION');
    expect(element.textContent).toContain('150.00');
  });

  it('searches the first letters of the description with the active filter from the URL', async () => {
    await render('/setup/labor-codes?by=description&q=inst&active=1');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ searchBy: 'description', search: 'inst', laborClassCd: undefined, activeOnly: true }));
  });

  it('lists the codes of one labor class (legacy Labor Class Code search)', async () => {
    const { element } = await render('/setup/labor-codes?by=class&class=IN&q=ignored');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ searchBy: 'class', laborClassCd: 'IN', search: undefined }));
    expect(element.querySelector('[data-testid="labor-codes-search"]')).toBeNull();
    expect(element.querySelector('[data-testid="labor-codes-class"]')).not.toBeNull();
  });

  it('clears the search when the search mode changes (legacy SearchComboChanged)', async () => {
    const { harness } = await render('/setup/labor-codes?q=t-ins&page=3');
    const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    component(harness).onSearchByChange('description');
    expect(navigate).toHaveBeenCalledWith(
      [],
      jasmine.objectContaining({ queryParams: { by: 'description', q: null, class: null, page: null, size: null, sort: null, active: null } }),
    );
  });

  it('opens the add and edit popups with Update', async () => {
    const { harness, element } = await render();
    (element.querySelector('[data-testid="labor-codes-add"]') as HTMLButtonElement).click();
    component(harness).onRowAction('open', row({}) as unknown as Record<string, unknown>);
    expect(openDialog.calls.argsFor(0)[0]).toBe(LaborCodeFormDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual(jasmine.objectContaining({ mode: 'create' }));
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ mode: 'edit', laborCd: 'T-INSTALL-01' });
    expect(component(harness).actionsFor().map((a) => a.label)).toEqual(['Edit']);
  });

  it('hides New Labor Code without Update and opens records read-only', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="labor-codes-add"]')).toBeNull();
    component(harness).onRowAction('open', row({ laborCd: 'T-BFM-2ND/3RD DAY' }) as unknown as Record<string, unknown>);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'view', laborCd: 'T-BFM-2ND/3RD DAY' });
  });

  it('opens the Labor Rates popup with the labor rates sub-form permission', async () => {
    options = { laborRatesPermission: 'View' };
    const { element } = await render();
    (element.querySelector('[data-testid="labor-codes-rates"]') as HTMLButtonElement).click();
    expect(openDialog.calls.mostRecent().args[0]).toBe(LaborRatesDialogComponent);
    expect(openDialog.calls.mostRecent().args[1]).toEqual(jasmine.objectContaining({ data: { permission: 'View' }, disableClose: true }));
  });

  it('hides Labor Rates without the labor rates sub-form permission', async () => {
    options = { laborRatesPermission: 'None' };
    const { element } = await render();
    expect(element.querySelector('[data-testid="labor-codes-rates"]')).toBeNull();
  });

  it('keeps the list state in the URL', () => {
    const state = readLaborCodeListState(convertToParamMap({ by: 'description', q: 'inst', page: '2', size: '50', sort: '-listPrice', active: '1' }));
    expect(state).toEqual({ page: 2, pageSize: 50, searchBy: 'description', search: 'inst', laborClassCd: '', sortBy: 'listPrice', desc: true, activeOnly: true });
    expect(toLaborCodeQueryParams(state)).toEqual({ by: 'description', q: 'inst', class: null, page: 2, size: 50, sort: '-listPrice', active: '1' });
    expect(readLaborCodeListState(convertToParamMap({ by: 'site', sort: 'lastUpdateUserName', q: 'x'.repeat(40) }))).toEqual(
      jasmine.objectContaining({ searchBy: 'code', sortBy: null, search: 'x'.repeat(24) }),
    );
  });
});
