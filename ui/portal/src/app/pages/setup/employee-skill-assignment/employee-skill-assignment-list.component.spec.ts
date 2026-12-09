import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeeSkillAddDialogComponent } from './employee-skill-add-dialog.component';
import { EmployeeSkillEditDialogComponent } from './employee-skill-edit-dialog.component';
import { EmployeeSkillAssignmentApiService } from './employee-skill-assignment-api.service';
import { EmployeeSkillAssignmentListComponent } from './employee-skill-assignment-list.component';
import { EmployeeSkillAssignment, PagedAssignments } from './employee-skill-assignment.models';

function assignment(overrides: Partial<EmployeeSkillAssignment> = {}): EmployeeSkillAssignment {
  return {
    employeeId: 7,
    employeeName: 'DOE, JOHN',
    regionDescription: 'DALLAS',
    titleDescription: 'FIELD TECH',
    employeeTypeCode: 'TECH',
    city: 'DALLAS',
    state: 'TX',
    zip: '75001',
    consultantIndicator: 'N',
    phone: '9495551234',
    phoneMask: '(000) 000-0000',
    skillCode: 'CAB',
    skillDescription: 'CABLING',
    skillActiveIndicator: 'Y',
    proficiency: 1.5,
    dispatchZoneDescription: 'NORTH',
    startDate: '2026-03-01T00:00:00',
    endDate: null,
    lastUpdateUserId: 1,
    lastUpdateDate: '2026-01-01T08:00:00',
    rowVersion: 'AAAAAAAAB9E=',
    ...overrides,
  };
}

function page(items: EmployeeSkillAssignment[]): PagedAssignments {
  return { items, page: 1, pageSize: 50, totalCount: items.length, totalPages: 1 };
}

