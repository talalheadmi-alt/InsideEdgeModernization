import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeeSalesQuotaApiService } from './employee-sales-quota-api.service';
import { EmployeeSalesQuotaFormDialogComponent } from './employee-sales-quota-form-dialog.component';
import { EmployeeSalesQuotaListComponent } from './employee-sales-quota-list.component';
import { EmployeeSalesQuotaPercentageDialogComponent } from './employee-sales-quota-percentage-dialog.component';
import { EmployeeSalesQuota, SalesQuotaEmployee } from './employee-sales-quota.models';
import { COMM_NOT_PAID_CONFIRM_MESSAGE, DISCARD_CHANGES_MESSAGE, INVALID_EMPLOYEE_ID_MESSAGE, INVALID_EMPLOYEE_NAME_MESSAGE } from './employee-sales-quota.rules';

const EMPLOYEE: SalesQuotaEmployee = {
  employeeId: 7,
  lastName: 'DOE',
  firstName: 'JOHN',
  employeeTypeDescription: 'SALES',
  activeIndicator: 'Y',
  commissionPayableIndicator: 'A',
  lastUpdateUserId: 11005,
  lastUpdateUserName: 'SMITH, ANN',
  lastUpdateDate: '2026-03-04T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
};

function screenOf(overrides: Partial<SalesQuotaEmployee> = {}, withPercentages = true): EmployeeSalesQuota {
  return {
    employee: { ...EMPLOYEE, ...overrides },
    quotas: [{ effectiveDate: '2026-01-01T00:00:00', quotaAmount: 1000000, lastUpdateUserId: 1, lastUpdateDate: '2026-01-02T00:00:00', rowVersion: 'AAAAAAAAAAE=' }],
    percentages: withPercentages
      ? [
          { minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 400, effectiveDate: '2026-01-01T00:00:00', lastUpdateUserId: 1, lastUpdateDate: '', rowVersion: 'AAAAAAAAAAI=' },
          { minimumPercentage: 50.01, maximumPercentage: 100, dollarsPerPercentagePoint: 1000, effectiveDate: '2026-01-01T00:00:00', lastUpdateUserId: 1, lastUpdateDate: '', rowVersion: 'AAAAAAAAAAM=' },
        ]
      : [],
    currentMonthStart: '2026-12-01T00:00:00',
  };
}

