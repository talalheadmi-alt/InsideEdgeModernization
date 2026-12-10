import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of, throwError } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { UnassignedZipCodesDialogComponent } from './unassigned-zip-codes-dialog.component';
import { ZipCodeAssignmentApiService } from './zip-code-assignment-api.service';
import { ZipCodeAssignmentListComponent } from './zip-code-assignment-list.component';
import { AssignedZipCode, Paged, TechnicianOption, ZipCodeCandidate } from './zip-code-assignment.models';

const DOE: TechnicianOption = { employeeId: 7, employeeName: 'DOE, JOHN', state: 'TX', zone: 2 };
const SMITH: TechnicianOption = { employeeId: 9, employeeName: 'SMITH, ANN', state: 'OK', zone: 2 };

function paged<T>(items: T[], totalCount = items.length): Paged<T> {
  return { items, page: 1, pageSize: 50, totalCount, totalPages: Math.ceil(totalCount / 50) };
}

function assignedZip(zip: string): AssignedZipCode {
  return { zip, state: 'TX', fips: '48113', county: 'DALLAS', areaCode: '214', zone: 2, lastUpdateUserId: 1, lastUpdateDate: '2026-01-01T00:00:00', rowVersion: 'AAAAAAAAB9E=' };
}

const CANDIDATES: ZipCodeCandidate[] = [
  { zip: '75001', state: 'TX', fips: '48113', county: 'DALLAS', areaCode: '972', zone: 4, employeeId: 9, employeeName: 'SMITH,ANN' },
  { zip: '75002', state: 'TX', fips: '48085', county: 'COLLIN', areaCode: '972', zone: null, employeeId: null, employeeName: null },
];

