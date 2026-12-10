import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  CARD_EXPIRED_MESSAGE,
  DUPLICATE_CARD_MESSAGE,
  EmployeeCreditCardsDialogComponent,
  laterThanTodayValidator,
} from './employee-credit-cards-dialog.component';
import { EmployeesApiService } from './employees-api.service';
import { EmployeeCreditCard, EmployeeTabDialogData } from './employees.models';

const CARD: EmployeeCreditCard = {
  creditCardTypeCode: 'MC',
  creditCardDescription: 'MC',
  creditCardNumber: '5500ABC',
  expireDate: '2040-01-31T00:00:00',
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-01-01T10:00:00',
  rowVersion: 'AAAAAAAAB9E=',
};

describe('EmployeeCreditCardsDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeCreditCardsDialogComponent>;
  let component: EmployeeCreditCardsDialogComponent;
  let api: jasmine.SpyObj<EmployeesApiService>;
  let toasts: jasmine.SpyObj<ToastService>;

  function render(data: Partial<EmployeeTabDialogData> = {}): HTMLElement {
    TestBed.configureTestingModule({
      imports: [EmployeeCreditCardsDialogComponent],
      providers: [
        { provide: EmployeesApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: { employeeId: 7, name: '7 - DOE, JOHN', canUpdate: true, ...data } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(EmployeeCreditCardsDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeesApiService>('EmployeesApiService', ['creditCards', 'creditCardTypes', 'addCreditCard', 'updateCreditCard', 'removeCreditCard']);
    api.creditCards.and.returnValue(of([CARD]));
    api.creditCardTypes.and.returnValue(
      of([
        { code: 'MC', description: 'MC' },
        { code: 'TEX', description: 'TEXACO' },
      ]),
    );
    api.addCreditCard.and.returnValue(of(CARD));
    api.updateCreditCard.and.returnValue(of(CARD));
    api.removeCreditCard.and.returnValue(of(undefined));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'error']);
  });

  it('lists the cards with the legacy captions', () => {
    const element = render();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers.slice(0, 3)).toEqual(['Credit Card Type', 'Credit Card Number', 'Expiration Date']);
    expect(element.textContent).toContain('5500ABC');
    expect(element.textContent).toContain('01/31/2040');
  });

  it('requires a type, a number and an expiration date later than today', () => {
    render();
    component.add();
    expect(api.addCreditCard).not.toHaveBeenCalled();
    expect(component.addError('creditCardTypeCode')).toBe('Credit Card Type is required.');
    expect(component.addError('creditCardNumber')).toBe('Credit Card Number is required.');
    expect(component.dateError(component.addForm.controls.expireDate)).toBe('Expiration Date is required.');
    const today = laterThanTodayValidator(() => '2026-12-09T00:00:00');
    expect(today(new FormControl('2026-12-09T00:00:00'))).toEqual({ expired: true });
    expect(today(new FormControl('2026-12-10T00:00:00'))).toBeNull();
    component.addForm.controls.expireDate.setValue('2000-01-01T00:00:00');
    expect(component.dateError(component.addForm.controls.expireDate)).toBe(CARD_EXPIRED_MESSAGE);
  });

  it('refuses the same type and number twice and adds a card upper case', () => {
    render();
    component.setType('MC');
    component.addForm.patchValue({ creditCardNumber: '5500abc', expireDate: '2040-05-31T00:00:00' });
    component.add();
    expect(component.addError('creditCardNumber')).toBe(DUPLICATE_CARD_MESSAGE);
    expect(api.addCreditCard).not.toHaveBeenCalled();
    component.addForm.patchValue({ creditCardNumber: ' 4111x ' });
    component.add();
    expect(api.addCreditCard).toHaveBeenCalledWith(7, { creditCardTypeCode: 'MC', creditCardNumber: '4111X', expireDate: '2040-05-31T00:00:00' });
    expect(toasts.success).toHaveBeenCalled();
  });

  it('changes only the expiration date of a saved card, with its row version', () => {
    render();
    component.startEdit(CARD);
    component.editExpireDate.setValue('2040-12-31T00:00:00');
    component.saveEdit(CARD);
    expect(api.updateCreditCard).toHaveBeenCalledWith(7, 'MC', { creditCardNumber: '5500ABC', expireDate: '2040-12-31T00:00:00', rowVersion: CARD.rowVersion });
    expect(component.editing()).toBeNull();
  });

  it('deletes a card with its row version and reloads after a conflict', () => {
    render();
    component.remove(CARD);
    expect(api.removeCreditCard).toHaveBeenCalledWith(7, 'MC', CARD.rowVersion);
    api.updateCreditCard.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    api.creditCards.calls.reset();
    component.startEdit(CARD);
    component.saveEdit(CARD);
    expect(api.creditCards).toHaveBeenCalled();
    expect(component.error()).toContain('changed by another user');
  });

  it('is read-only without Update', () => {
    const element = render({ canUpdate: false });
    expect(element.querySelector('[data-testid="cards-add-form"]')).toBeNull();
    expect(element.querySelector('[data-testid="card-delete"]')).toBeNull();
    component.remove(CARD);
    expect(api.removeCreditCard).not.toHaveBeenCalled();
  });
});