describe('EmployeeSalesQuotaListComponent', () => {
  let fixture: ComponentFixture<EmployeeSalesQuotaListComponent>;
  let component: EmployeeSalesQuotaListComponent;
  let api: jasmine.SpyObj<EmployeeSalesQuotaApiService>;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let toasts: jasmine.SpyObj<ToastService>;
  let level: PermissionLevel;
  let dialogResult: unknown;

  function render(): HTMLElement {
    TestBed.configureTestingModule({
      imports: [EmployeeSalesQuotaListComponent],
      providers: [
        provideRouter([]),
        { provide: EmployeeSalesQuotaApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: toasts },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }, { label: 'Employees' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
    fixture = TestBed.createComponent(EmployeeSalesQuotaListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function loadEmployee(): HTMLElement {
    const element = render();
    component.onIdInput({ target: { value: '7a' } } as unknown as Event);
    component.find();
    fixture.detectChanges();
    return element;
  }

  function text(element: HTMLElement, testId: string): string {
    return element.querySelector(`[data-testid="${testId}"]`)?.textContent?.trim() ?? '';
  }

  beforeEach(() => {
    level = 'Update';
    dialogResult = undefined;
    api = jasmine.createSpyObj<EmployeeSalesQuotaApiService>('EmployeeSalesQuotaApiService', ['searchByLastName', 'get', 'save', 'defaultPercentages']);
    api.get.and.returnValue(of(screenOf()));
    api.save.and.callFake(() => of(screenOf()));
    api.searchByLastName.and.returnValue(of([{ employeeId: 7, lastName: 'DOE', firstName: 'JOHN', employeeTypeDescription: 'SALES', activeIndicator: 'Y' }]));
    api.defaultPercentages.and.returnValue(
      of([
        { minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 400, effectiveDate: '2026-12-01T00:00:00' },
        { minimumPercentage: 50.01, maximumPercentage: 100, dollarsPerPercentagePoint: 1000, effectiveDate: '2026-12-01T00:00:00' },
      ]),
    );
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: of(dialogResult), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'warning', 'error', 'info']);
  });

  it('asks for a valid Employee ID before loading (legacy 230)', () => {
    const element = render();
    component.find();
    fixture.detectChanges();

    expect(api.get).not.toHaveBeenCalled();
    expect(text(element, 'search-error')).toContain(INVALID_EMPLOYEE_ID_MESSAGE);
  });

  it('loads the employee with its type, commission payable choice, last update and both grids', () => {
    const element = loadEmployee();

    expect(api.get).toHaveBeenCalledWith(7);
    expect(text(element, 'employee-last-name-value')).toBe('DOE');
    expect(text(element, 'employee-first-name-value')).toBe('JOHN');
    expect(text(element, 'employee-type-value')).toBe('SALES');
    expect(text(element, 'last-updated-by')).toBe('11005 - SMITH, ANN');
    expect(text(element, 'last-updated-date')).toBe('03/04/2026 02:05 PM');
    expect(element.querySelector<HTMLInputElement>('[data-testid="commission-on-account"]')!.checked).toBeTrue();
    expect(element.querySelector('[data-testid="commission-on-total-account"]')).toBeNull();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(jasmine.arrayContaining(['Effective Date', 'Quota Amount', 'Min Percentage Value', 'Max Percentage Value', '$ Per % Point']));
    expect(text(element, 'quota-table')).toContain('01/01/2026');
    expect(text(element, 'quota-table')).toContain('$1,000,000.00');
    expect(text(element, 'percentage-table')).toContain('50.01');
    expect(component.dirty()).toBeFalse();
  });

  it('shows the message of the API for an unknown employee', () => {
    api.get.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', detail: 'Please enter a valid Employee ID.', errors: { employeeId: ['Please enter a valid Employee ID.'] } } })),
    );
    const element = loadEmployee();

    expect(component.employee()).toBeNull();
    expect(text(element, 'search-error')).toContain('Please enter a valid Employee ID.');
  });

  it('looks up last names from the third letter and loads a picked employee in Employee ID mode', fakeAsync(() => {
    render();
    component.setMode('name');
    component.onNameInput({ target: { value: 'do' } } as unknown as Event);
    tick(300);
    expect(api.searchByLastName).not.toHaveBeenCalled();

    component.onNameInput({ target: { value: 'doe' } } as unknown as Event);
    tick(300);
    expect(api.searchByLastName).toHaveBeenCalledWith('doe');
    expect(component.matchOptions()[0].label).toBe('DOE, JOHN (7) - SALES');

    component.pickMatch('7');
    expect(component.mode()).toBe('id');
    expect(api.get).toHaveBeenCalledWith(7);
  }));

  it('says when no last name matches (legacy 232)', fakeAsync(() => {
    api.searchByLastName.and.returnValue(of([]));
    render();
    component.setMode('name');
    component.onNameInput({ target: { value: 'zzz' } } as unknown as Event);
    tick(300);

    expect(component.searchError()).toBe(INVALID_EMPLOYEE_NAME_MESSAGE);
  }));

  it('adds a quota row on the current month, then on the month after the latest row, and removes an unsaved row', () => {
    loadEmployee();

    dialogResult = { effectiveDate: '2026-12-01T00:00:00', quotaAmount: 5 };
    component.addQuota();
    expect(openDialog).toHaveBeenCalledWith(
      EmployeeSalesQuotaFormDialogComponent,
      jasmine.objectContaining({
        data: jasmine.objectContaining({ mode: 'create', values: { effectiveDate: '2026-12-01T00:00:00', quotaAmount: null }, otherDates: ['2026-01-01T00:00:00'] }),
      }),
    );
    expect(component.quotaRows().length).toBe(2);
    expect(component.dirty()).toBeTrue();

    dialogResult = undefined;
    component.addQuota();
    expect(openDialog.calls.mostRecent().args[1].data.values.effectiveDate).toBe('2027-01-01T00:00:00');

    const [saved, added] = component.quotaTableRows();
    expect(component.quotaActions(saved).map((item) => item.id)).toEqual(['edit']);
    expect(component.quotaActions(added).map((item) => item.id)).toEqual(['edit', 'delete']);
    component.onQuotaAction('delete', saved);
    expect(component.quotaRows().length).toBe(2);
    component.onQuotaAction('delete', added);
    expect(component.quotaRows().length).toBe(1);
    expect(component.dirty()).toBeFalse();
  });

  it('edits a quota row and saves the indicator and every row with the row versions that were read', () => {
    loadEmployee();
    dialogResult = { effectiveDate: '2026-02-01T00:00:00', quotaAmount: 1250000 };
    component.onQuotaAction('edit', component.quotaTableRows()[0]);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual(
      jasmine.objectContaining({ mode: 'edit', values: { effectiveDate: '2026-01-01T00:00:00', quotaAmount: 1000000 }, otherDates: [] }),
    );

    component.save();

    expect(api.save).toHaveBeenCalledWith(7, {
      commissionPayableIndicator: 'A',
      employeeRowVersion: 'AAAAAAAAB9E=',
      quotas: [{ originalEffectiveDate: '2026-01-01T00:00:00', rowVersion: 'AAAAAAAAAAE=', effectiveDate: '2026-02-01T00:00:00', quotaAmount: 1250000 }],
      percentages: [
        {
          original: { minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 400 },
          rowVersion: 'AAAAAAAAAAI=',
          minimumPercentage: 0,
          maximumPercentage: 50,
          dollarsPerPercentagePoint: 400,
          effectiveDate: '2026-01-01T00:00:00',
        },
        {
          original: { minimumPercentage: 50.01, maximumPercentage: 100, dollarsPerPercentagePoint: 1000 },
          rowVersion: 'AAAAAAAAAAM=',
          minimumPercentage: 50.01,
          maximumPercentage: 100,
          dollarsPerPercentagePoint: 1000,
          effectiveDate: '2026-01-01T00:00:00',
        },
      ],
    });
    expect(toasts.success).toHaveBeenCalledWith('Record saved successfully.');
    expect(component.dirty()).toBeFalse();
  });

  it('copies the default percentages once, only while the employee has none', () => {
    api.get.and.returnValue(of(screenOf({}, false)));
    loadEmployee();
    expect(component.canAddPercentages()).toBeTrue();

    component.addPercentages();

    expect(api.defaultPercentages).toHaveBeenCalled();
    expect(component.percentageRows().map((row) => row.saved)).toEqual([null, null]);
    expect(component.percentageRows()[0].effectiveDate).toBe('2026-12-01T00:00:00');
    expect(component.canAddPercentages()).toBeFalse();
  });

  it('copies a changed percentage Effective Date to every row', () => {
    loadEmployee();
    dialogResult = { minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 450, effectiveDate: '2026-02-01T00:00:00' };

    component.onPercentageAction('edit', component.percentageTableRows()[0]);

    expect(openDialog).toHaveBeenCalledWith(
      EmployeeSalesQuotaPercentageDialogComponent,
      jasmine.objectContaining({ data: jasmine.objectContaining({ rowCount: 2, otherKeys: [jasmine.objectContaining({ minimumPercentage: 50.01 })] }) }),
    );
    expect(component.percentageRows().map((row) => row.effectiveDate)).toEqual(['2026-02-01T00:00:00', '2026-02-01T00:00:00']);
    expect(component.percentageRows()[0].dollarsPerPercentagePoint).toBe(450);
  });

  it('asks before Comm not Paid discards the grid changes (legacy 1036)', () => {
    loadEmployee();
    dialogResult = { effectiveDate: '2026-12-01T00:00:00', quotaAmount: 5 };
    component.addQuota();

    confirm.and.returnValue(of(false));
    component.setIndicator('N');
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: COMM_NOT_PAID_CONFIRM_MESSAGE }));
    expect(component.indicator()).toBe('A');
    expect(component.quotaRows().length).toBe(2);

    confirm.and.returnValue(of(true));
    component.setIndicator('N');
    expect(component.indicator()).toBe('N');
    expect(component.quotaRows().length).toBe(1);
    expect(component.gridsEditable()).toBeFalse();
    expect(component.quotaActions(component.quotaTableRows()[0])).toEqual([]);
    expect(component.dirty()).toBeTrue();
  });

  it('switches to Comm not Paid without a question when the grids have no changes', () => {
    const element = loadEmployee();
    component.setIndicator('N');
    fixture.detectChanges();

    expect(confirm).not.toHaveBeenCalled();
    expect(component.indicator()).toBe('N');
    const add = element.querySelector<HTMLButtonElement>('[data-testid="quota-add"]')!;
    expect(add.disabled || add.getAttribute('aria-disabled') === 'true').toBeTrue();
    expect(element.querySelector('[data-testid="not-paid-note"]')).not.toBeNull();
  });

  it('shows a conflict with a Reload button when another user changed the setup', () => {
    const element = loadEmployee();
    api.save.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict', detail: 'Changed.' } })));
    component.setIndicator('N');
    component.save();
    fixture.detectChanges();

    expect(element.querySelector('[data-testid="save-conflict"]')).not.toBeNull();
    api.get.calls.reset();
    component.reload();
    expect(api.get).toHaveBeenCalledWith(7);
  });

  it('lists the messages of a rejected save', () => {
    const element = loadEmployee();
    api.save.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { 'quotas[0].EffectiveDate': ['Row 1: another quota row already has the Effective Date 01/01/2026.'] } },
          }),
      ),
    );
    component.setIndicator('N');
    component.save();
    fixture.detectChanges();

    expect(text(element, 'save-errors')).toContain('Row 1: another quota row already has the Effective Date 01/01/2026.');
  });

  it('is read-only with View only', () => {
    level = 'View';
    const element = loadEmployee();

    expect(element.querySelector('[data-testid="save"]')).toBeNull();
    expect(element.querySelector('[data-testid="quota-add"]')).toBeNull();
    expect(element.querySelector<HTMLFieldSetElement>('fieldset')!.disabled).toBeTrue();
    expect(component.quotaActions(component.quotaTableRows()[0])).toEqual([]);
    expect(component.percentageActions()).toEqual([]);
    component.setIndicator('N');
    component.addQuota();
    expect(component.indicator()).toBe('A');
    expect(openDialog).not.toHaveBeenCalled();
  });

  it('is read-only for an inactive employee', () => {
    api.get.and.returnValue(of(screenOf({ activeIndicator: 'N' })));
    const element = loadEmployee();

    expect(component.indicatorEditable()).toBeFalse();
    expect(component.gridsEditable()).toBeFalse();
    expect(element.querySelector('[data-testid="inactive-note"]')).not.toBeNull();
  });

  it('shows Comm on Total Account only for an employee that has it', () => {
    api.get.and.returnValue(of(screenOf({ commissionPayableIndicator: 'T' })));
    const element = loadEmployee();

    expect(element.querySelector<HTMLInputElement>('[data-testid="commission-on-total-account"]')!.checked).toBeTrue();
  });

  it('asks before Reset discards unsaved changes, then clears the screen', () => {
    loadEmployee();
    component.setIndicator('N');

    confirm.and.returnValue(of(false));
    component.reset();
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: DISCARD_CHANGES_MESSAGE }));
    expect(component.employee()).not.toBeNull();

    confirm.and.returnValue(of(true));
    component.reset();
    expect(component.employee()).toBeNull();
    expect(component.idText()).toBe('');
  });
});
