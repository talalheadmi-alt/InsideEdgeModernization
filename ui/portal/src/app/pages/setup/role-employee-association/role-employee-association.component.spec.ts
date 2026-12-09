import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { RoleEmployeeAssociationApiService } from './role-employee-association-api.service';
import { REMOVE_SELF_MESSAGE, RoleEmployeeAssociationComponent, diffMembers } from './role-employee-association.component';
import { RoleEmployee, employeeLabel } from './role-employee-association.models';

const ME: RoleEmployee = { employeeId: 7, firstName: 'Sys', lastName: 'Admin', employeeTypeCode: 'OFFC', employeeTitleCode: 'ADM', activeIndicator: 'Y' };
const DOE: RoleEmployee = { employeeId: 8, firstName: 'John', lastName: 'Doe', employeeTypeCode: 'TECH', employeeTitleCode: 'ENG', activeIndicator: 'Y' };
const ROE: RoleEmployee = { employeeId: 9, firstName: 'Jane', lastName: 'Roe', employeeTypeCode: 'TECH', employeeTitleCode: 'ENG', activeIndicator: 'Y' };

describe('RoleEmployeeAssociationComponent', () => {
  let fixture: ComponentFixture<RoleEmployeeAssociationComponent>;
  let component: RoleEmployeeAssociationComponent;
  let api: jasmine.SpyObj<RoleEmployeeAssociationApiService>;
  let confirm: jasmine.Spy;
  let level: PermissionLevel;

  function render(): void {
    TestBed.configureTestingModule({
      imports: [RoleEmployeeAssociationComponent],
      providers: [
        provideRouter([]),
        { provide: RoleEmployeeAssociationApiService, useValue: api },
        { provide: AuthService, useValue: { user: () => ({ employeeId: 7 }) } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
    fixture = TestBed.createComponent(RoleEmployeeAssociationComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<RoleEmployeeAssociationApiService>('RoleEmployeeAssociationApiService', ['roles', 'employees', 'save', 'employeeTypes', 'employeeTitles']);
    api.roles.and.returnValue(of([{ roleId: 1, roleName: 'Administrator', activeInd: 'Y' }]));
    api.employees.and.returnValue(of({ roleId: 1, roleName: 'Administrator', members: [ME], available: [DOE, ROE] }));
    api.employeeTypes.and.returnValue(of([{ code: 'TECH', description: 'TECHNICIAN' }]));
    api.employeeTitles.and.returnValue(of([{ code: 'ENG', description: 'ENGINEER' }]));
    api.save.and.returnValue(of({ added: 1, removed: 0 }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
  });

  it('loads the first role and shows the legacy list text', () => {
    render();
    expect(api.employees).toHaveBeenCalledWith(1, '', '');
    expect(employeeLabel(DOE)).toBe('8--John Doe--TECH--ENG');
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="available-list"]')!.textContent).toContain('8--John Doe--TECH--ENG');
  });

  it('moves employees and saves only the difference', () => {
    render();
    component.toggle('available', 8);
    component.add();
    expect(component.members().map((e) => e.employeeId)).toEqual([7, 8]);
    component.remove(true);
    component.add(true);
    expect(component.pending()).toEqual({ add: [8, 9], remove: [] });
    component.save();
    expect(confirm).not.toHaveBeenCalled();
    expect(api.save).toHaveBeenCalledWith(1, { add: [8, 9], remove: [] });
    expect(diffMembers([ME, DOE], [DOE, ROE])).toEqual({ add: [9], remove: [7] });
  });

  it('asks before you remove yourself (the API also refuses to lock you out)', () => {
    confirm.and.returnValue(of(false));
    render();
    component.toggle('members', 7);
    component.remove();
    component.save();
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: REMOVE_SELF_MESSAGE }));
    expect(api.save).not.toHaveBeenCalled();
  });

  it('filters by employee type with the first type picked', () => {
    render();
    component.setFilterBy('type');
    expect(api.employees).toHaveBeenCalledWith(1, 'type', 'TECH');
  });

  it('is read-only with View only', () => {
    level = 'View';
    render();
    component.toggle('available', 8);
    component.add();
    expect(component.dirty()).toBeFalse();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="save"]')).toBeNull();
  });
});
