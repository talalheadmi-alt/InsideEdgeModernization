import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { ClientSiteLookupsApiService } from './client-site-lookups-api.service';
import { ClientSiteLookupsListComponent, UNSAVED_CHANGES_MESSAGE } from './client-site-lookups-list.component';
import { ClientSiteLookupsDto } from './client-site-lookups.models';
import { SiteLookupAddDialogComponent } from './site-lookup-add-dialog.component';

const DATA: ClientSiteLookupsDto = {
  clientId: 19,
  clientUid: '19-ATTS106',
  clientName: 'AT&T',
  statuses: [{ code: 'N', description: 'NORMAL', defaultInd: 'Y' }],
  availableStatuses: [{ code: 'CR', description: 'CRITICAL', defaultInd: 'N' }],
  types: [],
  availableTypes: [{ code: 'T1', description: 'TIER 1', defaultInd: 'N' }],
};

describe('ClientSiteLookupsListComponent', () => {
  let api: jasmine.SpyObj<ClientSiteLookupsApiService>;
  let confirm: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;

  async function render(): Promise<{ component: ClientSiteLookupsListComponent; element: HTMLElement; harness: RouterTestingHarness }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/client-site-lookups', ClientSiteLookupsListComponent);
    harness.detectChanges();
    return { component, element: harness.routeNativeElement as HTMLElement, harness };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<ClientSiteLookupsApiService>('ClientSiteLookupsApiService', ['clients', 'get', 'save']);
    api.clients.and.returnValue(of([{ clientId: 19, clientUid: '19-ATTS106', clientName: 'AT&T' }, { clientId: 20, clientUid: '20-X', clientName: 'OTHER' }]));
    api.get.and.returnValue(of(DATA));
    api.save.and.returnValue(of(DATA));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(false));
    openDialog = jasmine.createSpy('open').and.returnValue({ closed: of(['CR']) });
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/client-site-lookups', component: ClientSiteLookupsListComponent }]),
        { provide: ClientSiteLookupsApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads the lookups of the picked Cherwell client', async () => {
    const { component, element, harness } = await render();
    component.selectClient('19-ATTS106');
    harness.detectChanges();
    expect(api.get).toHaveBeenCalledWith(19, '19-ATTS106');
    expect(element.querySelector('[data-testid="assigned-N"]')).not.toBeNull();
    expect(element.querySelector('[data-testid="client-uid"]')!.textContent).toContain('19-ATTS106');
  });

  it('adds codes from the picker and saves only the changed list', async () => {
    const { component } = await render();
    component.selectClient('19-ATTS106');
    component.add();
    expect(openDialog).toHaveBeenCalledWith(SiteLookupAddDialogComponent, jasmine.objectContaining({ data: { label: 'Site Status', available: DATA.availableStatuses } }));
    expect(component.current()!.assigned.map((c) => c.code)).toEqual(['N', 'CR']);
    component.setDefault('CR');
    component.save();
    expect(api.save).toHaveBeenCalledWith(19, '19-ATTS106', { statuses: { codes: ['N', 'CR'], defaultCode: 'CR' }, types: null });
  });

  it('needs a default when the list has codes (legacy DEFAULT_REQUIRED)', async () => {
    const { component } = await render();
    component.selectClient('19-ATTS106');
    component.tab.set('types');
    component.addCodes('types', ['T1']);
    component.save();
    expect(api.save).not.toHaveBeenCalled();
    expect(component.error()).toBe('Select a default Site Type.');
  });

  it('asks before switching client with unsaved changes', async () => {
    const { component } = await render();
    component.selectClient('19-ATTS106');
    component.remove('N');
    component.selectClient('20-X');
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: UNSAVED_CHANGES_MESSAGE }));
    expect(component.selectedUid()).toBe('19-ATTS106');
  });

  it('is read-only without Update', async () => {
    level = 'View';
    const { component, element, harness } = await render();
    component.selectClient('19-ATTS106');
    harness.detectChanges();
    expect(element.querySelector('[data-testid="lookups-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="add-codes"]')).toBeNull();
    component.remove('N');
    expect(component.current()!.assigned.length).toBe(1);
  });
});