describe('EmployeeSkillAssignmentListComponent', () => {
  let api: jasmine.SpyObj<EmployeeSkillAssignmentApiService>;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let level: PermissionLevel;

  async function render(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: EmployeeSkillAssignmentListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/employee-skill-assignment', EmployeeSkillAssignmentListComponent);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<EmployeeSkillAssignmentApiService>('EmployeeSkillAssignmentApiService', [
      'assignments',
      'candidates',
      'save',
      'searchByLastName',
      'employee',
      'skills',
      'proficiencies',
      'employeeTypes',
      'regions',
      'dispatchZones',
    ]);
    api.assignments.and.returnValue(of(page([assignment(), assignment({ skillCode: 'FB ', skillDescription: 'FIBER', proficiency: 3 })])));
    api.save.and.returnValue(of({ added: 0, updated: 0, deleted: 1 }));
    api.searchByLastName.and.returnValue(of([{ employeeId: 7, lastName: 'DOE', firstName: 'JOHN', employeeTypeDescription: 'TECHNICIAN', activeIndicator: 'Y' }]));
    api.employee.and.returnValue(of({ employeeId: 7, lastName: 'DOE', firstName: 'JOHN', activeIndicator: 'Y' }));
    api.skills.and.returnValue(of([{ code: 'CAB', description: 'CABLING', activeIndicator: 'Y' }]));
    api.proficiencies.and.returnValue(of([{ value: 1, label: '1.0' }]));
    api.employeeTypes.and.returnValue(of([{ code: 'TECH', description: 'TECHNICIAN' }]));
    api.regions.and.returnValue(of([{ region: 4, description: 'DALLAS' }]));
    api.dispatchZones.and.returnValue(of([{ dispatchZone: 12, description: 'NORTH' }]));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/employee-skill-assignment', component: EmployeeSkillAssignmentListComponent }]),
        { provide: EmployeeSkillAssignmentApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('asks for the employee id before retrieving by id', async () => {
    const { harness, element } = await render();
    element.querySelector<HTMLButtonElement>('[data-testid="retrieve"]')!.click();
    harness.detectChanges();
    expect(api.assignments).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="skills-error"]')!.textContent).toContain('Please Enter Employee ID.');
  });

  it('shows the legacy columns, the proficiency as 1.5 and the phone in the mask', async () => {
    const { harness, element, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    expect(api.assignments).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 7, employeeType: undefined, page: 1, pageSize: 50 }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(
      jasmine.arrayContaining(['Emp Id', 'Employee Name', 'Region', 'Cons?', 'Phone', 'Employee Skill', 'Emp Skill Desc', 'Code Active?', 'Emp Skill Proficiency', 'Dispatch Zone', 'Start Date', 'End Date']),
    );
    expect(element.textContent).toContain('(949) 555-1234');
    expect(element.textContent).toContain('1.5');
    expect(element.querySelector('[data-testid="total"]')!.textContent).toContain('Total: 2');
    expect(element.querySelector('[data-testid="employee-name"]')!.textContent).toContain('DOE, JOHN');
  });

  it('searches all employees of a zone, region and type (default TECH) for one skill', async () => {
    const { component } = await render();
    component.setMode('all');
    component.setSelect('dispatchZone', '12');
    component.setSelect('region', '4');
    component.setSelect('skillCode', 'CAB');
    component.retrieve();

    expect(api.assignments).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: undefined, employeeType: 'TECH', dispatchZone: 12, region: 4, skillCode: 'CAB' }));
  });

  it('picking a last name retrieves that employee', async () => {
    const { component } = await render();
    component.setMode('lastName');
    component.pickMatch('7');
    expect(component.mode()).toBe('id');
    expect(component.employeeName()).toBe('DOE, JOHN');
    expect(api.assignments).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 7 }));
  });

  it('opens Add with the search of the list and Edit with the skill and the proficiencies', async () => {
    const { harness, component } = await render();
    component.setMode('all');
    component.retrieve();
    harness.detectChanges();

    component.add();
    expect(openDialog).toHaveBeenCalledWith(
      EmployeeSkillAddDialogComponent,
      jasmine.objectContaining({ data: jasmine.objectContaining({ filter: jasmine.objectContaining({ employeeType: 'TECH' }) }) }),
    );
    component.onRowAction('open', { employeeId: 7, skillCode: 'CAB' });
    expect(openDialog).toHaveBeenCalledWith(
      EmployeeSkillEditDialogComponent,
      jasmine.objectContaining({ data: jasmine.objectContaining({ mode: 'edit', assignment: jasmine.objectContaining({ skillCode: 'CAB' }) }) }),
    );
  });

  it('deletes the ticked skills with the row versions read, after a confirmation', async () => {
    const { harness, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    component.deleteSelected();
    expect(component.error()).toBe('Please select row to delete');
    expect(confirm).not.toHaveBeenCalled();

    component.toggle({ employeeId: 7, skillCode: 'CAB' }, true);
    component.deleteSelected();
    expect(confirm).toHaveBeenCalled();
    expect(api.save).toHaveBeenCalledWith({ changes: [{ mode: 'D', employeeId: 7, skillCode: 'CAB', rowVersion: 'AAAAAAAAB9E=' }] });
  });

  it('selects and unselects every row of the page', async () => {
    const { harness, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    component.toggleAll();
    expect(component.selectedCount()).toBe(2);
    expect(component.pageSelected()).toBeTrue();
    component.toggleAll();
    expect(component.selectedCount()).toBe(0);
  });

  it('is read-only with View only', async () => {
    level = 'View';
    const { harness, element, component } = await render();
    component.onEmployeeIdInput({ target: { value: '7' } } as unknown as Event);
    component.retrieve();
    harness.detectChanges();

    expect(element.querySelector('[data-testid="add-skills"]')).toBeNull();
    expect(element.querySelector('[data-testid="delete-selected"]')).toBeNull();
    expect(component.actionsFor().map((a) => a.label)).toEqual(['View']);
    component.add();
    component.deleteSelected();
    component.onRowAction('delete', { employeeId: 7, skillCode: 'CAB' });
    expect(openDialog).not.toHaveBeenCalled();
    expect(api.save).not.toHaveBeenCalled();
  });
});
