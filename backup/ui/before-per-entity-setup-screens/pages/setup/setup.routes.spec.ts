import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  RedirectCommand,
  Router,
  RouterStateSnapshot,
  UrlSegment,
  convertToParamMap,
  provideRouter,
} from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { ToastService } from '../../core/services/toast.service';
import { SetupApiService } from '../../core/setup/setup-api.service';
import { SetupTableSchema } from '../../core/setup/setup.models';
import { makeSchema } from '../../testing/setup-testing';
import { setupSchemaResolver, setupTableMatcher, setupTitleResolver } from './setup.routes';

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
