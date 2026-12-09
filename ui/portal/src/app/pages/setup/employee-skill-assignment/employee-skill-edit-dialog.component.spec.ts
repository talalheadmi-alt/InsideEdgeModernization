import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeeSkillEditDialogComponent, SkillEditDialogData } from './employee-skill-edit-dialog.component';
import { EmployeeSkillAssignmentApiService } from './employee-skill-assignment-api.service';
import { EmployeeSkillAssignment } from './employee-skill-assignment.models';
import { END_BEFORE_START_MESSAGE } from './employee-skill-assignment.rules';

const ASSIGNMENT: EmployeeSkillAssignment = {
  employeeId: 7,
  employeeName: 'DOE, JOHN',
  skillCode: 'CAB',
  skillDescription: 'CABLING',
  skillActiveIndicator: 'Y',
  proficiency: 1.5,
  startDate: '2026-03-01T00:00:00',
  endDate: null,
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-01-01T08:00:00',
  rowVersion: 'AAAAAAAAB9E=',
};

describe('EmployeeSkillEditDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeSkillEditDialogComponent>;
  let component: EmployeeSkillEditDialogComponent;
  let api: jasmine.SpyObj<EmployeeSkillAssignmentApiService>;
  let close: jasmine.Spy;

  function render(mode: SkillEditDialogData['mode'] = 'edit'): void {
    const data: SkillEditDialogData = {
      mode,
      assignment: ASSIGNMENT,
      proficiencies: [
        { value: 1, label: '1.0' },
        { value: 1.5, label: '1.5' },
        { value: 2, label: '2.0' },
      ],
    };
    TestBed.configureTestingModule({
      imports: [EmployeeSkillEditDialogComponent],
      providers: [
        { provide: EmployeeSkillAssignmentApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(EmployeeSkillEditDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeeSkillAssignmentApiService>('EmployeeSkillAssignmentApiService', ['save']);
    api.save.and.returnValue(of({ added: 0, updated: 1, deleted: 0 }));
    close = jasmine.createSpy('close');
  });

  it('starts with the proficiency and dates of the skill', () => {
    render();
    expect(component.form.controls.proficiency.value).toBe('1.5');
    expect(component.form.controls.startDate.value).toBe('2026-03-01T00:00:00');
    expect(component.form.controls.endDate.value).toBeNull();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="skill-name"]')!.textContent).toContain('CAB - CABLING');
  });

  it('saves an update with the row version read', () => {
    render();
    component.setProficiency('2');
    component.form.controls.endDate.setValue('2026-09-01T00:00:00');
    component.save();
    expect(api.save).toHaveBeenCalledWith({
      changes: [{ mode: 'U', employeeId: 7, skillCode: 'CAB', proficiency: 2, startDate: '2026-03-01T00:00:00', endDate: '2026-09-01T00:00:00', rowVersion: ASSIGNMENT.rowVersion }],
    });
    expect(close).toHaveBeenCalledWith({ kind: 'saved' });
  });

  it('rejects an end date before the start date (equal dates are fine)', () => {
    render();
    component.form.controls.endDate.setValue('2026-02-01T00:00:00');
    component.save();
    expect(component.errorOf('endDate')).toBe(END_BEFORE_START_MESSAGE);
    expect(api.save).not.toHaveBeenCalled();

    component.form.controls.endDate.setValue('2026-03-01T00:00:00');
    component.save();
    expect(api.save).toHaveBeenCalled();
  });

  it('rejects dates outside the smalldatetime range', () => {
    render();
    component.form.controls.startDate.setValue('1899-12-31T00:00:00');
    component.form.controls.endDate.setValue('2080-01-01T00:00:00');
    component.save();
    expect(component.errorOf('startDate')).toBe('Enter a date between 01/01/1900 and 06/06/2079.');
    expect(component.errorOf('endDate')).toBe('Enter a date between 01/01/1900 and 06/06/2079.');
    expect(api.save).not.toHaveBeenCalled();
  });

  it('clears a date by sending null', () => {
    render();
    component.form.controls.startDate.setValue(null);
    component.save();
    expect(api.save).toHaveBeenCalledWith({ changes: [jasmine.objectContaining({ startDate: null, endDate: null })] });
  });

  it('shows the server messages of the change and a conflict with a reload', () => {
    api.save.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { 'changes[0].EndDate': ['End Date should be greater than Start Date.'] } } })),
    );
    render();
    component.save();
    expect(component.errorOf('endDate')).toBe('End Date should be greater than Start Date.');

    api.save.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    // Editing the field clears the server message.
    component.form.controls.endDate.setValue('2026-09-01T00:00:00');
    component.save();
    expect(component.conflict()).toBeTrue();
    component.reload();
    expect(close).toHaveBeenCalledWith({ kind: 'reload' });
  });

  it('is read-only in view mode', () => {
    render('view');
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="skill-save"]')).toBeNull();
    component.save();
    expect(api.save).not.toHaveBeenCalled();
  });
});
