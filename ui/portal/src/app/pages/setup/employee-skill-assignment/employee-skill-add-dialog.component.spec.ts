import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeeSkillAddDialogComponent, SkillAddDialogData } from './employee-skill-add-dialog.component';
import { EmployeeSkillAssignmentApiService } from './employee-skill-assignment-api.service';
import { SkillCandidate } from './employee-skill-assignment.models';

const CANDIDATES: SkillCandidate[] = [
  { employeeId: 7, employeeName: 'DOE, JOHN', consultantIndicator: 'N', employeeTypeCode: 'TECH', phone: '9495551234', phoneMask: '(000) 000-0000' },
  { employeeId: 8, employeeName: 'SMITH, ANN', consultantIndicator: 'Y', employeeTypeCode: 'TECH' },
];

describe('EmployeeSkillAddDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeSkillAddDialogComponent>;
  let component: EmployeeSkillAddDialogComponent;
  let api: jasmine.SpyObj<EmployeeSkillAssignmentApiService>;
  let close: jasmine.Spy;

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeeSkillAssignmentApiService>('EmployeeSkillAssignmentApiService', ['candidates', 'save']);
    api.candidates.and.returnValue(of(CANDIDATES));
    api.save.and.returnValue(of({ added: 2, updated: 0, deleted: 0 }));
    close = jasmine.createSpy('close');
    const data: SkillAddDialogData = {
      filter: { employeeType: 'TECH', region: 4 },
      skills: [
        { code: 'CAB', description: 'CABLING', activeIndicator: 'Y' },
        { code: 'OLD', description: 'OLD SKILL', activeIndicator: 'N' },
      ],
      proficiencies: [
        { value: 1, label: '1.0' },
        { value: 2, label: '2.0' },
      ],
    };
    TestBed.configureTestingModule({
      imports: [EmployeeSkillAddDialogComponent],
      providers: [
        { provide: EmployeeSkillAssignmentApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(EmployeeSkillAddDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('offers the active skills only and starts with proficiency 1.0', () => {
    expect(component.skillOptions.map((o) => o.value)).toEqual(['CAB']);
    expect(component.proficiency()).toBe('1');
  });

  it('lists the employees without the skill for the search of the list', () => {
    component.setSkill('CAB');
    fixture.detectChanges();
    expect(api.candidates).toHaveBeenCalledWith({ employeeType: 'TECH', region: 4, skillCode: 'CAB' });
    expect(component.rows().length).toBe(2);
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="add-total"]')!.textContent).toContain('Total: 2');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('(949) 555-1234');
  });

  it('needs a skill and at least one ticked employee', () => {
    component.save();
    expect(component.error()).toBe('Employee Skill is required.');
    component.setSkill('CAB');
    component.save();
    expect(component.error()).toBe('Please select row to add');
    expect(api.save).not.toHaveBeenCalled();
  });

  it('adds the ticked employees with the proficiency and their own dates', () => {
    component.setSkill('CAB');
    component.setProficiency('2');
    component.toggle(0, true);
    component.setDate(0, 'startDate', { target: { value: '2026-03-01' } } as unknown as Event);
    component.setDate(0, 'endDate', { target: { value: '2026-09-01' } } as unknown as Event);
    component.toggle(1, true);
    component.save();

    expect(api.save).toHaveBeenCalledWith({
      changes: [
        { mode: 'A', employeeId: 7, skillCode: 'CAB', proficiency: 2, startDate: '2026-03-01T00:00:00', endDate: '2026-09-01T00:00:00' },
        { mode: 'A', employeeId: 8, skillCode: 'CAB', proficiency: 2, startDate: null, endDate: null },
      ],
    });
    expect(close).toHaveBeenCalledWith({ kind: 'saved', added: 2 });
  });

  it('marks a row whose end date is before its start date', () => {
    component.setSkill('CAB');
    component.toggle(0, true);
    component.setDate(0, 'startDate', { target: { value: '2026-03-02' } } as unknown as Event);
    component.setDate(0, 'endDate', { target: { value: '2026-03-01' } } as unknown as Event);
    component.save();

    expect(component.rows()[0].error).toBe('End Date should be greater than Start Date.');
    expect(api.save).not.toHaveBeenCalled();
  });

  it('selects and unselects all employees', () => {
    component.setSkill('CAB');
    component.toggleAll();
    expect(component.selectedCount()).toBe(2);
    component.toggleAll();
    expect(component.selectedCount()).toBe(0);
  });

  it('shows the message of the server when an employee already has the skill', () => {
    api.save.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { changes: ['Employee 7 already has the skill CAB.'] } } })),
    );
    component.setSkill('CAB');
    component.toggle(0, true);
    component.save();
    expect(component.error()).toBe('Employee 7 already has the skill CAB.');
    expect(close).not.toHaveBeenCalled();
  });
});
