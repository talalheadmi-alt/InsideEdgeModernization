import { HttpErrorResponse } from '@angular/common/http';
import { Type, reflectComponentType } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  RedirectCommand,
  Route,
  Router,
  RouterStateSnapshot,
  UrlSegment,
  UrlSegmentGroup,
  convertToParamMap,
  provideRouter,
} from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, of, throwError } from 'rxjs';
import { NavigationService } from '../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../core/services/confirm-dialog.service';
import { DialogService } from '../../core/services/dialog.service';
import { ToastService } from '../../core/services/toast.service';
import { SetupApiService } from '../../core/setup/setup-api.service';
import { SetupTableSchema } from '../../core/setup/setup.models';
import { makeSchema } from '../../testing/setup-testing';
import { SetupTableComponent } from './setup-table/setup-table.component';
import { SETUP_DEDICATED_ROUTES, SETUP_ROUTES, SETUP_SCREEN_ROUTES, setupSchemaResolver, setupScreenMatcher, setupTableMatcher, setupTitleResolver } from './setup.routes';
import { CountriesComponent } from './tables/countries/countries.component';
import { WarehouseBinsListComponent } from './warehouse-bins/warehouse-bins-list.component';
import { WarehousesListComponent } from './warehouses/warehouses-list.component';

describe('setupTableMatcher', () => {
  const segments = (...paths: string[]) => paths.map((path) => new UrlSegment(path, {}));

  it('keeps the slashes of the API route', () => {
    const result = setupTableMatcher(segments('setup', 'automated-reports', 'code-off'));
    expect(result!.posParams!['route'].path).toBe('automated-reports/code-off');
    expect(result!.consumed.length).toBe(3);
  });

  it('ignores other URLs', () => {
    expect(setupTableMatcher(segments('setup'))).toBeNull();
    expect(setupTableMatcher(segments('profile', 'countries'))).toBeNull();
  });
});

describe('setupScreenMatcher', () => {
  const segments = (...paths: string[]) => paths.map((path) => new UrlSegment(path, {}));
  const matcher = setupScreenMatcher('automated-reports/code-off');

  it('matches its own table in any letter case and passes the lower-case API route', () => {
    expect(matcher(segments('setup', 'automated-reports', 'code-off'))!.posParams!['route'].path).toBe('automated-reports/code-off');
    expect(matcher(segments('setup', 'Automated-Reports', 'CODE-OFF'))!.posParams!['route'].path).toBe('automated-reports/code-off');
  });

  it('ignores every other URL', () => {
    expect(matcher(segments('setup', 'automated-reports'))).toBeNull();
    expect(matcher(segments('setup', 'automated-reports', 'code-off', 'extra'))).toBeNull();
    expect(matcher(segments('setup', 'automated-reports', 'shipped'))).toBeNull();
    expect(matcher(segments('reports', 'automated-reports', 'code-off'))).toBeNull();
  });
});

describe('SETUP_ROUTES', () => {
  const tableOf = (route: Route) => route.data!['setupRoute'] as string;

  it('gives every table its own screen, then falls back to the shared list page', () => {
    const tables = SETUP_SCREEN_ROUTES.map(tableOf);

    expect(tables.length).toBe(62);
    expect(new Set(tables).size).toBe(tables.length);
    expect(tables).not.toContain('warehouse-bins');
    expect(SETUP_ROUTES.slice(0, -1)).toEqual([...SETUP_DEDICATED_ROUTES, ...SETUP_SCREEN_ROUTES]);
    expect(SETUP_ROUTES[SETUP_ROUTES.length - 1].matcher).toBe(setupTableMatcher);
  });

  it('puts the entities with their own component set before the generic matcher', async () => {
    const segments = (...paths: string[]) => paths.map((path) => new UrlSegment(path, {}));
    expect(SETUP_DEDICATED_ROUTES.map(tableOf)).toEqual([
      'warehouses',
      'warehouse-bins',
      'manufacturers',
      'automated-reports/client-inventory',
      'automated-reports/client-receiving',
      'client-site-lookups',
      'client-shipping-markup',
      'employee-phone-numbers',
      'employee-skill-assignment',
      'employee-login-activity',
      'roles',
      'menus',
      'operations',
      'role-permissions',
      'role-employee-association',
      'employee-role-details',
      'vendors',
      'employees',
      'employee-sales-quota',
      'labor-codes',
      'products',
      'sites',
      'trucks',
      'zip-code-assignment',
      'shift-templates',
    ]);
    const first = (path: string) =>
      SETUP_ROUTES.find((route) => route.matcher!(segments('setup', path), new UrlSegmentGroup(segments('setup', path), {}), route));
    expect(first('warehouses')).toBe(SETUP_DEDICATED_ROUTES[0]);
    expect(first('Warehouse-Bins')).toBe(SETUP_DEDICATED_ROUTES[1]);
    expect((await first('warehouses')!.loadComponent!()) as Type<unknown>).toBe(WarehousesListComponent);
    expect((await first('warehouse-bins')!.loadComponent!()) as Type<unknown>).toBe(WarehouseBinsListComponent);
    expect(first('warehouses')!.resolve).toBeUndefined();
    const nested = SETUP_ROUTES.find((route) =>
      route.matcher!(segments('setup', 'automated-reports', 'client-inventory'), new UrlSegmentGroup(segments('setup', 'automated-reports', 'client-inventory'), {}), route),
    );
    expect(nested).toBe(SETUP_DEDICATED_ROUTES[3]);
    expect(first('client-site-lookups')).toBe(SETUP_DEDICATED_ROUTES[5]);
  });

  it('opens the employee phone, skill assignment and login activity screens in their own components', async () => {
    const segments = (...paths: string[]) => paths.map((path) => new UrlSegment(path, {}));
    const first = (path: string) =>
      SETUP_ROUTES.find((route) => route.matcher!(segments('setup', path), new UrlSegmentGroup(segments('setup', path), {}), route));

    for (const [path, selector] of [
      ['employee-phone-numbers', 'app-employee-phone-numbers-list'],
      ['Employee-Skill-Assignment', 'app-employee-skill-assignment-list'],
      ['employee-login-activity', 'app-employee-login-activity-list'],
      ['Roles', 'app-roles-list'],
      ['menus', 'app-menus-list'],
      ['operations', 'app-operations-list'],
      ['role-permissions', 'app-role-permissions'],
      ['role-employee-association', 'app-role-employee-association'],
      ['employee-role-details', 'app-employee-role-details'],
    ]) {
      const route = first(path)!;
      expect(SETUP_DEDICATED_ROUTES).toContain(route);
      expect(route.resolve).toBeUndefined();
      expect(reflectComponentType((await route.loadComponent!()) as Type<unknown>)?.selector).withContext(path).toBe(selector);
    }
  });

  it('matches each screen route to its own table only', () => {
    for (const route of SETUP_SCREEN_ROUTES) {
      const segments = ['setup', ...tableOf(route).split('/')].map((path) => new UrlSegment(path, {}));
      const match = route.matcher!(segments, new UrlSegmentGroup(segments, {}), route);
      expect(match?.posParams?.['route'].path).withContext(tableOf(route)).toBe(tableOf(route));
      expect(SETUP_SCREEN_ROUTES.filter((other) => other.matcher!(segments, new UrlSegmentGroup(segments, {}), other)).length)
        .withContext(tableOf(route))
        .toBe(1);
    }
  });

  it('loads a screen component named after each table', async () => {
    for (const route of SETUP_SCREEN_ROUTES) {
      const component = (await route.loadComponent!()) as Type<unknown>;
      expect(reflectComponentType(component)?.selector).withContext(tableOf(route)).toBe(`app-${tableOf(route).replace(/\//g, '-')}`);
    }
  });
});

