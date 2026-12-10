import { TestBed } from '@angular/core/testing';
import { convertToParamMap, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { EmployeeCreditCardsDialogComponent } from './employee-credit-cards-dialog.component';
import { EMPLOYEE_ID_MESSAGE } from './employee-form.rules';
import { EmployeeFormDialogComponent } from './employee-form-dialog.component';
import { EmployeeHistoryDialogComponent } from './employee-history-dialog.component';
import { EmployeePhoneNumbersDialogComponent } from './employee-phone-numbers-dialog.component';
import { EmployeeSkillCodesDialogComponent } from './employee-skill-codes-dialog.component';
import { EmployeesListComponent, readEmployeeListState, toEmployeeListQuery, toEmployeeQueryParams } from './employees-list.component';
import { EmployeesApiService } from './employees-api.service';
import { EmployeeListItem } from './employees.models';

function row(overrides: Partial<EmployeeListItem> = {}): EmployeeListItem {
  return {
    employeeId: 7,
    lastName: 'DOE',
    firstName: 'JOHN',
    employeeTypeDescription: 'TECHNICIAN',
    employmentTypeDescription: 'STANDARD TECH',
    officeDescription: 'ACUATIVE CORP (USA)',
    city: 'IRVINE',
    state: 'CA',
    lanId: 'JDOE',
    activeIndicator: 'Y',
    consultantIndicator: 'N',
    hireDate: '2020-01-15T00:00:00',
    ...overrides,
  };
}

function page(items: EmployeeListItem[]): PagedResult<EmployeeListItem> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('EmployeesListComponent', () => {
  let list: jasmine.Spy;
  let resetPassword: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let toasts: jasmine.SpyObj<ToastService>;
  let level: PermissionLevel;

  async function render(url = '/setup/employees'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function component(harness: RouterTestingHarness): EmployeesListComponent {
    return harness.routeDebugElement!.componentInstance as EmployeesListComponent;
  }

  beforeEach(() => {
    level = 'Update';
    list = jasmine.createSpy('list').and.returnValue(of(page([row(), row({ employeeId: 8, lastName: 'SMITH', activeIndicator: 'N' })])));
    resetPassword = jasmine.createSpy('resetPassword').and.returnValue(of({ employeeId: 7, emailAddress: 'jdoe@acuative.com' }));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'error', 'warning', 'info']);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/employees', component: EmployeesListComponent }]),
        { provide: EmployeesApiService, useValue: { list, resetPassword } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: toasts },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads the first page of all employees (like the legacy search) with the legacy captions', async () => {
    const { element } = await render();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, pageSize: 25 }));
    const query = list.calls.mostRecent().args[0];
    expect(query.employeeId).toBeUndefined();
    expect(query.lastName).toBeUndefined();
    expect(query.activeOnly).toBeUndefined();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Employee ID');
    expect(headers).toContain('Employment Type');
    expect(headers).toContain('LAN ID');
    expect(element.textContent).toContain('SMITH');
  });

  it('searches by Employee ID and refuses a text that is not an id (legacy 814)', async () => {
    const { harness } = await render('/setup/employees?q=10212');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 10212 }));
    list.calls.reset();
    await harness.navigateByUrl('/setup/employees?q=abc');
    harness.detectChanges();
    expect(list).not.toHaveBeenCalled();
    expect(component(harness).searchError()).toBe(EMPLOYEE_ID_MESSAGE);
    expect((harness.routeNativeElement as HTMLElement).querySelector('[data-testid="employees-search-error"]')).not.toBeNull();
  });

  it('searches by the start of the last name, first name or LAN ID, active only and sorted on the server', async () => {
    const { harness } = await render('/setup/employees?by=lastName&q=smi&active=1&sort=-hireDate&page=2&size=50');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ lastName: 'smi', activeOnly: true, sortBy: 'hireDate', desc: true, page: 2, pageSize: 50 }));
    await harness.navigateByUrl('/setup/employees?by=firstName&q=jo');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ firstName: 'jo' }));
    await harness.navigateByUrl('/setup/employees?by=lanId&q=jd');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ lanId: 'jd' }));
  });

  it('keeps the list state in the URL', () => {
    const state = readEmployeeListState(convertToParamMap({ by: 'lanId', q: ' jdoe ', sort: 'password', page: '0', size: '7', active: '1' }));
    expect(state).toEqual({ page: 1, pageSize: 25, searchBy: 'lanId', search: 'jdoe', sortBy: null, desc: false, activeOnly: true });
    expect(readEmployeeListState(convertToParamMap({ by: 'unknown', q: '12345678901234' })).searchBy).toBe('employeeId');
    expect(readEmployeeListState(convertToParamMap({ q: '12345678901234' })).search).toBe('1234567890');
    expect(toEmployeeQueryParams({ ...state, sortBy: 'lastName', desc: false })).toEqual({ page: null, size: null, by: 'lanId', q: 'jdoe', sort: 'lastName', active: '1' });
    expect(toEmployeeListQuery({ ...state, searchBy: 'employeeId', search: '0' })).toBeNull();
  });

  it('offers the legacy tabs, View History and, with Update, the temporary password', async () => {
    const { harness } = await render();
    expect(component(harness).actionsFor().map((a) => a.id)).toEqual(['open', 'phones', 'skills', 'cards', 'history', 'password']);
  });

  it('opens the form and the tab popups', async () => {
    const { harness } = await render();
    const screen = component(harness);
    const record = row() as unknown as Record<string, unknown>;
    screen.onRowAction('open', record);
    screen.onRowAction('phones', record);
    screen.onRowAction('skills', record);
    screen.onRowAction('cards', record);
    screen.onRowAction('history', record);
    expect(openDialog.calls.argsFor(0)[0]).toBe(EmployeeFormDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ mode: 'edit', employeeId: 7, canUpdate: true });
    expect(openDialog.calls.argsFor(1)[0]).toBe(EmployeePhoneNumbersDialogComponent);
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ employeeId: 7, name: '7 - DOE, JOHN', canUpdate: true });
    expect(openDialog.calls.argsFor(2)[0]).toBe(EmployeeSkillCodesDialogComponent);
    expect(openDialog.calls.argsFor(3)[0]).toBe(EmployeeCreditCardsDialogComponent);
    expect(openDialog.calls.argsFor(4)[0]).toBe(EmployeeHistoryDialogComponent);
  });

  it('opens a new employee again after it was created, so its tabs can be filled in', async () => {
    openDialog.and.returnValues({ closed: of({ kind: 'created', employeeId: 9001 }), close: () => undefined }, { closed: new Subject(), close: () => undefined });
    const { harness } = await render();
    component(harness).create();
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ mode: 'create', employeeId: undefined, canUpdate: true });
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ mode: 'edit', employeeId: 9001, canUpdate: true });
  });

  it('mails a temporary password after a confirmation', async () => {
    const { harness } = await render();
    component(harness).onRowAction('password', row() as unknown as Record<string, unknown>);
    expect(resetPassword).toHaveBeenCalledWith(7);
    expect(toasts.success).toHaveBeenCalledWith('A temporary password was emailed to jdoe@acuative.com.');
  });

  it('shows New Employee only with Update and opens records read-only otherwise', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="employees-add"]')).toBeNull();
    const screen = component(harness);
    expect(screen.actionsFor().map((a) => a.id)).toEqual(['open', 'phones', 'skills', 'cards', 'history']);
    screen.onRowAction('open', row() as unknown as Record<string, unknown>);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'view', employeeId: 7, canUpdate: false });
    screen.create();
    expect(openDialog).toHaveBeenCalledTimes(1);
  });
});
