import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { EmployeeSalesQuotaPercentageDialogComponent, PercentageDialogData } from './employee-sales-quota-percentage-dialog.component';
import { SalesQuotaEmployee } from './employee-sales-quota.models';
import { DATE_RANGE_MESSAGE, DUPLICATE_PERCENTAGE_MESSAGE } from './employee-sales-quota.rules';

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

describe('EmployeeSalesQuotaPercentageDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeSalesQuotaPercentageDialogComponent>;
  let component: EmployeeSalesQuotaPercentageDialogComponent;
  let close: jasmine.Spy;

  function render(overrides: Partial<PercentageDialogData> = {}): HTMLElement {
    const data: PercentageDialogData = {
      employee: EMPLOYEE,
      values: { minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 400, effectiveDate: '2026-12-01T00:00:00' },
      otherKeys: [{ minimumPercentage: 50.01, maximumPercentage: 100, dollarsPerPercentagePoint: 1000 }],
      rowCount: 2,
      ...overrides,
    };
    TestBed.configureTestingModule({
      imports: [EmployeeSalesQuotaPercentageDialogComponent],
      providers: [
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
      ],
    });
    fixture = TestBed.createComponent(EmployeeSalesQuotaPercentageDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    close = jasmine.createSpy('close');
  });

  it('shows the row and says that a changed date applies to every row', () => {
    const element = render();
    expect(element.querySelector('[data-testid="dialog-title"]')!.textContent).toContain('Edit Quota Percentage: 7 - DOE, JOHN');
    expect(component.form.controls.minimumPercentage.value).toBe('0');
    expect(component.form.controls.dollarsPerPercentagePoint.value).toBe('400');
    expect(element.textContent).toContain('A changed date applies to every row.');
  });

  it('requires every cell (legacy 1027)', () => {
    render();
    component.form.controls.minimumPercentage.setValue('');
    component.form.controls.maximumPercentage.setValue('');
    component.form.controls.dollarsPerPercentagePoint.setValue('');
    component.form.controls.effectiveDate.setValue(null);

    component.apply();

    expect(close).not.toHaveBeenCalled();
    expect(component.errorOf('minimumPercentage')).toBe('Min Percentage Value is required.');
    expect(component.errorOf('maximumPercentage')).toBe('Max Percentage Value is required.');
    expect(component.errorOf('dollarsPerPercentagePoint')).toBe('$ Per % Point is required.');
    expect(component.errorOf('effectiveDate')).toBe('Effective Date is required.');
  });

  it('allows 8 digits and 2 decimals (legacy 1030 to 1032) and dates of the smalldatetime range', () => {
    render();
    component.form.markAllAsTouched();
    component.form.controls.minimumPercentage.setValue('123456789');
    component.form.controls.maximumPercentage.setValue('1.234');
    component.form.controls.dollarsPerPercentagePoint.setValue('99999999.99');
    component.form.controls.effectiveDate.setValue('1899-12-01T00:00:00');

    expect(component.errorOf('minimumPercentage')).toBe('Min Percentage Value must be a number with at most 8 digits before and 2 digits after the decimal point.');
    expect(component.errorOf('maximumPercentage')).toBe('Max Percentage Value must be a number with at most 8 digits before and 2 digits after the decimal point.');
    expect(component.errorOf('dollarsPerPercentagePoint')).toBeNull();
    expect(component.errorOf('effectiveDate')).toBe(DATE_RANGE_MESSAGE);
  });

  it('refuses the key of another row (legacy 1038)', () => {
    const element = render();
    component.form.controls.minimumPercentage.setValue('50.01');
    component.form.controls.maximumPercentage.setValue('100.00');
    component.form.controls.dollarsPerPercentagePoint.setValue('1000');

    component.apply();
    fixture.detectChanges();

    expect(close).not.toHaveBeenCalled();
    expect(component.formError()).toBe(DUPLICATE_PERCENTAGE_MESSAGE);
    expect(element.querySelector('[data-testid="percentage-error"]')!.textContent).toContain('Duplicate data cannot be inserted');
  });

  it('returns the values to the page', () => {
    render();
    component.form.controls.dollarsPerPercentagePoint.setValue('450.50');
    component.form.controls.effectiveDate.setValue('2027-01-01T00:00:00');

    component.apply();

    expect(close).toHaveBeenCalledWith({ minimumPercentage: 0, maximumPercentage: 50, dollarsPerPercentagePoint: 450.5, effectiveDate: '2027-01-01T00:00:00' });
  });
});
