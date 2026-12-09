import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { EmployeeSalesQuotaFormDialogComponent, QuotaFormDialogData } from './employee-sales-quota-form-dialog.component';
import { SalesQuotaEmployee } from './employee-sales-quota.models';
import { DATE_RANGE_MESSAGE, DUPLICATE_DATE_MESSAGE, FIRST_OF_MONTH_MESSAGE } from './employee-sales-quota.rules';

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

describe('EmployeeSalesQuotaFormDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeSalesQuotaFormDialogComponent>;
  let component: EmployeeSalesQuotaFormDialogComponent;
  let close: jasmine.Spy;
  let confirm: jasmine.Spy;

  function render(overrides: Partial<QuotaFormDialogData> = {}): HTMLElement {
    const data: QuotaFormDialogData = {
      mode: 'create',
      employee: EMPLOYEE,
      values: { effectiveDate: '2026-12-01T00:00:00', quotaAmount: null },
      otherDates: ['2026-01-01T00:00:00'],
      ...overrides,
    };
    TestBed.configureTestingModule({
      imports: [EmployeeSalesQuotaFormDialogComponent],
      providers: [
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm } },
      ],
    });
    fixture = TestBed.createComponent(EmployeeSalesQuotaFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    close = jasmine.createSpy('close');
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
  });

  it('starts a new row on the default Effective Date with an empty, required Quota Amount', () => {
    const element = render();
    expect(element.querySelector('[data-testid="dialog-title"]')!.textContent).toContain('Add Quota: 7 - DOE, JOHN');
    expect(component.form.controls.effectiveDate.value).toBe('2026-12-01T00:00:00');

    component.apply();
    fixture.detectChanges();

    expect(close).not.toHaveBeenCalled();
    expect(component.errorOf('quotaAmount')).toBe('Quota Amount is required.');
    expect(element.querySelector('[data-testid="quota-error"]')).not.toBeNull();
  });

  it('needs the first day of a month in the smalldatetime range, used by no other row', () => {
    render();
    const date = component.form.controls.effectiveDate;
    date.markAsTouched();

    date.setValue('2026-12-15T00:00:00');
    expect(component.errorOf('effectiveDate')).toBe(FIRST_OF_MONTH_MESSAGE);
    date.setValue('2080-01-01T00:00:00');
    expect(component.errorOf('effectiveDate')).toBe(DATE_RANGE_MESSAGE);
    date.setValue('2026-01-01T00:00:00');
    expect(component.errorOf('effectiveDate')).toBe(DUPLICATE_DATE_MESSAGE);
    date.setValue(null);
    expect(component.errorOf('effectiveDate')).toBe('Effective Date is required.');
    date.setValue('2027-02-01T00:00:00');
    expect(component.errorOf('effectiveDate')).toBeNull();
  });

  it('allows 11 digits and 2 decimals in the Quota Amount (legacy 1033)', () => {
    render();
    const amount = component.form.controls.quotaAmount;
    amount.markAsTouched();

    amount.setValue('123456789012');
    expect(component.errorOf('quotaAmount')).toBe('Quota Amount must be a number with at most 11 digits before and 2 digits after the decimal point.');
    amount.setValue('1.234');
    expect(component.errorOf('quotaAmount')).not.toBeNull();
    amount.setValue('99999999999.99');
    expect(component.errorOf('quotaAmount')).toBeNull();
  });

  it('keeps only digits, a decimal point and a minus sign while typing', () => {
    const element = render();
    const input = element.querySelector<HTMLInputElement>('[data-testid="quota-amount"]')!;
    input.value = '$1,2a50.5';
    input.dispatchEvent(new Event('input'));

    expect(input.value).toBe('1250.5');
    expect(component.form.controls.quotaAmount.value).toBe('1250.5');
  });

  it('returns the row to the page', () => {
    render();
    component.form.controls.quotaAmount.setValue('3500000');

    component.apply();

    expect(close).toHaveBeenCalledWith({ effectiveDate: '2026-12-01T00:00:00', quotaAmount: 3500000 });
  });

  it('edits a row with its values', () => {
    const element = render({ mode: 'edit', values: { effectiveDate: '2026-01-01T00:00:00', quotaAmount: 1000000 }, otherDates: [] });
    expect(element.querySelector('[data-testid="dialog-title"]')!.textContent).toContain('Edit Quota: 7 - DOE, JOHN');
    expect(component.form.controls.quotaAmount.value).toBe('1000000');

    component.form.controls.effectiveDate.setValue('2026-02-01T00:00:00');
    component.apply();

    expect(close).toHaveBeenCalledWith({ effectiveDate: '2026-02-01T00:00:00', quotaAmount: 1000000 });
  });

  it('asks before discarding changes', () => {
    render();
    component.requestClose();
    expect(confirm).not.toHaveBeenCalled();
    expect(close).toHaveBeenCalledTimes(1);

    component.form.controls.quotaAmount.setValue('5');
    component.form.markAsDirty();
    confirm.and.returnValue(of(false));
    component.requestClose();
    expect(confirm).toHaveBeenCalled();
    expect(close).toHaveBeenCalledTimes(1);
  });
});
