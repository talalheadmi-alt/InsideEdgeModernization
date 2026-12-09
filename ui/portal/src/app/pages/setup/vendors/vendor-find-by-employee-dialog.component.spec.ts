import { DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { INVALID_EMPLOYEE_MESSAGE, INVALID_LAST_NAME_MESSAGE, VendorFindByEmployeeDialogComponent } from './vendor-find-by-employee-dialog.component';
import { VendorsApiService } from './vendors-api.service';

describe('VendorFindByEmployeeDialogComponent', () => {
  let fixture: ComponentFixture<VendorFindByEmployeeDialogComponent>;
  let component: VendorFindByEmployeeDialogComponent;
  let findByEmployee: jasmine.Spy;
  let close: jasmine.Spy;

  beforeEach(() => {
    findByEmployee = jasmine.createSpy('findByEmployee').and.returnValue(of([{ vndrId: 5, vndrName: 'ACME', empId: 700, empLastName: 'SMITH', empFirstName: 'ANN' }]));
    close = jasmine.createSpy('close');
    TestBed.configureTestingModule({
      imports: [VendorFindByEmployeeDialogComponent],
      providers: [
        { provide: VendorsApiService, useValue: { findByEmployee } },
        { provide: DialogRef, useValue: { close } },
      ],
    });
    fixture = TestBed.createComponent(VendorFindByEmployeeDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('searches by the first letters of the last name and opens the picked vendor', () => {
    component.text.set('smi');
    component.search();
    expect(findByEmployee).toHaveBeenCalledWith({ lastName: 'smi' });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('ACME');
    component.open(component.rows()[0]);
    expect(close).toHaveBeenCalledWith({ vndrId: 5 });
  });

  it('searches by employee id and reports an employee without a vendor', () => {
    findByEmployee.and.returnValue(of([]));
    component.setSearchBy('empId');
    component.text.set('10212');
    component.search();
    expect(findByEmployee).toHaveBeenCalledWith({ empId: 10212 });
    expect(component.error()).toBe(INVALID_EMPLOYEE_MESSAGE);
  });

  it('asks for a last name before searching', () => {
    component.search();
    expect(findByEmployee).not.toHaveBeenCalled();
    expect(component.error()).toBe(INVALID_LAST_NAME_MESSAGE);
  });
});
