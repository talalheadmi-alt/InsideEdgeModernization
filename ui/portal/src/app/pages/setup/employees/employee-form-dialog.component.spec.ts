import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Observable, Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EMAIL_LIST_MESSAGE, REASON_COMMENTS_MESSAGE, todayValue } from './employee-form.rules';
import { EmployeeFormDialogComponent, EmployeeFormDialogData } from './employee-form-dialog.component';
import { EmployeeHistoryDialogComponent } from './employee-history-dialog.component';
import { EmployeePhoneNumbersDialogComponent } from './employee-phone-numbers-dialog.component';
import { EmployeeSameNameDialogComponent } from './employee-same-name-dialog.component';
import { EmployeesApiService } from './employees-api.service';
import { EmployeeCountryLookup, EmployeeCreated, EmployeeDto, EmployeeOptions, EmployeeTypeLookup, EmploymentTypeLookup } from './employees.models';

const TYPES: EmployeeTypeLookup[] = [
  { code: 'ACC', description: 'ACCOUNTING', zoneRequiredIndicator: 'N', dispatchZoneRequiredIndicator: 'N' },
  { code: 'TECH', description: 'TECHNICIAN', zoneRequiredIndicator: 'Y', dispatchZoneRequiredIndicator: 'Y' },
];

const EMPLOYMENT: EmploymentTypeLookup[] = [
  { code: 'CFT', description: 'CONSULTANT FULL-TIME', consultantIndicator: 'Y', employmentTypeIndicator: 'OFFICE', payrollEmailIndicator: 'N' },
  { code: 'FD', description: 'FIELD DEPOT', consultantIndicator: 'Y', employmentTypeIndicator: 'TECH  ', payrollEmailIndicator: 'N' },
  { code: 'FT', description: 'STANDARD TECH', consultantIndicator: 'N', employmentTypeIndicator: 'TECH  ', payrollEmailIndicator: 'N' },
  { code: 'FT2', description: 'TIER II TECH', consultantIndicator: 'Y', employmentTypeIndicator: 'TECH  ', payrollEmailIndicator: 'Y' },
  { code: 'RFT', description: 'REGULAR FULL-TIME', consultantIndicator: 'N', employmentTypeIndicator: 'OFFICE', payrollEmailIndicator: 'N' },
];

const COUNTRIES: EmployeeCountryLookup[] = [
  { countryCode: 'GB', countryName: 'United Kingdom', zipMask: 'CCCCCCCCC', phoneMask: '9999999999999999999', stateReqInd: 'N' },
  { countryCode: 'US', countryName: 'United States', zipMask: '00000-9999', phoneMask: '(000) 000-0000', stateReqInd: 'Y' },
];

const RECORD: EmployeeDto = {
  employeeId: 7,
  lastName: 'DOE',
  firstName: 'JOHN',
  employeeTypeCode: 'TECH',
  employeeTypeDescription: 'TECHNICIAN',
  employmentTypeCode: 'FT',
  employmentTypeDescription: 'STANDARD TECH',
  officeCode: 'FS',
  region: 10,
  dispatchZone: 1,
  reportsTo: 100,
  reportsToName: 'BOSS, BIG',
  address1: '1 MAIN ST',
  city: 'IRVINE',
  state: 'CA',
  zip: '926181234',
  country: 'US',
  email: 'jdoe@acuative.com',
  lanId: 'JDOE',
  hireDate: '2020-01-15T00:00:00',
  termDate: null,
  activeIndicator: 'Y',
  consultantIndicator: 'N',
  shipToHoldIndicator: 'Y',
  arsValidIndicator: 'Y',
  gpsSourceCode: 'MD',
  gpsSourceDescription: 'Mobile Device',
  truckId: null,
  assignedTruckNumber: null,
  warehouseId: 600,
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-01-01T10:00:00',
  lastUpdateUserName: '1 - ADMIN, SYS',
  rowVersion: 'AAAAAAAACRE=',
};

const CREATED: EmployeeCreated = {
  employee: { ...RECORD, employeeId: 9001, lastName: 'DOE', firstName: 'JANE' },
  warehouseId: 700,
  passwordEmailedTo: 'jane@acuative.com',
  passwordNotice: null,
};

function problem(status: number, error: Record<string, unknown>): Observable<never> {
  return throwError(() => new HttpErrorResponse({ status, error }));
}