describe('setup navigation', () => {
  let schema: jasmine.Spy;
  let list: jasmine.Spy;

  beforeEach(() => {
    schema = jasmine.createSpy('schema').and.callFake((route: string) => of(makeSchema({ route })));
    list = jasmine.createSpy('list').and.returnValue(of({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 0 }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter(SETUP_ROUTES),
        { provide: SetupApiService, useValue: { schema, list } },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: DialogService, useValue: { open: () => undefined } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(false) } },
      ],
    });
  });

  it('opens a table in its own screen, which shows the shared list page', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/setup/countries', CountriesComponent);
    harness.detectChanges();

    expect(harness.routeNativeElement!.querySelector('app-setup-table')).not.toBeNull();
    expect(schema).toHaveBeenCalledWith('countries');
    expect(list).toHaveBeenCalledWith('countries', jasmine.objectContaining({ page: 1 }));
  });

  it('opens the same screen when the URL differs in letter case', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/setup/Countries', CountriesComponent);

    expect(schema).toHaveBeenCalledWith('countries');
  });

  it('opens a table without its own screen in the shared list page', async () => {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/setup/brand-new-table', SetupTableComponent);
    harness.detectChanges();

    expect(schema).toHaveBeenCalledWith('brand-new-table');
    expect(list).toHaveBeenCalledWith('brand-new-table', jasmine.objectContaining({ page: 1 }));
  });
});

describe('setup resolvers', () => {
  let schema: jasmine.Spy;
  let error: jasmine.Spy;

  beforeEach(() => {
    schema = jasmine.createSpy('schema').and.returnValue(of(makeSchema()));
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SetupApiService, useValue: { schema } }],
    });
    error = spyOn(TestBed.inject(ToastService), 'error').and.returnValue(1);
  });

  function run<T>(resolver: (route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => unknown, route: string): T | undefined {
    const snapshot = { paramMap: convertToParamMap({ route }) } as ActivatedRouteSnapshot;
    let result: T | undefined;
    (TestBed.runInInjectionContext(() => resolver(snapshot, {} as RouterStateSnapshot)) as Observable<T>).subscribe((value) => (result = value));
    return result;
  }

  function redirectUrl(result: unknown): string {
    expect(result).toBeInstanceOf(RedirectCommand);
    return TestBed.inject(Router).serializeUrl((result as RedirectCommand).redirectTo);
  }

  it('resolves the schema and the page title', () => {
    expect(run<SetupTableSchema>(setupSchemaResolver, 'countries')!.title).toBe('Countries');
    expect(run<string>(setupTitleResolver, 'countries')).toBe('Countries');
    expect(schema).toHaveBeenCalledWith('countries');
  });

  it('goes back to the dashboard for unknown tables', () => {
    schema.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    expect(redirectUrl(run(setupSchemaResolver, 'nope'))).toBe('/');
    expect(error).toHaveBeenCalledWith('This setup table does not exist.');
    expect(run<string>(setupTitleResolver, 'nope')).toBe('Setup');
  });

  it('explains a missing permission', () => {
    schema.and.returnValue(throwError(() => new HttpErrorResponse({ status: 403 })));

    expect(redirectUrl(run(setupSchemaResolver, 'countries'))).toBe('/');
    expect(error).toHaveBeenCalledWith("You don't have access to this table.");
  });

  it('stays quiet when the session ended (the sign-in page explains it)', () => {
    schema.and.returnValue(throwError(() => new HttpErrorResponse({ status: 401 })));

    redirectUrl(run(setupSchemaResolver, 'countries'));
    expect(error).not.toHaveBeenCalled();
  });
});
