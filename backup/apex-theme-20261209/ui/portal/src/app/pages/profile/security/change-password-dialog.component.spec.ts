import { DialogRef } from '@angular/cdk/dialog';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { AuthService } from '../../../core/auth/auth.service';
import { ChangePasswordFormComponent } from '../../../shared/components/common/change-password-form/change-password-form.component';
import { makeAuthResponse, makeUser } from '../../../testing/auth-testing';
import { ChangePasswordDialogComponent } from './change-password-dialog.component';

describe('ChangePasswordDialogComponent', () => {
  let fixture: ComponentFixture<ChangePasswordDialogComponent>;
  let close: jasmine.Spy;

  beforeEach(() => {
    close = jasmine.createSpy('close');
    TestBed.configureTestingModule({
      imports: [ChangePasswordDialogComponent],
      providers: [
        { provide: DialogRef, useValue: { close } },
        { provide: AuthService, useValue: { changePassword: jasmine.createSpy('changePassword'), user: signal(makeUser()) } },
      ],
    });
    fixture = TestBed.createComponent(ChangePasswordDialogComponent);
    fixture.detectChanges();
  });

  function form(): ChangePasswordFormComponent {
    return fixture.debugElement.query(By.directive(ChangePasswordFormComponent)).componentInstance as ChangePasswordFormComponent;
  }

  it('hosts the shared form with a Cancel button and no empty footer', () => {
    expect(fixture.nativeElement.textContent).toContain('Cancel');
    expect(fixture.nativeElement.querySelector('.border-t.hidden')).not.toBeNull();
  });

  it('closes with true after the password was changed', () => {
    form().changed.emit(makeAuthResponse());
    expect(close).toHaveBeenCalledWith(true);
  });

  it('closes without a result when cancelled', () => {
    form().cancelled.emit();
    expect(close).toHaveBeenCalledWith();
  });
});
