import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { EmployeeSameNameDialogComponent, EmployeeSameNameDialogData, SAME_NAME_MESSAGE, SAME_NAME_PAGE_SIZE } from './employee-same-name-dialog.component';
import { EmployeesApiService } from './employees-api.service';
import { EmployeeListItem } from './employees.models';

function match(employeeId: number, firstName = 'JANE'): EmployeeListItem {
  return { employeeId, lastName: 'DOE', firstName, activeIndicator: 'Y', consultantIndicator: 'N', hireDate: '2019-03-01T00:00:00' };
}

describe('EmployeeSameNameDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeSameNameDialogComponent>;
  let component: EmployeeSameNameDialogComponent;
  let list: jasmine.Spy;
  let close: jasmine.Spy;

  function render(data: Partial<EmployeeSameNameDialogData> = {}): HTMLElement {
    TestBed.configureTestingModule({
      imports: [EmployeeSameNameDialogComponent],
      providers: [
        { provide: EmployeesApiService, useValue: { list } },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { lastName: 'DOE', firstName: 'JANE', message: null, ...data } },
      ],
    });
    fixture = TestBed.createComponent(EmployeeSameNameDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    list = jasmine.createSpy('list').and.returnValue(of({ items: [match(55), match(56, 'JANET')], page: 1, pageSize: 50, totalCount: 2, totalPages: 1 }));
    close = jasmine.createSpy('close');
  });

  it('lists the employees with exactly that name (legacy SelectEmployee)', () => {
    const element = render();
    expect(list).toHaveBeenCalledWith({ page: 1, pageSize: SAME_NAME_PAGE_SIZE, lastName: 'DOE', firstName: 'JANE' });
    expect(component.matches().map((m) => m.employeeId)).toEqual([55]);
    expect(component.selected()).toBe(55);
    expect(element.querySelector('[data-testid="same-name-message"]')!.textContent).toContain(SAME_NAME_MESSAGE);
  });

  it('opens the selected employee, saves the new one anyway or cancels', () => {
    const element = render({ message: 'An employee named JANE DOE already exists.' });
    expect(element.textContent).toContain('An employee named JANE DOE already exists.');
    (element.querySelector('[data-testid="same-name-open"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalledWith({ action: 'open', employeeId: 55 });
    (element.querySelector('[data-testid="same-name-save"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalledWith({ action: 'save' });
    (element.querySelector('[data-testid="same-name-cancel"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalledWith();
  });

  it('needs a selection to open an employee when several have the name', () => {
    list.and.returnValue(of({ items: [match(55), match(57)], page: 1, pageSize: 50, totalCount: 2, totalPages: 1 }));
    render();
    expect(component.selected()).toBeNull();
    component.open();
    expect(close).not.toHaveBeenCalled();
    component.select(57);
    component.open();
    expect(close).toHaveBeenCalledWith({ action: 'open', employeeId: 57 });
  });
});
