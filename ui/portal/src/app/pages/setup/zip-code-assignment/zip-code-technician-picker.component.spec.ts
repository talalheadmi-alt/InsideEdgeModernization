import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ZipCodeAssignmentApiService } from './zip-code-assignment-api.service';
import { TechnicianOption } from './zip-code-assignment.models';
import { ZipCodeTechnicianPickerComponent } from './zip-code-technician-picker.component';

const DOE: TechnicianOption = { employeeId: 10154, employeeName: 'DOE, JOHN', state: 'TX', zone: 2 };
const DUNN: TechnicianOption = { employeeId: 10155, employeeName: 'DUNN, ANN', state: 'OK', zone: 3 };

describe('ZipCodeTechnicianPickerComponent', () => {
  let fixture: ComponentFixture<ZipCodeTechnicianPickerComponent>;
  let component: ZipCodeTechnicianPickerComponent;
  let element: HTMLElement;
  let api: jasmine.SpyObj<ZipCodeAssignmentApiService>;
  let picked: (TechnicianOption | null)[];

  beforeEach(() => {
    api = jasmine.createSpyObj<ZipCodeAssignmentApiService>('ZipCodeAssignmentApiService', ['technicians', 'technician']);
    api.technicians.and.returnValue(of([DOE, DUNN]));
    api.technician.and.returnValue(of(DOE));
    TestBed.configureTestingModule({ imports: [ZipCodeTechnicianPickerComponent], providers: [{ provide: ZipCodeAssignmentApiService, useValue: api }] });
    fixture = TestBed.createComponent(ZipCodeTechnicianPickerComponent);
    component = fixture.componentInstance;
    element = fixture.nativeElement as HTMLElement;
    picked = [];
    component.picked.subscribe((technician) => picked.push(technician));
    fixture.detectChanges();
  });

  function type(text: string): void {
    const input = element.querySelector<HTMLInputElement>('input')!;
    input.value = text;
    input.dispatchEvent(new Event('input'));
  }

  it('digits search the start of the employee id and list Employee Id, Employee Name, State and Zone', fakeAsync(() => {
    type('1015');
    tick(300);
    fixture.detectChanges();

    expect(api.technicians).toHaveBeenCalledWith('1015');
    const rows = Array.from(element.querySelectorAll('[role="option"]')).map((li) =>
      Array.from(li.querySelectorAll('span'))
        .map((span) => span.textContent!.trim())
        .join('|'),
    );
    expect(rows).toEqual(['10154|DOE, JOHN|TX|2', '10155|DUNN, ANN|OK|3']);

    element.querySelector<HTMLElement>('[data-testid="technician-option-10155"]')!.dispatchEvent(new MouseEvent('mousedown'));
    expect(picked).toEqual([DUNN]);
    expect(component.text()).toBe('10155 - DUNN, ANN');
  }));

  it('a last name is searched as typed', fakeAsync(() => {
    type('du');
    tick(300);
    expect(api.technicians).toHaveBeenCalledWith('du');
  }));

  it('Enter on a full employee id reads that technician, or shows the legacy 814 message', fakeAsync(() => {
    api.technicians.and.returnValue(of([]));
    type('10154');
    tick(300);
    component.confirm();
    expect(api.technician).toHaveBeenCalledWith(10154);
    expect(picked).toEqual([DOE]);

    api.technician.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    type('99');
    tick(300);
    component.confirm();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="technician-error"]')!.textContent).toContain('Please enter a valid Employee Id');
  }));

  it('clearing the text clears the technician', fakeAsync(() => {
    fixture.componentRef.setInput('value', DOE);
    fixture.detectChanges();
    expect(component.text()).toBe('10154 - DOE, JOHN');

    type('');
    tick(300);
    expect(picked).toEqual([null]);
  }));
});
