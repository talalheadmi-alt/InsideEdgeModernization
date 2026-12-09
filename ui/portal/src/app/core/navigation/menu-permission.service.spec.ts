import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { AuthenticatedUser, PermissionLevel } from '../auth/auth.models';
import { AuthService } from '../auth/auth.service';
import { makeUser } from '../../testing/auth-testing';
import { MenuApiService } from './menu-api.service';
import { MenuPermissionService, levelOfMenu } from './menu-permission.service';
import { MenuNode } from './menu.models';

function node(menuName: string, level: PermissionLevel, children: MenuNode[] = []): MenuNode {
  return { menuId: Math.floor(Math.random() * 1e6), menuName, displayName: menuName, level, setupRoute: null, children };
}

const TREE = [node('Setup', 'None', [node('Warehouse', 'Update'), node('WareHouse Bin', 'View')])];

describe('levelOfMenu', () => {
  it('finds a nested item by name in any letter case', () => {
    expect(levelOfMenu(TREE, 'warehouse')).toBe('Update');
    expect(levelOfMenu(TREE, 'WareHouse Bin')).toBe('View');
    expect(levelOfMenu(TREE, 'Missing')).toBe('None');
  });
});

describe('MenuPermissionService', () => {
  let menu: jasmine.Spy;
  const user = signal<AuthenticatedUser | null>(null);

  beforeEach(() => {
    user.set(makeUser());
    menu = jasmine.createSpy('menu').and.returnValue(of({ items: TREE }));
    TestBed.configureTestingModule({
      providers: [
        { provide: MenuApiService, useValue: { menu } },
        { provide: AuthService, useValue: { user } },
      ],
    });
    TestBed.tick();
  });

  it('loads the menu once per user', () => {
    const service = TestBed.inject(MenuPermissionService);
    TestBed.tick();
    const levels: PermissionLevel[] = [];
    service.levelOf('Warehouse').subscribe((level) => levels.push(level));
    service.levelOf('WareHouse Bin').subscribe((level) => levels.push(level));
    expect(levels).toEqual(['Update', 'View']);
    expect(menu).toHaveBeenCalledTimes(1);

    user.set(makeUser({ employeeId: 999 }));
    TestBed.tick();
    service.levelOf('Warehouse').subscribe();
    expect(menu).toHaveBeenCalledTimes(2);
  });

  it('falls back to View when the menu cannot be loaded', () => {
    menu.and.returnValue(throwError(() => new Error('down')));
    const service = TestBed.inject(MenuPermissionService);
    let level: PermissionLevel | undefined;
    service.levelOf('Warehouse').subscribe((value) => (level = value));
    expect(level).toBe('View');
  });
});