describe('ZipCodeAssignmentListComponent', () => {
  let api: jasmine.SpyObj<ZipCodeAssignmentApiService>;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let toasts: jasmine.SpyObj<ToastService>;
  let level: PermissionLevel;

  async function render(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: ZipCodeAssignmentListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/zip-code-assignment', ZipCodeAssignmentListComponent);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component };
  }

  function headers(element: HTMLElement): string[] {
    return Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<ZipCodeAssignmentApiService>('ZipCodeAssignmentApiService', [
      'options',
      'states',
      'areaCodes',
      'counties',
      'cities',
      'technicians',
      'technician',
      'assigned',
      'search',
      'assign',
      'reassign',
      'erase',
      'unassigned',
      'assignUnassigned',
    ]);
    api.options.and.returnValue(of({ unassignedZipCodePermission: 'Update' }));
    api.states.and.callFake((country) =>
      of(country === 'US' ? [{ stateCode: 'TX', stateName: 'TEXAS', country: 'US' }, { stateCode: 'OK', stateName: 'OKLAHOMA', country: 'US' }] : [{ stateCode: 'ON', stateName: 'ONTARIO', country: 'CA' }]),
    );
    api.areaCodes.and.returnValue(of(['214', '972']));
    api.counties.and.returnValue(of(['COLLIN', 'DALLAS']));
    api.cities.and.returnValue(of(['DALLAS']));
    api.technicians.and.returnValue(of([DOE, SMITH]));
    api.assigned.and.returnValue(of(paged([assignedZip('75201'), assignedZip('75202')])));
    api.search.and.returnValue(of(paged(CANDIDATES, 120)));
    api.assign.and.returnValue(of({ added: 1, moved: 1, removed: 0 }));
    api.reassign.and.returnValue(of({ added: 0, moved: 2, removed: 0 }));
    api.erase.and.returnValue(of({ added: 0, moved: 0, removed: 2 }));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'warning', 'error']);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/zip-code-assignment', component: ZipCodeAssignmentListComponent }]),
        { provide: ZipCodeAssignmentApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: toasts },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }, { label: 'Field Technicians' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('starts with USA, its states, and the zip codes of the technician in the legacy USA columns', async () => {
    const { harness, element, component } = await render();
    expect(api.states).toHaveBeenCalledWith('US');
    expect(element.querySelector('[data-testid="pick-technician"]')).not.toBeNull();

    component.onTechnician(DOE);
    harness.detectChanges();

    expect(api.assigned).toHaveBeenCalledWith(7, 'US', jasmine.objectContaining({ page: 1, pageSize: 50 }));
    expect(headers(element)).toEqual(['Zip Code', 'Zone', 'County', 'State', 'Area Code', 'Fips']);
    expect(element.querySelector('[data-testid="assigned-total"]')!.textContent).toContain('Zip codes of DOE, JOHN in USA: 2');
  });

  it('a new country starts over with its states and the Canadian options and columns', async () => {
    const { harness, element, component } = await render();
    component.onTechnician(DOE);
    component.setCountry('CA');
    harness.detectChanges();

    expect(component.technician()).toBeNull();
    expect(api.states).toHaveBeenCalledWith('CA');
    expect(component.states().map((s) => s.stateCode)).toEqual(['ON']);
    expect(component.assignOptions().map((o) => o.label)).toEqual(['By Province', 'By Area Code', 'By Municipality', 'By ZipCode Block']);

    component.onTechnician(DOE);
    harness.detectChanges();
    expect(api.assigned).toHaveBeenCalledWith(7, 'CA', jasmine.objectContaining({ page: 1 }));
    expect(headers(element)).toEqual(['Zip Code', 'Zone', 'Province', 'Municipality', 'Area Code']);
  });

  it('reassign and erase need assigned zip codes (legacy 830 and 831)', async () => {
    api.assigned.and.returnValue(of(paged<AssignedZipCode>([])));
    const { harness, element, component } = await render();
    component.onTechnician(DOE);
    harness.detectChanges();
    expect(element.textContent).toContain('No zip codes are assigned to DOE, JOHN.');

    component.setAction('reassign');
    expect(component.action()).toBe('');
    expect(component.error()).toBe('DOE, JOHN has no assigned zip codes to reassign.');
    component.setAction('eraseAll');
    expect(component.error()).toBe('There are no assigned zip codes to erase for this selection.');
    component.setAction('assign');
    expect(component.action()).toBe('assign');
  });

  it('retrieves by state with the legacy please-select message first', async () => {
    const { harness, element, component } = await render();
    component.onTechnician(DOE);
    component.setAction('assign');
    harness.detectChanges();

    element.querySelector<HTMLButtonElement>('[data-testid="retrieve"]')!.click();
    harness.detectChanges();
    expect(api.search).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="zip-error"]')!.textContent).toContain('Please select State.');

    component.toggleState('TX', true);
    component.toggleState('OK', true);
    component.retrieve();
    harness.detectChanges();

    expect(api.search).toHaveBeenCalledWith({ filter: { country: 'US', option: 'state', states: ['TX', 'OK'] }, sort: undefined, descending: false, page: 1, pageSize: 50 });
    expect(headers(element)).toEqual(['Zip Code', 'Zone', 'Fips', 'County', 'State', 'Area Code', 'Emp Id', 'Employee Name', 'Reassign(Y/N)']);
    expect(element.querySelector('[data-testid="candidate-total"]')!.textContent).toContain('Total: 120');
    expect(element.querySelector('[data-testid="selected-list"]')!.textContent).toContain('TX   TEXAS');
  });

  it('assigns the ticked rows with the employee each row showed, then shows the zip codes of the technician', async () => {
    const { harness, element, component } = await render();
    component.onTechnician(DOE);
    component.setAction('assign');
    component.toggleState('TX', true);
    component.retrieve();
    harness.detectChanges();
    expect(component.canSave()).toBeFalse();

    element.querySelector<HTMLInputElement>('[data-testid="tick-75001"]')!.click();
    element.querySelector<HTMLInputElement>('[data-testid="tick-75002"]')!.click();
    harness.detectChanges();
    expect(component.selectedCount()).toBe(2);
    element.querySelector<HTMLButtonElement>('[data-testid="save"]')!.click();
    harness.detectChanges();

    expect(api.assign).toHaveBeenCalledWith(7, {
      filter: { country: 'US' },
      selectAll: false,
      zipCodes: [
        { zip: '75001', state: 'TX', fips: '48113', employeeId: 9 },
        { zip: '75002', state: 'TX', fips: '48085', employeeId: null },
      ],
    });
    expect(toasts.success).toHaveBeenCalledWith('The zip codes are assigned to DOE, JOHN.');
    expect(component.view()).toBe('assigned');
    expect(api.assigned).toHaveBeenCalledTimes(2);
  });

  it('Select All assigns every zip code of the retrieve, and Cancel Selection clears it', async () => {
    const { harness, component } = await render();
    component.onTechnician(DOE);
    component.setAction('assign');
    component.setAssignOption('county');
    component.pickState('TX');
    expect(api.counties).toHaveBeenCalledWith('TX');
    component.toggleValue('DALLAS', true);
    component.retrieve();
    harness.detectChanges();

    component.selectAllRows();
    expect(component.selectedCount()).toBe(120);
    component.cancelSelection();
    expect(component.selectedCount()).toBe(0);
    component.selectAllRows();
    component.save();

    expect(api.assign).toHaveBeenCalledWith(7, { filter: { country: 'US', option: 'county', states: ['TX'], counties: ['DALLAS'] }, selectAll: true });
  });

  it('checks the zip code block before the retrieve (legacy 837 and 838)', async () => {
    const { component } = await render();
    component.onTechnician(DOE);
    component.setAction('assign');
    component.setAssignOption('zipCodeBlock');
    component.onZipInput('from', { target: { value: '75099' } } as unknown as Event);
    component.onZipInput('thru', { target: { value: '75001' } } as unknown as Event);
    component.retrieve();
    expect(component.error()).toBe('Zipcode From cannot be greater than Zipcode Thru.');

    component.onZipInput('thru', { target: { value: '75199-1234' } } as unknown as Event);
    component.retrieve();
    expect(api.search).toHaveBeenCalledWith(jasmine.objectContaining({ filter: { country: 'US', option: 'zipCodeBlock', zipFrom: '75099', zipThru: '751991234' } }));
  });

  it('a concurrency conflict on assign reports it and reads the zip codes again', async () => {
    api.assign.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    const { harness, component } = await render();
    component.onTechnician(DOE);
    component.setAction('assign');
    component.toggleState('TX', true);
    component.retrieve();
    harness.detectChanges();
    component.toggleRow(CANDIDATES[0] as unknown as Record<string, unknown>, true);
    component.save();

    expect(component.error()).toBe('The zip codes were changed by another user. The list was reloaded; try again.');
    expect(api.search).toHaveBeenCalledTimes(2);
  });

  it('reassigns every zip code with the row version read, after a confirmation', async () => {
    const { component } = await render();
    component.onTechnician(DOE);
    component.setAction('reassign');
    expect(component.canSave()).toBeFalse();
    component.onReassignTo(SMITH);
    component.save();

    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: 'All zip codes of DOE, JOHN will be reassigned to SMITH, ANN. Do you want to continue?' }));
    expect(api.reassign).toHaveBeenCalledWith(7, { newEmployeeId: 9, rowVersion: 'AAAAAAAAB9E=' });
    expect(toasts.success).toHaveBeenCalledWith('The zip codes of DOE, JOHN are reassigned to SMITH, ANN.');
    expect(component.action()).toBe('');
  });

  it('erases the entire assignment of the country, or a portion of the lists', async () => {
    const { component } = await render();
    component.onTechnician(DOE);
    component.setAction('eraseAll');
    component.save();
    expect(api.erase).toHaveBeenCalledWith(7, { entireAssignment: true, filter: { country: 'US' } });
    expect(toasts.success).toHaveBeenCalledWith('The entire assignment of DOE, JOHN is erased.');

    component.setAction('erasePortion');
    component.setAssignOption('areaCode');
    component.save();
    expect(component.error()).toBe('Please select State.');
    component.pickState('TX');
    component.toggleValue('214', true);
    component.save();
    expect(api.erase).toHaveBeenCalledWith(7, { entireAssignment: false, filter: { country: 'US', option: 'areaCode', states: ['TX'], areaCodes: ['214'] } });
  });

  it('a cancelled confirmation erases nothing', async () => {
    confirm.and.returnValue(of(false));
    const { component } = await render();
    component.onTechnician(DOE);
    component.setAction('eraseAll');
    component.save();
    expect(api.erase).not.toHaveBeenCalled();
  });

  it('the server message of an empty portion is shown (legacy 831)', async () => {
    api.erase.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { '': ['There are no assigned zip codes to erase for this selection.'] } } })),
    );
    const { component } = await render();
    component.onTechnician(DOE);
    component.setAction('erasePortion');
    component.toggleState('OK', true);
    component.save();
    expect(component.error()).toBe('There are no assigned zip codes to erase for this selection.');
  });

  it('is read-only with View: no Options and no Save', async () => {
    level = 'View';
    const { harness, element, component } = await render();
    component.onTechnician(DOE);
    harness.detectChanges();

    expect(element.querySelector('app-select-field[ariaLabel="Options"]')).toBeNull();
    expect(element.querySelector('[data-testid="save"]')).toBeNull();
    component.setAction('eraseAll');
    expect(component.action()).toBe('');
  });

  it('opens Unassigned Zip with the sub-form permission, and refuses it without one (legacy 8016)', async () => {
    const { component } = await render();
    component.setCountry('CA');
    component.openUnassigned();
    expect(openDialog).toHaveBeenCalledWith(UnassignedZipCodesDialogComponent, jasmine.objectContaining({ data: { country: 'CA', canUpdate: true } }));

    component.unassignedPermission.set('None');
    component.openUnassigned();
    expect(openDialog).toHaveBeenCalledTimes(1);
    expect(component.error()).toBe('You do not have permission to open Unassigned Zip.');
  });

  it('reset asks before dropping ticked rows and starts over with USA', async () => {
    confirm.and.returnValue(of(false));
    const { harness, component } = await render();
    component.setCountry('CA');
    component.onTechnician(DOE);
    component.setAction('assign');
    component.toggleState('ON', true);
    component.retrieve();
    harness.detectChanges();
    component.selectAllRows();

    component.reset();
    expect(confirm).toHaveBeenCalled();
    expect(component.technician()).toEqual(DOE);

    confirm.and.returnValue(of(true));
    component.reset();
    expect(component.country()).toBe('US');
    expect(component.technician()).toBeNull();
    expect(component.action()).toBe('');
  });
});
