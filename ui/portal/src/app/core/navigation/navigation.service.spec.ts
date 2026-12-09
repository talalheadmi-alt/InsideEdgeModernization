import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { makeUser } from '../../testing/auth-testing';
import { AuthStatus, AuthenticatedUser } from '../auth/auth.models';
import { AuthService } from '../auth/auth.service';
import { MenuApiService } from './menu-api.service';
import { MenuNode } from './menu.models';
import { NavigationService, cleanMenuLabel, filterTree, flattenMenu, pruneMenu, screenUrl, searchMenu } from './navigation.service';

function node(menuId: number, displayName: string, overrides: Partial<MenuNode> = {}): MenuNode {
  return { menuId, menuName: displayName.toLowerCase(), displayName, level: 'View', setupRoute: null, children: [], ...overrides };
}

/** Admin (folder, no permission of its own) > Countries, a report without a web screen and an empty folder; Orders is a screen and a folder. */
const TREE: MenuNode[] = [
  node(1, 'Admin', {
    level: 'None',
    children: [
      node(2, 'Countries', { setupRoute: 'countries' }),
      node(3, 'Legacy report'),
      node(4, 'Empty folder', { level: 'None', children: [node(5, 'Old screen')] }),
    ],
  }),
  node(6, 'Orders', { setupRoute: 'orders', children: [node(7, 'Order types', { setupRoute: 'order-types' })] }),
];

describe('menu helpers', () => {
  it('links setup tables and hand-built screens', () => {
    expect(screenUrl(node(1, 'Countries', { setupRoute: 'countries' }))).toBe('/setup/countries');
    expect(screenUrl(node(2, 'Order Entry'), { 'order entry': '/orders/new' })).toBe('/orders/new');
    expect(screenUrl(node(3, 'Legacy report'), {})).toBeNull();
  });

  it('keeps items with a web screen and the folders above them', () => {
    expect(pruneMenu(TREE, {})).toEqual([
      {
        id: 'menu-1',
        label: 'Admin',
        url: null,
        children: [{ id: 'menu-2', label: 'Countries', url: '/setup/countries', children: [] }],
      },
      {
        id: 'menu-6',
        label: 'Orders',
        url: null,
        children: [
          { id: 'menu-6-self', label: 'Orders', url: '/setup/orders', children: [] },
          { id: 'menu-7', label: 'Order types', url: '/setup/order-types', children: [] },
        ],
      },
    ]);
  });

  it('searches links by label and folder', () => {
    const index = flattenMenu(pruneMenu(TREE, {}));
    expect(index.map((item) => [item.label, item.path])).toEqual([
      ['Countries', ['Admin']],
      ['Orders', ['Orders']],
      ['Order types', ['Orders']],
    ]);
    expect(searchMenu(index, 'admin count').map((item) => item.url)).toEqual(['/setup/countries']);
    expect(searchMenu(index, 'orders').length).toBe(2);
    expect(searchMenu(index, '   ')).toEqual([]);
    expect(searchMenu(index, 'o', 1).length).toBe(1);
  });

  it('strips the WinForms shortcut marker from labels', () => {
    expect(cleanMenuLabel('&Maintain')).toBe('Maintain');
    expect(cleanMenuLabel('Pro&grams')).toBe('Programs');
    expect(cleanMenuLabel('R&&D')).toBe('R&D');
    expect(cleanMenuLabel(' Plain ')).toBe('Plain');
  });

  it('shows and searches the cleaned labels of folders, own screens and links', () => {
    const tree = pruneMenu(
      [node(1, '&Maintain', { level: 'None', children: [node(2, 'Pro&grams', { setupRoute: 'programs', children: [node(3, 'R&&D', { setupRoute: 'rd' })] })] })],
      {},
    );
    expect(tree[0].label).toBe('Maintain');
    expect(tree[0].children[0].label).toBe('Programs');
    expect(tree[0].children[0].children.map((child) => child.label)).toEqual(['Programs', 'R&D']);
    const index = flattenMenu(tree);
    expect(searchMenu(index, 'programs').map((item) => item.url)).toEqual(['/setup/programs', '/setup/rd']);
    expect(searchMenu(index, 'maintain r&d').map((item) => item.url)).toEqual(['/setup/rd']);
  });

  it('filters the tree and keeps the folders of the matches', () => {
    const tree = pruneMenu(TREE, {});
    expect(filterTree(tree, 'types').map((folder) => [folder.label, folder.children.map((child) => child.label)])).toEqual([['Orders', ['Order types']]]);
    // A matching folder keeps all of its children.
    expect(filterTree(tree, 'admin')[0].children.length).toBe(1);
    expect(filterTree(tree, '')).toBe(tree);
  });
});

describe('NavigationService', () => {
  const status = signal<AuthStatus>('signedOut');
  const user = signal<AuthenticatedUser | null>(null);
  let menu: jasmine.Spy;

  beforeEach(() => {
    status.set('signedOut');
    user.set(null);
    menu = jasmine.createSpy('menu').and.returnValue(of({ items: TREE }));
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: { status, user } },
        { provide: MenuApiService, useValue: { menu } },
      ],
    });
  });

  it('loads the menu once per signed-in user and clears it on sign-out', () => {
    const navigation = TestBed.inject(NavigationService);
    TestBed.tick();
    expect(menu).not.toHaveBeenCalled();

    status.set('signedIn');
    user.set(makeUser());
    TestBed.tick();
    expect(menu).toHaveBeenCalledTimes(1);
    expect(navigation.status()).toBe('loaded');
    expect(navigation.items().map((item) => item.label)).toEqual(['Admin', 'Orders']);
    expect(navigation.trailFor('countries')).toEqual([{ label: 'Admin' }]);
    expect(navigation.trailFor('unknown')).toEqual([{ label: 'Setup' }]);
    expect(navigation.search('countr').length).toBe(1);

    // A refreshed session of the same employee keeps the menu.
    user.set(makeUser());
    TestBed.tick();
    expect(menu).toHaveBeenCalledTimes(1);

    status.set('signedOut');
    user.set(null);
    TestBed.tick();
    expect(navigation.items()).toEqual([]);
    expect(navigation.status()).toBe('idle');
  });

  it('reports a load error and loads again on reload', () => {
    menu.and.returnValues(throwError(() => new Error('down')), of({ items: TREE }));
    const navigation = TestBed.inject(NavigationService);
    status.set('signedIn');
    user.set(makeUser());
    TestBed.tick();
    expect(navigation.status()).toBe('error');

    navigation.reload();
    expect(navigation.status()).toBe('loaded');
    expect(navigation.items().length).toBe(2);
  });
});
