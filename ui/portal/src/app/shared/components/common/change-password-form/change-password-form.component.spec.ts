import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../../../core/auth/auth.service';
import { makeAuthResponse, makeUser } from '../../../../testing/auth-testing';
import { ChangePasswordFormComponent } from './change-password-form.component';

describe('ChangePasswordFormComponent', () => {
  let fixture: ComponentFixture<ChangePasswordFormComponent>;
  let changePassword: jasmine.Spy;

  function type(id: string, value: string): void {
    const input = fixture.nativeElement.querySelector(`#${id}`) as HTMLInputElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  function submit(): void {
    (fixture.nativeElement.querySelector('[data-testid="change-password-submit"]') as HTMLButtonElement).click();
    fixture.detectChanges();
  }

  beforeEach(() => {
    changePassword = jasmine.createSpy('changePassword').and.returnValue(of(makeAuthResponse()));
    TestBed.configureTestingModule({
      imports: [ChangePasswordFormComponent],
      providers: [{ provide: AuthService, useValue: { changePassword, user: signal(makeUser()) } }],
    });
    fixture = TestBed.createComponent(ChangePasswordFormComponent);
    fixture.detectChanges();
  });

  it('checks the password rules before calling the API', () => {
    type('currentPassword', 'Temp#1234');
    type('newPassword', 'weak');
    type('confirmNewPassword', 'weak');
    submit();

    expect(changePassword).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('does not meet the rules');
  });

  it('rejects a confirmation that does not match', () => {
    type('currentPassword', 'Temp#1234');
    type('newPassword', 'NewPassw0rd!');
    type('confirmNewPassword', 'Different1!');
    submit();

    expect(changePassword).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('The passwords do not match.');
  });

  it('emits the new tokens after a successful change', () => {
    const changed = jasmine.createSpy('changed');
    fixture.componentInstance.changed.subscribe(changed);
    type('currentPassword', 'Temp#1234');
    type('newPassword', 'NewPassw0rd!');
    type('confirmNewPassword', 'NewPassw0rd!');
    submit();

    expect(changePassword).toHaveBeenCalledWith({ currentPassword: 'Temp#1234', newPassword: 'NewPassw0rd!', confirmNewPassword: 'NewPassw0rd!' });
    expect(changed).toHaveBeenCalled();
  });

  it('shows the API messages on the fields', () => {
    changePassword.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { currentPassword: ['The current password is incorrect.'] } },
          }),
      ),
    );
    type('currentPassword', 'Wrong#123');
    type('newPassword', 'NewPassw0rd!');
    type('confirmNewPassword', 'NewPassw0rd!');
    submit();

    expect(fixture.nativeElement.textContent).toContain('The current password is incorrect.');
  });
});
