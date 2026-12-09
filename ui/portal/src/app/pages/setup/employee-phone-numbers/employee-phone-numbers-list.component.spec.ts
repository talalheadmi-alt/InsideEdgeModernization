import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeePhoneFormDialogComponent } from './employee-phone-form-dialog.component';
import { EmployeePhoneNumbersApiService } from './employee-phone-numbers-api.service';
import { EmployeePhoneNumbersListComponent } from './employee-phone-numbers-list.component';
import { EmployeePhone, EmployeePhoneEmployee, PagedEmployees } from './employee-phone-numbers.models';

const EMPLOYEE: EmployeePhoneEmployee = {
  employeeId: 7,
  lastName: 'DOE',
  firstName: 'JOHN',
  city: 'DALLAS',
  state: 'TX',
  zip: '75001',
  country: 'US',
  officeCode: 'DAL',
  region: 4,
  consultantIndicator: 'N',
  activeIndicator: 'Y',
  employeeTypes: 'TECHNICIAN',
  phoneMask: '(000) 000-0000',
  usTerritoryIndicator: 'Y',
};

const PHONE: EmployeePhone = {
  phoneId: 11,
  employeeId: 7,
  typeCode: 'WRK',
  typeDescription: 'Work',
  number: '9495551234',
  extension: '12',
  carrierId: 3,
  carrierName: 'VERIZON',
  priority: 1,
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-01-01T08:00:00',
  rowVersion: 'AAAAAAAAB9E=',
};

function page(items: EmployeePhoneEmployee[]): PagedEmployees {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('EmployeePhoneNumbersListComponent', () => {
  let api: jasmine.SpyObj<EmployeePhoneNumbersApiService>;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let level: PermissionLevel;

  async function render(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: EmployeePhoneNumbersListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/employee-phone-numbers', EmployeePhoneNumbersListComponent);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<EmployeePhoneNumbersApiService>('EmployeePhoneNumbersApiService', [
      'employees',
      'searchByLastName',
      'phones',
      'create',
      'update',
      'delete',
      'employeeTypes',
      'regions',
      'phoneTypes',
      'carriers',
    ]);
    api.employees.and.returnValue(of(page([EMPLOYEE])));
    api.searchByLastName.and.returnValue(of([{ employeeId: 7, lastName: 'DOE', firstName: 'JOHN', employeeTypeDescription: 'TECHNICIAN', activeIndicator: 'Y' }]));
    api.phones.and.returnValue(of({ employee: EMPLOYEE, phones: [PHONE, { ...PHONE, phoneId: 12, typeCode: 'CEL', typeDescription: 'Cell', priority: null }] }));
    api.delete.and.returnValue(of(undefined));
    api.employeeTypes.and.returnValue(of([{ code: 'TECH', description: 'TECHNICIAN' }]));
    api.regions.and.returnValue(of([{ region: 4, description: 'DALLAS' }]));
    api.phoneTypes.and.returnValue(of([{ code: 'WRK', description: 'Work' }]));
    api.carriers.and.returnValue(of([{ carrierId: 3, carrierName: 'VERIZON' }]));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/employee-phone-numbers', component: EmployeePhoneNumbersListComponent }]),
        { provide: EmployeePhoneNumbersApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }, { label: 'Employees' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('starts on Employee Id and asks for the id before retrieving', async () => {
    const { harness, element, component } = await render();
    expect(component.mode()).toBe('id');
    element.querySelector<HTMLButtonElement>('[data-testid="retrieve"]')!.click();
    harness.detectChanges();
    expect(api.employees).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="employees-error"]')!.textContent).toContain('Please Enter Employee ID.');
  });

  it('retrieves one employee by id, selects it and shows its phones in the mask of the country', async () => {
    const { harness, element, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7a' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    expect(api.employees).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 7, page: 1, employeeType: undefined, region: undefined, activeOnly: undefined }));
    expect(api.phones).toHaveBeenCalledWith(7);
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(jasmine.arrayContaining(['Emp Id', 'Last Name', 'Zone', 'Consultant', 'Phone Type', 'Phone#', 'Phone Ext', 'Carrier', 'Priority']));
    expect(element.querySelector('[data-testid="selected-employee"]')!.textContent).toContain('DOE, JOHN (7)');
    expect(element.textContent).toContain('(949) 555-1234');
    expect(element.textContent).toContain('VERIZON');
  });

  it('searches all employees by type, zone and active', async () => {
    const { harness, component } = await render();
    component.setMode('all');
    expect(component.activeOnly()).toBeTrue();
    component.setEmployeeType('TECH');
    component.setRegion('4');
    component.retrieve();
    harness.detectChanges();

    expect(api.employees).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: undefined, employeeType: 'TECH', region: 4, activeOnly: true }));
    expect(api.phones).not.toHaveBeenCalled();
    component.onEmployeeAction('open', { employeeId: 7 });
    expect(api.phones).toHaveBeenCalledWith(7);
  });

  it('picking a last name switches to Employee Id and retrieves', async () => {
    const { component } = await render();
    component.setMode('lastName');
    component.pickMatch('7');

    expect(component.mode()).toBe('id');
    expect(component.employeeIdText()).toBe('7');
    expect(api.employees).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 7 }));
  });

  it('adds a phone with the other types in use, edits and deletes after a confirmation', async () => {
    const { harness, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    component.addPhone();
    expect(openDialog).toHaveBeenCalledWith(
      EmployeePhoneFormDialogComponent,
      jasmine.objectContaining({ data: jasmine.objectContaining({ mode: 'create', otherTypeCodes: ['WRK', 'CEL'] }) }),
    );

    component.onPhoneAction('open', { phoneId: 11 });
    expect(openDialog).toHaveBeenCalledWith(
      EmployeePhoneFormDialogComponent,
      jasmine.objectContaining({ data: jasmine.objectContaining({ mode: 'edit', phone: PHONE, otherTypeCodes: ['CEL'] }) }),
    );

    api.phones.calls.reset();
    component.onPhoneAction('delete', { phoneId: 11 });
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: 'Are you sure you want to delete this record.' }));
    expect(api.delete).toHaveBeenCalledWith(7, 11);
    expect(api.phones).toHaveBeenCalledWith(7);
  });

  it('does not delete when the confirmation is declined', async () => {
    confirm.and.returnValue(of(false));
    const { harness, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    component.onPhoneAction('delete', { phoneId: 11 });
    expect(api.delete).not.toHaveBeenCalled();
  });

  it('is read-only with View only', async () => {
    level = 'View';
    const { harness, element, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    expect(element.querySelector('[data-testid="phone-add"]')).toBeNull();
    expect(component.phoneActions().map((a) => a.label)).toEqual(['View']);
    component.addPhone();
    component.onPhoneAction('delete', { phoneId: 11 });
    expect(openDialog).not.toHaveBeenCalled();
    expect(api.delete).not.toHaveBeenCalled();
    component.onPhoneAction('open', { phoneId: 11 });
    expect(openDialog).toHaveBeenCalledWith(EmployeePhoneFormDialogComponent, jasmine.objectContaining({ data: jasmine.objectContaining({ mode: 'view' }) }));
  });
});
