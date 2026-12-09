import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { makeUser } from '../../../testing/auth-testing';
import { AppHeaderComponent } from './app-header.component';

describe('AppHeaderComponent', () => {
  it('has the menu search and the user menu, and no notification bell', () => {
    TestBed.configureTestingModule({
      imports: [AppHeaderComponent],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { user: signal(makeUser()), logout: jasmine.createSpy('logout') } },
        { provide: NavigationService, useValue: { search: () => [] } },
      ],
    });
    const fixture = TestBed.createComponent(AppHeaderComponent);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect(element.querySelector('app-menu-search')).not.toBeNull();
    expect(element.querySelector('app-user-dropdown')).not.toBeNull();
    expect(element.querySelector('app-notification-dropdown')).toBeNull();
    expect(element.textContent).not.toContain('Notification');
  });
});
