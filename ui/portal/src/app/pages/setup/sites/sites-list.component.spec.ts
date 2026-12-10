import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { SiteCommentsDialogComponent } from './site-comments-dialog.component';
import { SiteContactsDialogComponent } from './site-contacts-dialog.component';
import { SiteFormDialogComponent } from './site-form-dialog.component';
import { SiteHistoryDialogComponent } from './site-history-dialog.component';
import { SitesListComponent, readSiteListState, toSiteQueryParams } from './sites-list.component';
import { SitesApiService } from './sites-api.service';
import { SiteOptions, SiteSummaryDto } from './sites.models';
import { convertToParamMap } from '@angular/router';

function row(overrides: Partial<SiteSummaryDto>): SiteSummaryDto {
  return {
    siteId: 645122,
    siteName: 'BURLINGTON STORES',
    siteAddr1: '1 MAIN ST',
    siteCity: 'IRVINE',
    siteState: 'CA',
    siteZip: '926181234',
    siteCountry: 'US',
    countryName: 'UNITED STATES',
    sitePhoneNum: '9495551234',
    storeNum: '1206',
    activeInd: 'Y',
    siteLockedInd: 'N',
    zipMask: '00000-9999',
    phoneMask: '(000) 000-0000',
    ...overrides,
  };
}

