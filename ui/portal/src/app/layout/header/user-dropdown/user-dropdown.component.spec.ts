import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { makeUser } from '../../../testing/auth-testing';
import { UserDropdownComponent } from './user-dropdown.component';

describe('UserDropdownComponent', () => {
  let fixture: ComponentFixture<UserDropdownComponent>;
  let logout: jasmine.Spy;

  beforeEach(() => {
    logout = jasmine.createSpy('logout').and.resolveTo(undefined);
    TestBed.configureTestingModule({
      imports: [UserDropdownComponent],
      providers: [provideRouter([]), { provide: AuthService, useValue: { user: signal(makeUser()), logout } }],
    });
    fixture = TestBed.createComponent(UserDropdownComponent);
    fixture.detectChanges();
  });

  it('shows the signed-in user with initials instead of a photo', () => {
    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelector('[data-testid="user-name"]')!.textContent).toContain('John Doe');
    expect(element.querySelector('[data-testid="user-initials"]')!.textContent!.trim()).toBe('JD');
    expect(element.querySelector('img[src*="owner"]')).toBeNull();
  });

  it('signs out from the menu', () => {
    const element: HTMLElement = fixture.nativeElement;
    (element.querySelector('button.dropdown-toggle') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(element.textContent).toContain('jdoe@acuative.com');
    expect(element.textContent).not.toContain('Account settings');
    (element.querySelector('[data-testid="sign-out"]') as HTMLButtonElement).click();

    expect(logout).toHaveBeenCalled();
  });
});
