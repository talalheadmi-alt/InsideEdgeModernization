import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthApiService } from '../../../core/auth/auth-api.service';
import { FORGOT_PASSWORD_CONFIRMATION, ForgotPasswordComponent } from './forgot-password.component';

describe('ForgotPasswordComponent', () => {
  let fixture: ComponentFixture<ForgotPasswordComponent>;
  let forgotPassword: jasmine.Spy;

  function request(value: string): void {
    const input = fixture.nativeElement.querySelector('#employeeId') as HTMLInputElement;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    (fixture.nativeElement.querySelector('button[type="submit"]') as HTMLButtonElement).click();
    fixture.detectChanges();
  }

  beforeEach(() => {
    forgotPassword = jasmine.createSpy('forgotPassword').and.returnValue(of(undefined));
    TestBed.configureTestingModule({
      imports: [ForgotPasswordComponent],
      providers: [provideRouter([]), { provide: AuthApiService, useValue: { forgotPassword } }],
    });
    fixture = TestBed.createComponent(ForgotPasswordComponent);
    fixture.detectChanges();
  });

  it('sends the employee ID and shows the same confirmation for every answer', () => {
    request('12345');
    expect(forgotPassword).toHaveBeenCalledWith(12345);
    expect(fixture.nativeElement.textContent).toContain(FORGOT_PASSWORD_CONFIRMATION);
  });

  it('accepts digits only', () => {
    request('abc');
    expect(forgotPassword).not.toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('digits only');
  });

  it('explains the rate limit', () => {
    forgotPassword.and.returnValue(throwError(() => new HttpErrorResponse({ status: 429 })));
    request('12345');
    expect(fixture.nativeElement.textContent).toContain('Too many requests');
  });
});
