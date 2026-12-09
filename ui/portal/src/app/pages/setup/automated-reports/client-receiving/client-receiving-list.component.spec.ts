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
import { ClientReceivingListComponent } from './client-receiving-list.component';
import { ClientReceivingApiService } from './client-receiving-api.service';
import { ClientReceivingReportDto } from './client-receiving.models';

const ROW: ClientReceivingReportDto = {
  recordId: 4,
  clientId: 19,
  subclientId: '1,2',
  contractCd: 'ATTS001',
  toEmail: 'ops@acuative.com',
  rptFreq: 'W',
  rptFormat: 'PDF',
  includeRma: 1,
  reportType: 0,
  excelFriendly: 0,
  activeInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'rv',
};

describe('ClientReceivingListComponent', () => {
  let api: jasmine.SpyObj<ClientReceivingApiService>;
  let level: PermissionLevel;

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<ClientReceivingApiService>('ClientReceivingApiService', ['list', 'delete', 'frequencies']);
    api.list.and.returnValue(of({ items: [ROW], page: 1, pageSize: 25, totalCount: 1, totalPages: 1 }));
    api.delete.and.returnValue(of(undefined));
    api.frequencies.and.returnValue(of([{ value: 'W', label: 'Weekly' }]));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/automated-reports/client-receiving', component: ClientReceivingListComponent }]),
        { provide: ClientReceivingApiService, useValue: api },
        { provide: DialogService, useValue: { open: () => ({ closed: new Subject(), close: () => undefined }) } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('shows the sub-clients column and deletes like the legacy screen', async () => {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/automated-reports/client-receiving', ClientReceivingListComponent);
    harness.detectChanges();
    const element = harness.routeNativeElement as HTMLElement;
    expect(Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim())).toContain('Subclient ID');
    expect(element.textContent).toContain('Weekly');
    component.onRowAction('delete', ROW as unknown as Record<string, unknown>);
    expect(api.delete).toHaveBeenCalledWith(4, 'rv');
  });
});