describe('EmployeeFormDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeFormDialogComponent>;
  let component: EmployeeFormDialogComponent;
  let api: jasmine.SpyObj<EmployeesApiService>;
  let close: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let toasts: jasmine.SpyObj<ToastService>;
  let options: EmployeeOptions;

  function render(data: EmployeeFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [EmployeeFormDialogComponent],
      providers: [
        { provide: EmployeesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(EmployeeFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  /** The required fields of a new accountant. */
  function fillAccountant(): void {
    component.form.patchValue({ lastName: ' doe ', firstName: 'jane' });
    component.setSelect('employeeTypeCode', 'ACC');
    component.setSelect('employmentTypeCode', 'RFT');
    component.setSelect('officeCode', 'FS');
  }

  beforeEach(() => {
    options = { addressPermission: 'Update' };
    api = jasmine.createSpyObj<EmployeesApiService>('EmployeesApiService', [
      'get',
      'create',
      'update',
      'resetPassword',
      'options',
      'employeeTypes',
      'employmentTypes',
      'titles',
      'departments',
      'offices',
      'regions',
      'dispatchZones',
      'gpsSources',
      'reasonCodes',
      'reportsTo',
      'countries',
      'states',
    ]);
    api.employeeTypes.and.returnValue(of(TYPES));
    api.employmentTypes.and.returnValue(of(EMPLOYMENT));
    api.titles.and.returnValue(of([{ code: 'ENG', description: 'ENGINEER' }]));
    api.departments.and.returnValue(of([{ code: 'IT', description: 'INFORMATION TECHNOLOGY' }]));
    api.offices.and.returnValue(of([{ code: 'FS', description: 'ACUATIVE CORP (USA)' }]));
    api.regions.and.returnValue(of([{ region: 10, description: 'CENTRAL' }]));
    api.dispatchZones.and.returnValue(of([{ dispatchZone: 1, description: 'DISPATCH ZONE 1' }]));
    api.gpsSources.and.returnValue(
      of([
        { code: 'N', description: 'None' },
        { code: 'MD', description: 'Mobile Device' },
        { code: 'V', description: 'Vehicle' },
      ]),
    );
    api.reasonCodes.and.returnValue(
      of([
        { code: 'JR', description: 'JOB ROLE CHANGE', commentsRequiredIndicator: 'N' },
        { code: 'TERM', description: 'TERMINATION', commentsRequiredIndicator: 'Y' },
      ]),
    );
    api.reportsTo.and.returnValue(of([{ employeeId: 100, name: 'BOSS, BIG' }]));
    api.countries.and.returnValue(of(COUNTRIES));
    api.states.and.returnValue(of([{ stateCode: 'CA', stateName: 'California', country: 'US' }]));
    api.options.and.callFake(() => of(options));
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(CREATED));
    api.update.and.returnValue(of(RECORD));
    api.resetPassword.and.returnValue(of({ employeeId: 7, emailAddress: 'jdoe@acuative.com' }));
    close = jasmine.createSpy('close');
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'info', 'warning', 'error']);
  });

  it('starts a new employee in the US, active, hired today, with GPS None and no tabs (legacy AddEmployee)', () => {
    const element = render({ mode: 'create', canUpdate: true });
    const controls = component.form.controls;
    expect(controls.country.value).toBe('US');
    expect(controls.activeIndicator.value).toBe('Y');
    expect(controls.consultantIndicator.value).toBe('N');
    expect(controls.hireDate.value).toBe(todayValue());
    expect(controls.termDate.disabled).toBeTrue();
    expect(controls.gpsSourceCode.value).toBe('N');
    expect(controls.shipToHoldIndicator.enabled).toBeTrue();
    expect(api.states).toHaveBeenCalledWith('US');
    expect(api.get).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="employee-tabs"]')).toBeNull();
  });

  it('requires the legacy mandatory fields, the Hire Date too for a new employee', () => {
    render({ mode: 'create', canUpdate: true });
    component.form.controls.hireDate.setValue(null);
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('lastName', 'Last Name')).toBe('Last Name is required.');
    expect(component.errorOf('firstName', 'First Name')).toBe('First Name is required.');
    expect(component.errorOf('employeeTypeCode', 'Employee Type')).toBe('Employee Type is required.');
    expect(component.errorOf('employmentTypeCode', 'Employment Type')).toBe('Employment Type is required.');
    expect(component.errorOf('officeCode', 'Office')).toBe('Office is required.');
    expect(component.errorOf('hireDate', 'Hire Date')).toBe('Hire Date is required.');
    expect(component.formError()).toBe('Check the highlighted fields.');
  });

  it('offers the employment types of the employee type and the Consultant setting and clears one that no longer fits', () => {
    render({ mode: 'create', canUpdate: true });
    expect(component.employmentOptions()).toEqual([]);
    component.setSelect('employeeTypeCode', 'TECH');
    expect(component.employmentOptions().map((o) => o.value)).toEqual(['FT']);
    component.setSelect('employmentTypeCode', 'FT');
    component.form.controls.consultantIndicator.setValue('Y');
    expect(component.employmentOptions().map((o) => o.value)).toEqual(['FD', 'FT2']);
    expect(component.form.controls.employmentTypeCode.value).toBe('');
    component.setSelect('employeeTypeCode', 'ACC');
    expect(component.employmentOptions().map((o) => o.value)).toEqual(['CFT']);
  });

  it('requires Region and Dispatch Zone when the employee type says so', () => {
    render({ mode: 'create', canUpdate: true });
    fillAccountant();
    expect(component.regionRequired()).toBeFalse();
    component.setSelect('employeeTypeCode', 'TECH');
    component.setSelect('employmentTypeCode', 'FT');
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('region', 'Region')).toBe('Region is required.');
    expect(component.errorOf('dispatchZone', 'Dispatch Zone')).toBe('Dispatch Zone is required.');
    component.setSelect('region', '10');
    component.setSelect('dispatchZone', '1');
    component.save();
    expect(api.create).toHaveBeenCalledWith(jasmine.objectContaining({ employeeTypeCode: 'TECH', region: 10, dispatchZone: 1 }));
  });

  it('shows and checks the Payroll Email only for an employment type with payroll e-mail', () => {
    const element = render({ mode: 'create', canUpdate: true });
    fillAccountant();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="employee-payroll-email"]')).toBeNull();
    component.setSelect('employeeTypeCode', 'TECH');
    component.form.controls.consultantIndicator.setValue('Y');
    component.setSelect('employmentTypeCode', 'FT2');
    fixture.detectChanges();
    expect(component.payrollEmailShown()).toBeTrue();
    expect(element.querySelector('[data-testid="employee-payroll-email"]')).not.toBeNull();
    component.form.controls.payrollEmail.setValue('pay@acuative.com, bad');
    component.form.controls.payrollEmail.markAsTouched();
    expect(component.errorOf('payrollEmail', 'Payroll Email')).toBe(EMAIL_LIST_MESSAGE);
  });

  it('upper-cases the text, drops the zip separators and the NONE choices, and creates the employee', () => {
    render({ mode: 'create', canUpdate: true });
    fillAccountant();
    component.form.patchValue({
      company: 'acme',
      address1: '1 main st',
      city: 'irvine',
      zip: '92618-1234',
      email: ' jane@acuative.com ',
      lanId: 'jdoe2',
      payrollId: 'ab-12',
    });
    component.save();
    expect(api.create).toHaveBeenCalledWith(
      jasmine.objectContaining({
        lastName: 'DOE',
        firstName: 'JANE',
        employeeTypeCode: 'ACC',
        employmentTypeCode: 'RFT',
        officeCode: 'FS',
        company: 'ACME',
        address1: '1 MAIN ST',
        city: 'IRVINE',
        zip: '926181234',
        country: 'US',
        state: null,
        titleCode: null,
        departmentId: null,
        region: null,
        dispatchZone: null,
        reportsTo: null,
        email: 'jane@acuative.com',
        lanId: 'JDOE2',
        payrollId: 'ab12',
        activeIndicator: 'Y',
        consultantIndicator: 'N',
        gpsSourceCode: 'N',
        termDate: null,
        shipToHoldIndicator: 'N',
        allowSameName: false,
      }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'created', employeeId: 9001 });
    expect(toasts.success).toHaveBeenCalledWith('Employee 9001 was saved. Warehouse 700 was created for this employee.');
    expect(toasts.info).toHaveBeenCalledWith('A temporary password was emailed to jane@acuative.com.');
  });

  it('checks the LAN ID characters, the e-mail list and the zip mask of the country', () => {
    render({ mode: 'create', canUpdate: true });
    component.form.patchValue({ lanId: 'acuative\\jdoe', email: 'a@b.com,not-an-address', zip: '9261', lastName: 'DOE <JR>' });
    component.form.markAllAsTouched();
    expect(component.errorOf('lanId', 'LAN ID')).toContain('The LAN ID can contain');
    expect(component.errorOf('email', 'Email Address')).toBe(EMAIL_LIST_MESSAGE);
    expect(component.errorOf('zip', 'Zip')).toBe('Enter a valid zip code. The format for this country is 00000-9999.');
    expect(component.errorOf('lastName', 'Last Name')).toBe('Do not use the characters < or >.');
    component.setCountry('GB');
    component.form.controls.zip.setValue('SW1A 1AA');
    expect(component.errorOf('zip', 'Zip')).toBeNull();
  });

  it('asks about a second employee with the same name and saves it once confirmed (legacy 10006)', () => {
    api.create.and.returnValues(problem(409, { code: 'employee.same_name', detail: 'An employee named JANE DOE already exists.' }), of(CREATED));
    openDialog.and.returnValue({ closed: of({ action: 'save' }), close: () => undefined });
    render({ mode: 'create', canUpdate: true });
    fillAccountant();
    component.save();
    expect(openDialog.calls.mostRecent().args[0]).toBe(EmployeeSameNameDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ lastName: 'DOE', firstName: 'JANE', message: 'An employee named JANE DOE already exists.' });
    expect(api.create).toHaveBeenCalledTimes(2);
    expect(api.create.calls.mostRecent().args[0].allowSameName).toBeTrue();
    expect(close).toHaveBeenCalledWith({ kind: 'created', employeeId: 9001 });
  });

  it('opens the existing employee instead when the user picks it (legacy 10007)', () => {
    api.create.and.returnValue(problem(409, { code: 'employee.same_name', detail: 'exists' }));
    openDialog.and.returnValue({ closed: of({ action: 'open', employeeId: 55 }), close: () => undefined });
    render({ mode: 'create', canUpdate: true });
    fillAccountant();
    component.save();
    expect(api.create).toHaveBeenCalledTimes(1);
    expect(close).toHaveBeenCalledWith({ kind: 'open', employeeId: 55 });
  });

  it('shows a stored employee with the zip in the shape of the mask and its tabs', () => {
    const element = render({ mode: 'edit', employeeId: 7, canUpdate: true });
    expect(api.get).toHaveBeenCalledWith(7);
    const controls = component.form.controls;
    expect(controls.lastName.value).toBe('DOE');
    expect(controls.zip.value).toBe('92618-1234');
    expect(controls.region.value).toBe('10');
    expect(controls.reportsTo.value).toBe(100);
    expect(controls.shipToHoldIndicator.disabled).toBeTrue();
    expect(controls.termDate.disabled).toBeTrue();
    expect(controls.reasonCode.disabled).toBeTrue();
    expect(component.title()).toBe('Edit Employee 7 - DOE, JOHN');
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="employee-reason"]')).toBeNull();
    (element.querySelector('[data-testid="employee-open-phones"]') as HTMLButtonElement).click();
    expect(openDialog.calls.mostRecent().args[0]).toBe(EmployeePhoneNumbersDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ employeeId: 7, name: '7 - DOE, JOHN', canUpdate: true });
    (element.querySelector('[data-testid="employee-open-history"]') as HTMLButtonElement).click();
    expect(openDialog.calls.mostRecent().args[0]).toBe(EmployeeHistoryDialogComponent);
  });

  it('needs a reason code when a tracked field changes and sends it with the row version', () => {
    const element = render({ mode: 'edit', employeeId: 7, canUpdate: true });
    component.form.controls.hireDate.setValue('2020-02-01T00:00:00');
    fixture.detectChanges();
    expect(component.trackedChanges()).toEqual(['Hire Date']);
    expect(element.querySelector('[data-testid="employee-reason"]')).not.toBeNull();
    component.save();
    expect(api.update).not.toHaveBeenCalled();
    expect(component.errorOf('reasonCode', 'Reason Code')).toBe('Select a Reason Code: Hire Date changed.');
    component.setSelect('reasonCode', 'JR');
    component.save();
    expect(api.update).toHaveBeenCalledWith(
      7,
      jasmine.objectContaining({ hireDate: '2020-02-01T00:00:00', reasonCode: 'JR', reasonComments: null, rowVersion: RECORD.rowVersion }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'saved', employee: RECORD });
  });

  it('requires reason comments when the reason code says so', () => {
    render({ mode: 'edit', employeeId: 7, canUpdate: true });
    component.form.controls.activeIndicator.setValue('N');
    component.setSelect('reasonCode', 'TERM');
    component.save();
    expect(api.update).not.toHaveBeenCalled();
    expect(component.errorOf('reasonComments', 'Reason Comments')).toBe(REASON_COMMENTS_MESSAGE);
    component.form.controls.reasonComments.setValue('Left the company');
    component.save();
    expect(api.update).toHaveBeenCalledWith(7, jasmine.objectContaining({ activeIndicator: 'N', reasonCode: 'TERM', reasonComments: 'Left the company' }));
  });

  it('sets the Term Date to today when Active? is unchecked and clears it when checked again', () => {
    render({ mode: 'edit', employeeId: 7, canUpdate: true });
    const controls = component.form.controls;
    controls.activeIndicator.setValue('N');
    expect(controls.termDate.enabled).toBeTrue();
    expect(controls.termDate.value).toBe(todayValue());
    expect(component.trackedChanges()).toEqual(['Term Date', 'Active']);
    controls.activeIndicator.setValue('Y');
    expect(controls.termDate.disabled).toBeTrue();
    expect(controls.termDate.value).toBeNull();
    expect(component.trackedChanges()).toEqual([]);
    expect(controls.reasonCode.disabled).toBeTrue();
  });

  it('sends no reason when no tracked field changed', () => {
    render({ mode: 'edit', employeeId: 7, canUpdate: true });
    component.form.controls.comments.setValue('new comment');
    component.save();
    expect(api.update).toHaveBeenCalledWith(7, jasmine.objectContaining({ comments: 'new comment', reasonCode: null, reasonComments: null }));
  });

  it('keeps the address read-only without Update on the field permission empAddressControl', () => {
    options = { addressPermission: 'View' };
    const element = render({ mode: 'edit', employeeId: 7, canUpdate: true });
    const controls = component.form.controls;
    expect(controls.country.disabled).toBeTrue();
    expect(controls.state.disabled).toBeTrue();
    expect(controls.city.disabled).toBeTrue();
    expect(controls.zip.disabled).toBeTrue();
    expect(controls.address1.enabled).toBeTrue();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="employee-address-locked"]')).not.toBeNull();
    component.save();
    expect(api.update).toHaveBeenCalledWith(7, jasmine.objectContaining({ city: 'IRVINE', state: 'CA', zip: '926181234', country: 'US' }));
  });

  it('offers the Vehicle GPS source only to an employee with an assigned truck', () => {
    render({ mode: 'edit', employeeId: 7, canUpdate: true });
    expect(component.gpsOptions().map((o) => o.value)).toEqual(['N', 'MD']);
    component.record.set({ ...RECORD, truckId: 5, assignedTruckNumber: 12 });
    expect(component.gpsOptions().map((o) => o.value)).toEqual(['N', 'MD', 'V']);
  });

  it('resets the GPS source to None when the employee type changes', () => {
    render({ mode: 'edit', employeeId: 7, canUpdate: true });
    expect(component.form.controls.gpsSourceCode.value).toBe('MD');
    component.setSelect('employeeTypeCode', 'ACC');
    expect(component.form.controls.gpsSourceCode.value).toBe('N');
    expect(component.form.controls.employmentTypeCode.value).toBe('');
  });

  it('reports a concurrency conflict and puts server messages on the fields', () => {
    api.update.and.returnValues(
      problem(409, { code: 'record.concurrency_conflict' }),
      problem(400, { code: 'validation.failed', errors: { lanId: ['LAN ID JDOE is already used by the active employee 55 - SMITH, JOHN.'] } }),
    );
    render({ mode: 'edit', employeeId: 7, canUpdate: true });
    component.save();
    expect(component.conflict()).toBeTrue();
    component.save();
    expect(component.errorOf('lanId', 'LAN ID')).toBe('LAN ID JDOE is already used by the active employee 55 - SMITH, JOHN.');
    expect(close).not.toHaveBeenCalled();
  });

  it('mails a temporary password after a confirmation', () => {
    const element = render({ mode: 'edit', employeeId: 7, canUpdate: true });
    fixture.detectChanges();
    (element.querySelector('[data-testid="employee-reset-password"]') as HTMLButtonElement).click();
    expect(api.resetPassword).toHaveBeenCalledWith(7);
    expect(toasts.success).toHaveBeenCalledWith('A temporary password was emailed to jdoe@acuative.com.');
  });

  it('is read-only without Update', () => {
    const element = render({ mode: 'view', employeeId: 7, canUpdate: false });
    expect(component.readOnly).toBeTrue();
    expect(component.form.disabled).toBeTrue();
    expect(api.reasonCodes).not.toHaveBeenCalled();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="employee-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="employee-reset-password"]')).toBeNull();
    expect(element.querySelector('[data-testid="employee-updated-by"]')!.textContent).toContain('1 - ADMIN, SYS');
    component.save();
    expect(api.update).not.toHaveBeenCalled();
  });

  it('closes with "missing" when the employee no longer exists', () => {
    api.get.and.returnValue(problem(404, { code: 'record.not_found' }));
    render({ mode: 'edit', employeeId: 404, canUpdate: true });
    expect(close).toHaveBeenCalledWith({ kind: 'missing' });
  });
});
