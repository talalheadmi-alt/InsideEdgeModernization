import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { CopyRolesDialogComponent, copiedMessage } from './copy-roles-dialog.component';
import { EmployeeRoleDetailsApiService } from './employee-role-details-api.service';
import { EmployeeRoles } from './employee-role-details.models';

const FROM: EmployeeRoles = { employeeId: 7, employeeName: 'ADMIN, SYS', roles: [{ roleId: 1, roleName: 'Administrator', activeInd: 'Y' }] };

describe('CopyRolesDialogComponent', () => {
  let fixture: ComponentFixture<CopyRolesDialogComponent>;
  let component: CopyRolesDialogComponent;
  let api: jasmine.SpyObj<EmployeeRoleDetailsApiService>;
  let close: jasmine.Spy;

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeeRoleDetailsApiService>('EmployeeRoleDetailsApiService', ['employee', 'copyRoles', 'searchEmployees']);
    api.employee.and.returnValue(of({ employeeId: 8, employeeName: 'DOE, JOHN', roles: [] }));
    api.copyRoles.and.returnValue(of({ toEmployeeId: 8, added: 1, alreadyAssigned: 0 }));
    close = jasmine.createSpy('close');
    TestBed.configureTestingModule({
      imports: [CopyRolesDialogComponent],
      providers: [
        { provide: EmployeeRoleDetailsApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { from: FROM } },
      ],
    });
    fixture = TestBed.createComponent(CopyRolesDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('refuses the same employee and copies to the chosen one', () => {
    component.pick(7);
    expect(component.error()).toBe('Choose a different employee to copy the roles to.');
    expect(api.employee).not.toHaveBeenCalled();

    component.pick(8);
    expect(component.target()?.employeeName).toBe('DOE, JOHN');
    component.copy();
    expect(api.copyRoles).toHaveBeenCalledWith(7, 8);
    expect(close).toHaveBeenCalledWith({ kind: 'copied', result: { toEmployeeId: 8, added: 1, alreadyAssigned: 0 }, toEmployeeName: 'DOE, JOHN' });
  });

  it('words the result like legacy message 1078', () => {
    expect(copiedMessage({ toEmployeeId: 8, added: 1, alreadyAssigned: 2 })).toBe('Role Copied for the Emp ID : 8. 2 role(s) were already assigned.');
  });
});
