import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../../core/services/dialog.service';
import { ToastService } from '../../../../core/services/toast.service';
import { ClientInventoryFormDialogComponent } from './client-inventory-form-dialog.component';
import { ClientInventoryListComponent, DELETE_ROW_MESSAGE } from './client-inventory-list.component';
import { ClientInventoryApiService } from './client-inventory-api.service';
import { ClientInventoryReportDto } from './client-inventory.models';

const ROW: ClientInventoryReportDto = {
  recordId: 3,
  clientId: 19,
  contractCd: 'ATTS001',
  toEmail: 'ops@acuative.com',
  rptFreq: 'D',
  rptFormat: 'XLS',
  includeSubWhse: 0,
  reportType: 0,
  includeField: 1,
  includeVendor: 0,
  includeClientPo: 0,
  onlyShortages: 0,
  excelFriendly: 0,
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'rv',
  clientName: 'AT&T',
};

describe('ClientInventoryListComponent', () => {
  let api: jasmine.SpyObj<ClientInventoryApiService>;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let level: PermissionLevel;

  async function render(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: ClientInventoryListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/automated-reports/client-inventory', ClientInventoryListComponent);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<ClientInventoryApiService>('ClientInventoryApiService', ['list', 'delete', 'frequencies']);
    api.list.and.returnValue(of({ items: [ROW], page: 1, pageSize: 25, totalCount: 1, totalPages: 1 }));
    api.delete.and.returnValue(of(undefined));
    api.frequencies.and.returnValue(of([{ value: 'D', label: 'Daily(Tuesday - Saturday)' }]));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/automated-reports/client-inventory', component: ClientInventoryListComponent }]),
        { provide: ClientInventoryApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('lists every report (active and inactive, like the legacy grid) with the frequency text', async () => {
    const { element } = await render();
    expect(api.list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, activeOnly: undefined }));
    expect(element.textContent).toContain('Daily(Tuesday - Saturday)');
    expect(element.textContent).toContain('ATTS001');
  });

  it('deletes a row after the legacy confirmation, sending its row version', async () => {
    const { component } = await render();
    expect(component.actionsFor().map((a) => a.id)).toEqual(['open', 'delete']);
    component.onRowAction('delete', ROW as unknown as Record<string, unknown>);
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: DELETE_ROW_MESSAGE }));
    expect(api.delete).toHaveBeenCalledWith(3, 'rv');
  });

  it('is read-only with View: no add and no delete', async () => {
    level = 'View';
    const { element, component } = await render();
    expect(element.querySelector('[data-testid="reports-add"]')).toBeNull();
    expect(component.actionsFor().map((a) => a.id)).toEqual(['open']);
    component.onRowAction('delete', ROW as unknown as Record<string, unknown>);
    expect(api.delete).not.toHaveBeenCalled();
    component.onRowAction('open', ROW as unknown as Record<string, unknown>);
    expect(openDialog).toHaveBeenCalledWith(ClientInventoryFormDialogComponent, jasmine.objectContaining({ data: { mode: 'view', recordId: 3 } }));
  });
});
