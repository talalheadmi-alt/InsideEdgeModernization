import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of, throwError } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { EmployeeLoginActivityApiService } from './employee-login-activity-api.service';
import { DEFAULT_DAYS, EmployeeLoginActivityListComponent, defaultRange, isoDay } from './employee-login-activity-list.component';
import { LoginActivityEmployee, LoginActivityRow, PagedLoginActivity } from './employee-login-activity.models';
import { ResetPasswordDialogComponent } from './reset-password-dialog.component';

const ROW: LoginActivityRow = {
  activityId: 1,
  employeeId: 7,
  employeeName: 'DOE, JOHN',
  activityDate: '2026-12-09T08:30:00',
  ipAddress: '10.0.0.15',
  activity: 'Failed Login',
  activityError: 'Invalid Employee ID and Password',
  lastUpdateUserName: 'DOE, JOHN',
  lastUpdateUserId: 7,
  lastUpdateDate: '2026-12-09T08:30:00',
};

const EMPLOYEE: LoginActivityEmployee = {
  employeeId: 7,
  employeeName: 'DOE, JOHN',
  emailAddress: 'jdoe@acuative.com',
  activeIndicator: 'Y',
  lastUpdateDate: '2026-01-01T08:00:00',
  lastUpdateUserId: 1,
};

function page(items: LoginActivityRow[]): PagedLoginActivity {
  return { items, page: 1, pageSize: 50, totalCount: items.length, totalPages: 1 };
}

describe('EmployeeLoginActivityListComponent', () => {
  let api: jasmine.SpyObj<EmployeeLoginActivityApiService>;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;

  async function render(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: EmployeeLoginActivityListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/employee-login-activity', EmployeeLoginActivityListComponent);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<EmployeeLoginActivityApiService>('EmployeeLoginActivityApiService', ['search', 'searchEmployees', 'employee', 'resetPassword', 'activityTypes']);
    api.search.and.returnValue(of(page([ROW])));
    api.searchEmployees.and.returnValue(of([{ employeeId: 7, lastName: 'DOE', firstName: 'JOHN', employeeTypeDescription: 'TECHNICIAN', activeIndicator: 'Y' }]));
    api.employee.and.returnValue(of(EMPLOYEE));
    api.activityTypes.and.returnValue(
      of([
        { code: 'ALL', description: 'All' },
        { code: 'FL', description: 'Failed Login' },
      ]),
    );
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/employee-login-activity', component: EmployeeLoginActivityListComponent }]),
        { provide: EmployeeLoginActivityApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }, { label: 'System' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('defaults to the last 30 days and all employees', async () => {
    const { component } = await render();
    const range = defaultRange(new Date(2026, 11, 31));
    expect(range).toEqual({ start: '2026-12-02', end: '2026-12-31' });
    expect(isoDay(new Date(2026, 0, 5))).toBe('2026-01-05');
    expect(DEFAULT_DAYS).toBe(30);
    expect(component.employeeMode()).toBe('all');
    expect(component.activityType()).toBe('ALL');
    expect(component.startDate()).toBe(defaultRange().start);
  });

  it('searches with the legacy columns and the rows returned', async () => {
    const { harness, element, component } = await render();
    component.retrieve();
    harness.detectChanges();

    expect(api.search).toHaveBeenCalledWith(
      jasmine.objectContaining({ page: 1, pageSize: 50, employeeId: undefined, activityType: 'ALL', startDate: defaultRange().start, endDate: defaultRange().end }),
    );
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['Employee Name', 'Emp ID', 'Activity Date', 'IP Address', 'Activity', 'Activity Error', 'Last Updated Username', 'Last Updated UserId', 'Last Updated Date']);
    expect(element.querySelector('[data-testid="rows-returned"]')!.textContent).toContain('Rows returned: 1');
    expect(element.textContent).toContain('Invalid Employee ID and Password');
  });

  it('needs an employee id for the id and last name searches', async () => {
    const { harness, element, component } = await render();
    component.setEmployeeMode('id');
    component.retrieve();
    harness.detectChanges();
    expect(api.search).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="activity-error"]')!.textContent).toContain('Please enter a valid Employee Id.');

    component.pickMatch('7');
    component.setActivityType('FL');
    component.retrieve();
    expect(api.search).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 7, activityType: 'FL' }));
  });

  it('checks the dates like the legacy screen before calling the API', async () => {
    const { component } = await render();
    component.startDate.set('');
    component.retrieve();
    expect(component.error()).toBe('Invalid Start Date');

    component.startDate.set('2026-05-01');
    component.endDate.set('');
    component.retrieve();
    expect(component.error()).toBe('Invalid End Date');

    component.startDate.set('2026-05-02');
    component.endDate.set('2026-05-01');
    component.retrieve();
    expect(component.error()).toBe('Start Date cannot be greater than End Date.');
    expect(api.search).not.toHaveBeenCalled();
  });

  it('shows the message of the server when the range is too long', async () => {
    api.search.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { startDate: ['Choose an employee or a date range of at most 366 days.'] } } })),
    );
    const { component } = await render();
    component.retrieve();
    expect(component.error()).toBe('Choose an employee or a date range of at most 366 days.');
  });

  it('pages on the server', async () => {
    const { component } = await render();
    component.retrieve();
    component.onPageChange(3);
    expect(api.search).toHaveBeenCalledWith(jasmine.objectContaining({ page: 3 }));
    component.onPageSizeChange(100);
    expect(api.search).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, pageSize: 100 }));
  });

  it('resets a password only after finding the employee and confirming in the dialog', async () => {
    const { harness, element, component } = await render();
    component.setScreenMode('reset');
    expect(component.employeeModeOptions().map((o) => o.value)).toEqual(['id', 'lastName']);
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    expect(api.employee).toHaveBeenCalledWith(7);
    expect(api.search).not.toHaveBeenCalled();
    expect(element.textContent).toContain('jdoe@acuative.com');
    expect(api.resetPassword).not.toHaveBeenCalled();

    element.querySelector<HTMLButtonElement>('[data-testid="reset-password"]')!.click();
    expect(openDialog).toHaveBeenCalledWith(ResetPasswordDialogComponent, jasmine.objectContaining({ data: { employee: EMPLOYEE } }));
    expect(api.resetPassword).not.toHaveBeenCalled();
  });

  it('has no Reset Password mode without Update', async () => {
    level = 'View';
    const { harness, element, component } = await render();
    expect(element.querySelector('[data-testid="mode-reset"]')).toBeNull();
    component.setScreenMode('reset');
    expect(component.screenMode()).toBe('search');
    component.resetPassword();
    harness.detectChanges();
    expect(openDialog).not.toHaveBeenCalled();
  });
});
