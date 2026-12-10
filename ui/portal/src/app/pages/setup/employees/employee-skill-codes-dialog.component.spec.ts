import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeeSkillCodesDialogComponent, SKILL_REQUIRED_MESSAGE, duplicateSkillMessage } from './employee-skill-codes-dialog.component';
import { EmployeesApiService } from './employees-api.service';
import { EmployeeSkill, EmployeeTabDialogData } from './employees.models';

const SKILL: EmployeeSkill = {
  skillCode: 'ELE',
  skillDescription: 'ELECTRICAL',
  skillActiveIndicator: 'Y',
  proficiency: 1,
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-01-01T10:00:00',
  rowVersion: 'AAAAAAAAB9E=',
};

describe('EmployeeSkillCodesDialogComponent', () => {
  let fixture: ComponentFixture<EmployeeSkillCodesDialogComponent>;
  let component: EmployeeSkillCodesDialogComponent;
  let api: jasmine.SpyObj<EmployeesApiService>;

  function render(data: Partial<EmployeeTabDialogData> = {}): HTMLElement {
    TestBed.configureTestingModule({
      imports: [EmployeeSkillCodesDialogComponent],
      providers: [
        { provide: EmployeesApiService, useValue: api },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: { employeeId: 7, name: '7 - DOE, JOHN', canUpdate: true, ...data } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(EmployeeSkillCodesDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeesApiService>('EmployeesApiService', ['skillsOf', 'skills', 'proficiencies', 'addSkill', 'updateSkill', 'removeSkill']);
    api.skillsOf.and.returnValue(of([SKILL]));
    api.skills.and.returnValue(
      of([
        { code: 'ELE', description: 'ELECTRICAL', activeIndicator: 'Y' },
        { code: 'NET', description: 'NETWORK', activeIndicator: 'Y' },
        { code: 'OLD', description: 'OLD SKILL', activeIndicator: 'N' },
      ]),
    );
    api.proficiencies.and.returnValue(
      of([0.5, 1, 1.5, 2, 2.5, 3].map((value) => ({ value, label: value.toFixed(1) }))),
    );
    api.addSkill.and.returnValue(of(SKILL));
    api.updateSkill.and.returnValue(of(SKILL));
    api.removeSkill.and.returnValue(of(undefined));
  });

  it('lists the skills with the legacy captions and offers only active skills the employee does not have', () => {
    const element = render();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers.slice(0, 3)).toEqual(['Skill Code', 'Skill Description', 'Proficiency']);
    expect(element.textContent).toContain('ELECTRICAL');
    expect(component.proficiency(SKILL)).toBe('1.0');
    expect(component.addOptions().map((o) => o.value)).toEqual(['NET']);
  });

  it('adds a skill with proficiency 1.0 by default', () => {
    render();
    component.add();
    expect(component.addError()).toBe(SKILL_REQUIRED_MESSAGE);
    component.pickAddProficiency('2.5');
    component.pickAddSkill('NET');
    expect(component.addProficiency()).toBe('1.0');
    component.add();
    expect(api.addSkill).toHaveBeenCalledWith(7, { skillCode: 'NET', proficiency: 1 });
  });

  it('refuses a skill the employee already has (legacy 811)', () => {
    render();
    component.pickAddSkill('ELE');
    component.add();
    expect(component.addError()).toBe(duplicateSkillMessage('ELE'));
    expect(api.addSkill).not.toHaveBeenCalled();
  });

  it('changes the skill and the proficiency of a row with its row version', () => {
    render();
    component.startEdit(SKILL);
    expect(component.editOptions(SKILL).map((o) => o.value)).toEqual(['ELE', 'NET']);
    component.pickEditProficiency('2.0');
    component.saveEdit(SKILL);
    expect(api.updateSkill).toHaveBeenCalledWith(7, 'ELE', { skillCode: 'ELE', proficiency: 2, rowVersion: SKILL.rowVersion });
    component.startEdit(SKILL);
    component.pickEditSkill('NET');
    expect(component.editProficiency()).toBe('1.0');
  });

  it('deletes with the row version and reloads after a conflict', () => {
    render();
    component.remove(SKILL);
    expect(api.removeSkill).toHaveBeenCalledWith(7, 'ELE', SKILL.rowVersion);
    api.updateSkill.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    api.skillsOf.calls.reset();
    component.startEdit(SKILL);
    component.saveEdit(SKILL);
    expect(api.skillsOf).toHaveBeenCalled();
    expect(component.error()).toContain('changed by another user');
  });

  it('is read-only without Update', () => {
    const element = render({ canUpdate: false });
    expect(element.querySelector('[data-testid="skills-add-form"]')).toBeNull();
    expect(element.querySelector('[data-testid="skill-edit"]')).toBeNull();
    component.remove(SKILL);
    expect(api.removeSkill).not.toHaveBeenCalled();
  });
});
