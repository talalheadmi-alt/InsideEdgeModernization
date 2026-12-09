import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { NavNode } from '../../../core/navigation/menu.models';
import { MenuStatus, NavigationService } from '../../../core/navigation/navigation.service';
import { AppSidebarComponent, foldersAbove, isUrlActive } from './app-sidebar.component';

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
});

describe('AppSidebarComponent', () => {
  let fixture: ComponentFixture<AppSidebarComponent>;
  let element: HTMLElement;
  const items = signal<NavNode[]>(TREE);
  const status = signal<MenuStatus>('loaded');
  let reload: jasmine.Spy;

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
    TestBed.configureTestingModule({
      imports: [AppSidebarComponent],
      providers: [
        provideRouter([{ path: '**', component: BlankComponent }]),
        { provide: NavigationService, useValue: { items, status, reload } },
      ],
    });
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

  it('offers a retry when the menu could not be loaded', async () => {
    status.set('error');
    await render('/');
    const retry = Array.from(element.querySelectorAll('button')).find((button) => button.textContent!.includes('Try again'))!;
    retry.click();

    expect(reload).toHaveBeenCalled();
  });
});
