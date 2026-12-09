import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { NavNode } from '../../../core/navigation/menu.models';
import { MenuStatus, NavigationService } from '../../../core/navigation/navigation.service';
import { makeUser } from '../../../testing/auth-testing';
import { AppSidebarComponent, foldersAbove, isUrlActive } from './app-sidebar.component';
import { MENU_ICONS, menuIcon } from './menu-icons';

@Component({ template: '' })
class BlankComponent {}

const link = (id: string, label: string, url: string): NavNode => ({ id, label, url, children: [] });

const TREE: NavNode[] = [
  { id: 'menu-1', label: 'Admin', url: null, children: [link('menu-2', 'Countries', '/setup/countries')] },
  { id: 'menu-6', label: 'Orders', url: null, children: [link('menu-7', 'Order types', '/setup/order-types')] },
];

describe('sidebar helpers', () => {
  it('matches the current URL by path prefix', () => {
    expect(isUrlActive('/setup/countries?page=2', '/setup/countries')).toBeTrue();
    expect(isUrlActive('/setup/countries/x', '/setup/countries')).toBeTrue();
    expect(isUrlActive('/setup/countries-old', '/setup/countries')).toBeFalse();
    expect(isUrlActive('/profile', '/')).toBeFalse();
    expect(isUrlActive('/', '/')).toBeTrue();
  });

  it('finds the folders above the current page', () => {
    expect(foldersAbove(TREE, '/setup/order-types')).toEqual(['menu-6']);
    expect(foldersAbove(TREE, '/profile')).toBeNull();
  });

  it('picks a menu icon from the label', () => {
    expect(menuIcon('Reports', true)).toBe(MENU_ICONS.chart);
    expect(menuIcon('Setup', true)).toBe(MENU_ICONS.settings);
    expect(menuIcon('Admin', true)).toBe(MENU_ICONS.settings);
    expect(menuIcon('Orders', true)).toBe(MENU_ICONS.cart);
    expect(menuIcon('Stocking Codes', false)).toBe(MENU_ICONS.warehouse);
    expect(menuIcon('Departments', true)).toBe(MENU_ICONS.folder);
    expect(menuIcon('Departments', false)).toBe(MENU_ICONS.table);
  });
});

describe('AppSidebarComponent', () => {
  let fixture: ComponentFixture<AppSidebarComponent>;
  let element: HTMLElement;
  const items = signal<NavNode[]>(TREE);
  const status = signal<MenuStatus>('loaded');
  let reload: jasmine.Spy;
  let logout: jasmine.Spy;

  async function render(url: string): Promise<void> {
    await TestBed.inject(Router).navigateByUrl(url);
    fixture = TestBed.createComponent(AppSidebarComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
  }

  function folder(label: string): HTMLButtonElement {
    return element.querySelector<HTMLButtonElement>(`[data-folder="${label}"]`)!;
  }

  beforeEach(() => {
    items.set(TREE);
    status.set('loaded');
    reload = jasmine.createSpy('reload');
    logout = jasmine.createSpy('logout').and.resolveTo(undefined);
    TestBed.configureTestingModule({
      imports: [AppSidebarComponent],
      providers: [
        provideRouter([{ path: '**', component: BlankComponent }]),
        { provide: NavigationService, useValue: { items, status, reload } },
        { provide: AuthService, useValue: { user: signal(makeUser()), logout } },
      ],
    });
  });

  it('collapses and reopens a menu section', async () => {
    await render('/');
    const section = Array.from(element.querySelectorAll<HTMLButtonElement>('button[aria-expanded]')).find((button) =>
      button.textContent!.includes('Overview'),
    )!;

    section.click();
    fixture.detectChanges();
    expect(section.getAttribute('aria-expanded')).toBe('false');
    expect(element.textContent).not.toContain('My Profile');

    section.click();
    fixture.detectChanges();
    expect(element.textContent).toContain('My Profile');
  });

  it('shows the signed-in user and signs out from the footer', async () => {
    await render('/');

    expect(element.querySelector('[data-testid="sidebar-user"]')!.textContent).toContain('John Doe');
    element.querySelector<HTMLButtonElement>('[data-testid="sidebar-sign-out"]')!.click();

    expect(logout).toHaveBeenCalled();
  });

  it('shows the fixed links and the legacy menu tree', async () => {
    await render('/');

    expect(element.textContent).toContain('Dashboard');
    expect(element.textContent).toContain('My Profile');
    expect(folder('Admin')).not.toBeNull();
    expect(element.querySelector('[data-link="/setup/countries"]')).not.toBeNull();
    expect(element.querySelector('[data-testid="menu-filter"]')).toBeNull();
  });

  it('opens the folder of the current page and marks its link', async () => {
    await render('/setup/countries?page=2');

    expect(folder('Admin').getAttribute('aria-expanded')).toBe('true');
    expect(folder('Orders').getAttribute('aria-expanded')).toBe('false');
    expect(element.querySelector('[data-link="/setup/countries"]')!.getAttribute('aria-current')).toBe('page');
  });

  it('opens and closes folders', async () => {
    await render('/');
    folder('Orders').click();
    fixture.detectChanges();
    expect(folder('Orders').getAttribute('aria-expanded')).toBe('true');

    folder('Orders').click();
    fixture.detectChanges();
    expect(folder('Orders').getAttribute('aria-expanded')).toBe('false');
  });

  it('filters a long menu', async () => {
    items.set([
      ...TREE,
      ...['A', 'B', 'C', 'D', 'E'].map((name, index) => link(`menu-${10 + index}`, `Screen ${name}`, `/setup/screen-${name.toLowerCase()}`)),
    ]);
    await render('/');
    const filter = element.querySelector<HTMLInputElement>('[data-testid="menu-filter"]')!;
    filter.value = 'types';
    filter.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    const links = Array.from(element.querySelectorAll('[data-link]')).map((anchor) => anchor.getAttribute('data-link'));
    expect(links).toEqual(['/setup/order-types']);
    expect(folder('Orders').getAttribute('aria-expanded')).toBe('true');

    filter.value = 'nothing like this';
    filter.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="menu-empty"]')!.textContent).toContain('No screens match the filter.');
  });

  it('shows the full title on hover only when the label is cut off', async () => {
    await render('/');
    const tooltip = () => element.querySelector('[data-testid="menu-tooltip"]');
    const label = folder('Orders').querySelector<HTMLElement>('[data-tip-label]')!;

    label.dispatchEvent(new MouseEvent('mouseover', { bubbles: true }));
    fixture.detectChanges();
    expect(tooltip()).toBeNull();

    // Squeeze the label so its text no longer fits.
    Object.assign(label.style, { flex: 'none', width: '4px', overflow: 'hidden', whiteSpace: 'nowrap' });
    label.dispatchEvent(new MouseEvent('mouseover', { bubbles: true }));
    fixture.detectChanges();
    expect(tooltip()!.textContent!.trim()).toBe('Orders');

    label.closest('.custom-scrollbar')!.dispatchEvent(new MouseEvent('mouseleave'));
    fixture.detectChanges();
    expect(tooltip()).toBeNull();
  });

  it('offers a retry when the menu could not be loaded', async () => {
    status.set('error');
    await render('/');
    const retry = Array.from(element.querySelectorAll('button')).find((button) => button.textContent!.includes('Try again'))!;
    retry.click();

    expect(reload).toHaveBeenCalled();
  });
});
