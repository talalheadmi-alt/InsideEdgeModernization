import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ToastService } from '../../../core/services/toast.service';
import { EmployeeLoginActivityApiService } from './employee-login-activity-api.service';
import { LoginActivityEmployee } from './employee-login-activity.models';
import { CONFIRM_RESET_MESSAGE, NO_EMAIL_MESSAGE, ResetPasswordDialogComponent } from './reset-password-dialog.component';

const EMPLOYEE: LoginActivityEmployee = {
  employeeId: 7,
  employeeName: 'DOE, JOHN',
  emailAddress: 'jdoe@acuative.com',
  activeIndicator: 'Y',
  lastUpdateDate: '2026-01-01T08:00:00',
  lastUpdateUserId: 1,
};

describe('ResetPasswordDialogComponent', () => {
  let fixture: ComponentFixture<ResetPasswordDialogComponent>;
  let component: ResetPasswordDialogComponent;
  let api: jasmine.SpyObj<EmployeeLoginActivityApiService>;
  let toasts: jasmine.SpyObj<ToastService>;
  let close: jasmine.Spy;

  function render(employee: LoginActivityEmployee = EMPLOYEE): void {
    TestBed.configureTestingModule({
      imports: [ResetPasswordDialogComponent],
      providers: [
        { provide: EmployeeLoginActivityApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { employee } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(ResetPasswordDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<EmployeeLoginActivityApiService>('EmployeeLoginActivityApiService', ['resetPassword']);
    api.resetPassword.and.returnValue(of({ employeeId: 7, emailAddress: 'jdoe@acuative.com' }));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'warning', 'error']);
    close = jasmine.createSpy('close');
  });

  it('asks the legacy confirmation and shows the employee and the address, never a password', () => {
    render();
    const text = (fixture.nativeElement as HTMLElement).textContent!;
    expect(text).toContain(CONFIRM_RESET_MESSAGE);
    expect(text).toContain('DOE, JOHN (7)');
    expect(text).toContain('jdoe@acuative.com');
    expect(api.resetPassword).not.toHaveBeenCalled();
  });

  it('resets after the confirmation and reports where the password was sent', () => {
    render();
    component.confirm();
    expect(api.resetPassword).toHaveBeenCalledOnceWith(7);
    expect(toasts.success).toHaveBeenCalledWith('Password is sent to jdoe@acuative.com.');
    expect(close).toHaveBeenCalledWith({ kind: 'reset', result: { employeeId: 7, emailAddress: 'jdoe@acuative.com' } });
  });

  it('cancels without calling the API', () => {
    render();
    component.cancel();
    expect(close).toHaveBeenCalledWith();
    expect(api.resetPassword).not.toHaveBeenCalled();
  });

  it('cannot reset an employee without an email address', () => {
    render({ ...EMPLOYEE, emailAddress: null });
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="reset-no-email"]')!.textContent).toContain(NO_EMAIL_MESSAGE);
    component.confirm();
    expect(api.resetPassword).not.toHaveBeenCalled();
  });

  it('shows the server message and stays open on a failure', () => {
    api.resetPassword.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 503, error: { code: 'login_activity.email_failed', detail: 'The temporary password was set, but the email could not be sent. Try again.' } })),
    );
    render();
    component.confirm();
    expect(component.error()).toContain('The temporary password was set, but the email could not be sent. Try again.');
    expect(close).not.toHaveBeenCalled();
    expect(toasts.success).not.toHaveBeenCalled();
  });
});
