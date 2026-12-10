import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { TruckHistoryDialogComponent } from './truck-history-dialog.component';
import { TrucksApiService } from './trucks-api.service';
import { TruckHistoryDto } from './trucks.models';

const ROWS: TruckHistoryDto[] = [
  {
    truckId: 789,
    assignDate: '2026-09-02T09:03:57',
    fromEmployeeId: null,
    fromEmployeeName: null,
    toEmployeeId: 14778,
    toEmployeeName: '14778 - DIAZ, LUIS',
    lastUpdateUserId: 14672,
    lastUpdateUserName: "14672 - SA'DEH, WALEED",
    lastUpdateDate: '2026-09-02T09:03:57',
  },
  {
    truckId: 789,
    assignDate: '2026-09-10T08:36:36',
    fromEmployeeId: 14778,
    fromEmployeeName: '14778 - DIAZ, LUIS',
    toEmployeeId: null,
    toEmployeeName: null,
    lastUpdateUserId: 14672,
    lastUpdateUserName: "14672 - SA'DEH, WALEED",
    lastUpdateDate: '2026-09-10T08:36:36',
  },
];

describe('TruckHistoryDialogComponent', () => {
  function render(history: jasmine.Spy): HTMLElement {
    TestBed.configureTestingModule({
      imports: [TruckHistoryDialogComponent],
      providers: [
        { provide: TrucksApiService, useValue: { history } },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: { truckId: 789, truckNumber: 739 } },
      ],
    });
    const fixture = TestBed.createComponent(TruckHistoryDialogComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the assignment changes with the legacy captions', () => {
    const history = jasmine.createSpy('history').and.returnValue(of(ROWS));
    const element = render(history);
    expect(history).toHaveBeenCalledWith(789);
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['Truck Id', 'Assign Dt', 'From Employee Id', 'To Employee Id', 'Last Updated By', 'Last Updated Dt']);
    expect(element.querySelectorAll('[data-testid="truck-history-row"]').length).toBe(2);
    expect(element.textContent).toContain('14778 - DIAZ, LUIS');
    expect(element.textContent).toContain('09/10/2026 08:36 AM');
    expect(element.querySelector('[data-testid="dialog-title"]')!.textContent).toContain('Truck History of Truck 739');
  });

  it('says when the truck has no history', () => {
    const element = render(jasmine.createSpy('history').and.returnValue(of([])));
    expect(element.querySelector('[data-testid="truck-history-empty"]')).not.toBeNull();
  });

  it('shows the error when the history cannot be loaded', () => {
    const element = render(jasmine.createSpy('history').and.returnValue(throwError(() => new HttpErrorResponse({ status: 404, error: { detail: 'The record was not found.' } }))));
    expect(element.querySelector('[data-testid="truck-history-error"]')!.textContent).toContain('The record was not found.');
  });
});