function page(items: SiteSummaryDto[]): PagedResult<SiteSummaryDto> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('SitesListComponent', () => {
  let search: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;
  let options: SiteOptions;

  async function render(url = '/setup/sites'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function component(harness: RouterTestingHarness): SitesListComponent {
    return harness.routeDebugElement!.componentInstance as SitesListComponent;
  }

  beforeEach(() => {
    level = 'Update';
    options = { editLockedSitesPermission: 'None' };
    search = jasmine.createSpy('search').and.returnValue(of(page([row({}), row({ siteId: 2, siteName: 'BURL OUTLET', siteLockedInd: 'Y', activeInd: 'N' })])));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/sites', component: SitesListComponent }]),
        {
          provide: SitesApiService,
          useValue: {
            search,
            options: () => of(options),
            clients: () => of([{ clientId: 6388, clientUid: '6388', clientName: '4C FOODS', locationPrefix: '4CF' }]),
            searchCountries: () => of([{ code: 'US', description: 'UNITED STATES' }]),
          },
        },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('starts without a search and never lists the whole site table', async () => {
    const { element } = await render();
    expect(search).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="empty-state"]')!.textContent).toContain('Choose what to search by');
  });

  it('runs the search of the URL with the legacy option and shows the phone and zip in their masks', async () => {
    const { element } = await render('/setup/sites?by=siteName&q=burl');
    expect(search).toHaveBeenCalledWith(jasmine.objectContaining({ searchBy: 'siteName', search: 'BURL', page: 1, pageSize: 25 }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Site Name');
    expect(headers).toContain('Store #');
    expect(headers).toContain('Location Code');
    expect(element.textContent).toContain('(949) 555-1234');
    expect(element.textContent).toContain('92618-1234');
  });

  it('checks the legacy minimum length before it searches', async () => {
    const { harness } = await render();
    const screen = component(harness);
    screen.onSearchByChange('siteName');
    screen.searchText.set('B');
    screen.submit();
    expect(screen.searchMessage()).toBe('Enter at least 2 characters to search by Site Name.');
    expect(search).not.toHaveBeenCalled();
    screen.searchText.set('bu');
    screen.submit();
    await harness.fixture.whenStable();
    expect(search).toHaveBeenCalledWith(jasmine.objectContaining({ searchBy: 'siteName', search: 'BU' }));
  });

  it('keeps digits only in the Site ID and Site Phone # boxes', async () => {
    const { harness } = await render();
    const screen = component(harness);
    const input = document.createElement('input');
    input.value = '64a51';
    screen.onSearchInput({ target: input } as unknown as Event);
    expect(input.value).toBe('6451');
    expect(screen.searchText()).toBe('6451');
  });

  it('opens the site when a search finds exactly one (legacy single match), not when the page reloads', async () => {
    search.and.returnValue(of(page([row({})])));
    const reloaded = await render('/setup/sites?q=645122');
    expect(openDialog).not.toHaveBeenCalled();
    const screen = component(reloaded.harness);
    screen.searchText.set('645122');
    screen.submit();
    await reloaded.harness.fixture.whenStable();
    expect(openDialog.calls.mostRecent().args[0]).toBe(SiteFormDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'edit', siteId: 645122 });
  });

  it('searches at once when an assigned client is picked', async () => {
    const { harness } = await render();
    const screen = component(harness);
    screen.onSearchByChange('assignedClient');
    expect(screen.pickerOptions()).toEqual([{ value: '6388', label: '4C FOODS (6388)' }]);
    screen.onPick('6388');
    await harness.fixture.whenStable();
    expect(search).toHaveBeenCalledWith(jasmine.objectContaining({ searchBy: 'assignedClient', search: '6388' }));
  });

  it('opens a locked site read-only and its contacts read-only unless the user has Edit Locked Sites', async () => {
    const { harness } = await render('/setup/sites?by=siteName&q=BURL');
    const screen = component(harness);
    const open = row({}) as unknown as Record<string, unknown>;
    const locked = row({ siteId: 2, siteLockedInd: 'Y' }) as unknown as Record<string, unknown>;
    expect(screen.actionsFor(open).map((a) => a.label)).toEqual(['Edit', 'Contacts', 'Comments', 'Site History']);
    expect(screen.actionsFor(locked).map((a) => a.label)).toEqual(['View', 'Contacts', 'Comments', 'Site History']);
    screen.onRowAction('open', locked);
    screen.onRowAction('contacts', locked);
    screen.onRowAction('contacts', open);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ mode: 'view', siteId: 2 });
    expect(openDialog.calls.argsFor(1)[0]).toBe(SiteContactsDialogComponent);
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ siteId: 2, siteName: 'BURLINGTON STORES', permission: 'View' });
    expect(openDialog.calls.argsFor(2)[1].data.permission).toBe('Update');
  });

  it('opens the comments of a site (read-only when locked) and its history', async () => {
    const { harness } = await render('/setup/sites?by=siteName&q=BURL');
    const screen = component(harness);
    const open = row({}) as unknown as Record<string, unknown>;
    const locked = row({ siteId: 2, siteLockedInd: 'Y' }) as unknown as Record<string, unknown>;
    openDialog.calls.reset();
    screen.onRowAction('comments', open);
    screen.onRowAction('comments', locked);
    screen.onRowAction('history', locked);
    expect(openDialog.calls.argsFor(0)[0]).toBe(SiteCommentsDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ siteId: 645122, siteName: 'BURLINGTON STORES', permission: 'Update' });
    expect(openDialog.calls.argsFor(1)[1].data.permission).toBe('View');
    expect(openDialog.calls.argsFor(2)[0]).toBe(SiteHistoryDialogComponent);
    expect(openDialog.calls.argsFor(2)[1].data).toEqual({ siteId: 2, siteName: 'BURLINGTON STORES' });
  });

  it('lets Edit Locked Sites open a locked site for editing', async () => {
    options = { editLockedSitesPermission: 'Update' };
    const { harness } = await render('/setup/sites?by=siteName&q=BURL');
    expect(component(harness).actionsFor(row({ siteLockedInd: 'Y' }) as unknown as Record<string, unknown>)[0].label).toBe('Edit');
  });

  it('shows New Site only with Update and opens sites read-only otherwise', async () => {
    level = 'View';
    const { harness, element } = await render('/setup/sites?by=siteName&q=BURL');
    expect(element.querySelector('[data-testid="sites-add"]')).toBeNull();
    component(harness).onRowAction('open', row({}) as unknown as Record<string, unknown>);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'view', siteId: 645122 });
  });

  it('keeps the search, page and sort in the URL', () => {
    const state = readSiteListState(convertToParamMap({ by: 'storeNumber', q: ' 12 ', page: '3', size: '50', sort: '-siteName' }));
    expect(state).toEqual({ searchBy: 'storeNumber', search: '12', page: 3, pageSize: 50, sortBy: 'siteName', desc: true });
    expect(toSiteQueryParams(state)).toEqual({ by: 'storeNumber', q: '12', page: 3, size: 50, sort: '-siteName' });
    expect(readSiteListState(convertToParamMap({ by: 'nope', sort: 'dropTable' }))).toEqual(
      jasmine.objectContaining({ searchBy: 'siteId', sortBy: null, desc: false }),
    );
  });
});
