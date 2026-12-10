import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { EmployeeHistoryDialogComponent, HISTORY_COLUMNS, historyCell } from './employee-history-dialog.component';
import { EmployeesApiService } from './employees-api.service';
import { EmployeeHistoryEntry } from './employees.models';

const ENTRY: EmployeeHistoryEntry = {
  employeeId: 7,
  lastChangedDate: '2025-05-01T09:00:00',
  oldEmployeeType: 'TECHNICIAN',
  newEmployeeType: 'ACCOUNTING',
  reason: 'JOB ROLE CHANGE',
  oldHireDate: '2020-01-15T00:00:00',
  newHireDate: '2020-01-15T00:00:00',
  oldTermDate: null,
  newTermDate: null,
  oldConsultantIndicator: 'N',
  newConsultantIndicator: 'N',
  lastUpdateUserName: '1 - ADMIN, SYS',
  lastUpdateDate: '2026-01-01T14:05:00',
  comments: 'moved to accounting',
  oldEmploymentType: 'STANDARD TECH',
  newEmploymentType: 'REGULAR FULL-TIME',
  oldActiveIndicator: 'Y',
  newActiveIndicator: 'Y',
};

describe('EmployeeHistoryDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeHistoryDialogComponent>;
  let history: jasmine.Spy;
  let close: jasmine.Spy;

  function render(): HTMLElement {
    TestBed.configureTestingModule({
      imports: [EmployeeHistoryDialogComponent],
      providers: [
        { provide: EmployeesApiService, useValue: { history } },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { employeeId: 7, name: '7 - DOE, JOHN', canUpdate: false } },
      ],
    });
    fixture = TestBed.createComponent(EmployeeHistoryDialogComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    history = jasmine.createSpy('history').and.returnValue(of([ENTRY]));
    close = jasmine.createSpy('close');
  });

  it('shows the legacy columns of the emp_chg rows', () => {
    const element = render();
    expect(history).toHaveBeenCalledWith(7);
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(HISTORY_COLUMNS.map((c) => c.label));
    expect(headers.length).toBe(17);
    expect(element.querySelectorAll('[data-testid="history-row"]').length).toBe(1);
    expect(element.textContent).toContain('JOB ROLE CHANGE');
    expect(element.textContent).toContain('01/15/2020');
    (element.querySelector('[data-testid="history-ok"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalled();
  });

  it('formats the dates like the legacy grid', () => {
    const hire = HISTORY_COLUMNS.find((c) => c.key === 'oldHireDate')!;
    const updated = HISTORY_COLUMNS.find((c) => c.key === 'lastUpdateDate')!;
    const term = HISTORY_COLUMNS.find((c) => c.key === 'oldTermDate')!;
    expect(historyCell(ENTRY, hire)).toBe('01/15/2020');
    expect(historyCell(ENTRY, updated)).toBe('01/01/2026 02:05 PM');
    expect(historyCell(ENTRY, term)).toBe('');
  });

  it('shows an empty history and load errors', () => {
    history.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404, error: { detail: 'The record was not found.' } })));
    const element = render();
    expect(element.querySelector('[data-testid="history-error"]')).not.toBeNull();
    expect(element.querySelector('[data-testid="history-empty"]')).not.toBeNull();
  });
});
