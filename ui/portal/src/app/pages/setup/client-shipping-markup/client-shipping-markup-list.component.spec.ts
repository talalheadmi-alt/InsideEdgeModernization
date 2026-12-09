import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ClientShippingMarkupFormDialogComponent } from './client-shipping-markup-form-dialog.component';
import { ClientShippingMarkupListComponent } from './client-shipping-markup-list.component';
import { ClientShippingMarkupApiService } from './client-shipping-markup-api.service';
import { ClientShippingMarkupDto } from './client-shipping-markup.models';

const ROW: ClientShippingMarkupDto = {
  clientId: 19,
  contractCd: null,
  shipCd: 'UPS',
  markupPct: 12.5,
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'rv',
  clientName: 'AT&T',
  shipDesc: 'UPS GROUND',
};

describe('ClientShippingMarkupListComponent', () => {
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;

  async function render(): Promise<{ element: HTMLElement; component: ClientShippingMarkupListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/client-shipping-markup', ClientShippingMarkupListComponent);
    harness.detectChanges();
    return { element: harness.routeNativeElement as HTMLElement, component };
  }

  beforeEach(() => {
    level = 'Update';
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/client-shipping-markup', component: ClientShippingMarkupListComponent }]),
        { provide: ClientShippingMarkupApiService, useValue: { list: () => of({ items: [ROW], page: 1, pageSize: 25, totalCount: 1, totalPages: 1 }) } },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('shows the legacy columns and opens a row by its three key fields', async () => {
    const { element, component } = await render();
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(jasmine.arrayContaining(['Client Id', 'Contract Cd', 'Shipping Cd', 'Markup Percentage']));
    expect(element.textContent).toContain('UPS GROUND');
    component.onRowAction('open', ROW as unknown as Record<string, unknown>);
    expect(openDialog).toHaveBeenCalledWith(
      ClientShippingMarkupFormDialogComponent,
      jasmine.objectContaining({ data: { mode: 'edit', key: { clientId: 19, contractCd: null, shipCd: 'UPS' } } }),
    );
  });

  it('has no delete and is read-only with View', async () => {
    level = 'View';
    const { element, component } = await render();
    expect(component.actionsFor().map((a) => a.id)).toEqual(['open']);
    expect(element.querySelector('[data-testid="markup-add"]')).toBeNull();
  });
});
