import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { UnassignedDialogData, UnassignedZipCodesDialogComponent } from './unassigned-zip-codes-dialog.component';
import { ZipCodeAssignmentApiService } from './zip-code-assignment-api.service';
import { Paged, UnassignedZipCode } from './zip-code-assignment.models';

const US_ROWS: UnassignedZipCode[] = [
  { zip: '01825', state: 'MA', fips: '25017', zone: 1, areaCode: '978' },
  { zip: '06269', state: 'CT', fips: '09013', zone: 1, areaCode: '860' },
];

function paged(items: UnassignedZipCode[], totalCount = items.length): Paged<UnassignedZipCode> {
  return { items, page: 1, pageSize: 50, totalCount, totalPages: Math.ceil(totalCount / 50) };
}

describe('UnassignedZipCodesDialogComponent', () => {
  let fixture: ComponentFixture<UnassignedZipCodesDialogComponent>;
  let component: UnassignedZipCodesDialogComponent;
  let element: HTMLElement;
  let api: jasmine.SpyObj<ZipCodeAssignmentApiService>;
  let confirm: jasmine.Spy;
  let close: jasmine.Spy;
  let toasts: jasmine.SpyObj<ToastService>;

  function create(data: UnassignedDialogData, rows: UnassignedZipCode[] = US_ROWS): void {
    api = jasmine.createSpyObj<ZipCodeAssignmentApiService>('ZipCodeAssignmentApiService', ['unassigned', 'assignUnassigned', 'technicians']);
    api.unassigned.and.returnValue(of(paged(rows, 2331)));
    api.assignUnassigned.and.returnValue(of({ added: 1, moved: 0, removed: 0 }));
    api.technicians.and.returnValue(of([{ employeeId: 7, employeeName: 'DOE, JOHN', state: 'TX', zone: 2 }]));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(false));
    close = jasmine.createSpy('close');
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'warning', 'error']);
    TestBed.configureTestingModule({
      imports: [UnassignedZipCodesDialogComponent],
      providers: [
        { provide: ZipCodeAssignmentApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(UnassignedZipCodesDialogComponent);
    component = fixture.componentInstance;
    element = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  }

  function typeAssign(zip: string, text: string): void {
    const input = element.querySelector<HTMLInputElement>(`[data-testid="assign-${zip}"]`)!;
    input.value = text;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  it('lists the unassigned zip codes of the country without a filter, with the legacy USA columns', () => {
    create({ country: 'US', canUpdate: true });

    expect(api.unassigned).toHaveBeenCalledWith({ country: 'US', column: 'all', page: 1, pageSize: 50 });
    expect(element.querySelector('[data-testid="dialog-title"]')!.textContent).toContain('Unassigned Zip Code');
    expect(element.textContent).toContain('Unassigned Zipcodes for US');
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['Zip Code', 'Zone', 'Fips', 'State', 'Area Code', 'Assign']);
    expect(element.querySelector('[data-testid="unassigned-total"]')!.textContent).toContain('Total Records: 2331');
    expect(element.querySelectorAll('datalist option').length).toBe(1);
  });

  it('shows the Canadian columns and the City filter for Canada', () => {
    create({ country: 'CA', canUpdate: true }, [{ zip: 'M3B0A3', state: 'ON', areaCode: '416' }]);

    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['Zip Code', 'Province', 'Area Code', 'Assign']);
    expect(component.columnOptions.map((o) => o.label)).toEqual(['All Column', 'ZipCode', 'Province', 'City', 'Area Code']);
  });

  it('checks the filter on OK and reads the first page of it', () => {
    create({ country: 'US', canUpdate: true });

    component.ok();
    expect(component.error()).toBe('Column is required.');
    component.setColumn('zone');
    component.setOperator('ge');
    component.onValueInput({ target: { value: '4a' } } as unknown as Event);
    expect(component.value()).toBe('4');
    component.ok();

    expect(api.unassigned).toHaveBeenCalledWith({ country: 'US', column: 'zone', operator: 'ge', value: '4', page: 1, pageSize: 50 });
    component.setColumn('all');
    expect(component.filterDisabled()).toBeTrue();
  });

  it('saves the zip codes with a technician in the Assign column', () => {
    create({ country: 'US', canUpdate: true });
    expect(component.pendingCount()).toBe(0);

    typeAssign('01825', '7 - DOE, JOHN');
    expect(component.pendingCount()).toBe(1);
    element.querySelector<HTMLButtonElement>('[data-testid="unassigned-save"]')!.click();

    expect(api.assignUnassigned).toHaveBeenCalledWith({ country: 'US', zipCodes: [{ zip: '01825', state: 'MA', fips: '25017', employeeId: 7 }] });
    expect(toasts.success).toHaveBeenCalledWith('The zip codes are assigned.');
    expect(component.pendingCount()).toBe(0);
    expect(api.unassigned).toHaveBeenCalledTimes(2);
  });

  it('a technician that is not in the list is not saved', () => {
    create({ country: 'US', canUpdate: true });
    typeAssign('01825', '99 - NOBODY');

    component.save();
    expect(component.error()).toBe('Please enter a valid Employee Id: an active technician.');
    expect(api.assignUnassigned).not.toHaveBeenCalled();
  });

  it('a concurrency conflict drops the assignments and reads the page again', () => {
    create({ country: 'US', canUpdate: true });
    api.assignUnassigned.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    typeAssign('06269', '7');

    component.save();
    expect(component.error()).toBe('The zip codes were changed by another user. The list was reloaded; try again.');
    expect(component.pendingCount()).toBe(0);
    expect(api.unassigned).toHaveBeenCalledTimes(2);
  });

  it('asks to save unsaved assignments before another page (legacy 20002)', () => {
    create({ country: 'US', canUpdate: true });
    typeAssign('01825', '7');

    component.onPageChange(2);
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ confirmLabel: 'Save', cancelLabel: 'Discard' }));
    expect(api.assignUnassigned).not.toHaveBeenCalled();
    expect(api.unassigned).toHaveBeenCalledWith(jasmine.objectContaining({ page: 2 }));

    confirm.and.returnValue(of(true));
    typeAssign('06269', '7');
    component.onPageChange(3);
    expect(api.assignUnassigned).toHaveBeenCalledWith({ country: 'US', zipCodes: [{ zip: '06269', state: 'CT', fips: '09013', employeeId: 7 }] });
    expect(api.unassigned).toHaveBeenCalledWith(jasmine.objectContaining({ page: 3 }));
  });

  it('is read-only with the View sub-form permission', () => {
    create({ country: 'US', canUpdate: false });

    expect(element.querySelector('[data-testid="unassigned-save"]')).toBeNull();
    expect(element.querySelector<HTMLInputElement>('[data-testid="assign-01825"]')!.disabled).toBeTrue();
    component.onPageChange(2);
    expect(confirm).not.toHaveBeenCalled();
  });

  it('exports the rows of the page, or says there is nothing to export (legacy 839 and 840)', () => {
    create({ country: 'US', canUpdate: true });
    const download = spyOn(component, 'download');

    component.exportRows();
    expect(download).toHaveBeenCalledWith(jasmine.stringMatching(/^Unassign_ZipCode_.*\.csv$/), 'Zip Code,Zone,Fips,State,Area Code\r\n01825,1,25017,MA,978\r\n06269,1,09013,CT,860');
    expect(toasts.success).toHaveBeenCalledWith('Unassign Zip Code is exported.');

    component.result.set(paged([]));
    component.exportRows();
    expect(component.error()).toBe('There is no Unassign Zip Code to export.');
    expect(download).toHaveBeenCalledTimes(1);
  });

  it('closes with the saved flag', () => {
    create({ country: 'US', canUpdate: true });
    typeAssign('01825', '7');
    component.save();
    component.close();
    expect(close).toHaveBeenCalledWith({ saved: true });
  });
});
