import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { SubWarehousesDialogComponent } from './sub-warehouses-dialog.component';
import { WarehousesApiService } from './warehouses-api.service';

describe('SubWarehousesDialogComponent', () => {
  let fixture: ComponentFixture<SubWarehousesDialogComponent>;
  let subWarehouses: jasmine.Spy;
  let close: jasmine.Spy;

  function render(): HTMLElement {
    TestBed.configureTestingModule({
      imports: [SubWarehousesDialogComponent],
      providers: [
        { provide: WarehousesApiService, useValue: { subWarehouses } },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { whseId: 5, whseDesc: 'MAIN DEPOT' } },
      ],
    });
    fixture = TestBed.createComponent(SubWarehousesDialogComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    close = jasmine.createSpy('close');
    subWarehouses = jasmine.createSpy('subWarehouses').and.returnValue(
      of([
        { whseId: 8, whseDesc: 'TEST ROOM A', testroomInd: 'Y', whsePhoneNum: '555-0100' },
        { whseId: 9, whseDesc: 'OVERFLOW', testroomInd: 'N', whsePhoneNum: null },
      ]),
    );
  });

  it('shows the sub warehouses of the parent under the legacy captions', () => {
    const element = render();
    expect(subWarehouses).toHaveBeenCalledWith(5);
    expect(element.querySelector('[data-testid="dialog-title"]')!.textContent!.trim()).toBe('Sub Warehouses of 5 - MAIN DEPOT');
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(['Sub Warehouse ID', 'Sub Warehouse Description', 'Testroom Indicator', 'Phone Number']);
    const rows = element.querySelectorAll('tbody tr');
    expect(rows.length).toBe(2);
    expect(rows[0].textContent).toContain('TEST ROOM A');
    expect(rows[0].textContent).toContain('Yes');
    expect(rows[1].textContent).toContain('No');
  });

  it('shows an empty state', () => {
    subWarehouses.and.returnValue(of([]));
    const element = render();
    expect(element.querySelector('[data-testid="sub-empty"]')).not.toBeNull();
  });

  it('shows an error with a retry', () => {
    subWarehouses.and.returnValues(throwError(() => new HttpErrorResponse({ status: 500 })), of([]));
    const element = render();
    expect(element.querySelector('[data-testid="sub-error"]')).not.toBeNull();
    element.querySelector<HTMLButtonElement>('[data-testid="sub-error"] button')!.click();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="sub-empty"]')).not.toBeNull();
  });

  it('closes', () => {
    const element = render();
    element.querySelector<HTMLButtonElement>('[data-testid="sub-close"]')!.click();
    expect(close).toHaveBeenCalled();
  });
});
