import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { OperationFormDialogComponent } from './operation-form-dialog.component';
import { OperationsApiService } from './operations-api.service';
import { OperationsListComponent, filterOperations } from './operations-list.component';
import { OperationDto } from './operations.models';

function operation(overrides: Partial<OperationDto>): OperationDto {
  return {
    operId: 900,
    menuId: 106,
    menuName: 'Sites',
    operName: 'SiteDelete',
    activeInd: 'Y',
    lastUpdateUserId: 1,
    lastUpdateDt: '2024-12-25T14:05:00',
    rowVersion: 'rv',
    isMenuOperation: false,
    ...overrides,
  };
}

describe('OperationsListComponent', () => {
  let level: PermissionLevel;
  let openDialog: jasmine.Spy;
  let confirm: jasmine.Spy;
  let api: jasmine.SpyObj<OperationsApiService>;

  async function render(): Promise<{ element: HTMLElement; component: OperationsListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/operations', OperationsListComponent);
    harness.detectChanges();
    return { element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<OperationsApiService>('OperationsApiService', ['list', 'delete']);
    api.list.and.returnValue(of([operation({}), operation({ operId: 128, operName: 'Sites', isMenuOperation: true })]));
    api.delete.and.returnValue(of(undefined));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/operations', component: OperationsListComponent }]),
        { provide: OperationsApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'error']) },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('shows the legacy columns and can hide the menus own operations', async () => {
    const { element } = await render();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(jasmine.arrayContaining(['Oper Id', 'Menu Name', 'Oper Name', 'Active']));
    const all = [operation({}), operation({ operId: 128, isMenuOperation: true })];
    expect(filterOperations(all, '', false).map((o) => o.operId)).toEqual([900]);
    expect(filterOperations(all, 'sites', true).length).toBe(2);
  });

  it('cannot delete a menu operation; deletes the others after a confirmation', async () => {
    const { component } = await render();
    expect(component.actionsFor({ isMenuOperation: true }).find((a) => a.id === 'delete')!.disabled).toBeTrue();
    component.onRowAction('delete', { operId: 128 });
    expect(confirm).not.toHaveBeenCalled();
    component.onRowAction('delete', { operId: 900 });
    expect(api.delete).toHaveBeenCalledWith(900);
  });

  it('opens read-only without Update', async () => {
    level = 'View';
    const { element, component } = await render();
    expect(element.querySelector('[data-testid="operations-add"]')).toBeNull();
    component.onRowAction('open', { operId: 900 });
    expect(openDialog).toHaveBeenCalledWith(OperationFormDialogComponent, jasmine.objectContaining({ data: { mode: 'view', operId: 900 } }));
  });
});
