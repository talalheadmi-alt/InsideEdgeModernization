import { TestBed } from '@angular/core/testing';
import { convertToParamMap, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { PagedResult } from '../../../core/setup/setup.models';
import { ProductCommentsDialogComponent } from './product-comments-dialog.component';
import { ProductComponentsDialogComponent } from './product-components-dialog.component';
import { ProductFormDialogComponent } from './product-form-dialog.component';
import { ProductHistoryDialogComponent } from './product-history-dialog.component';
import { ProductsListComponent, readProductListState, toProductQueryParams } from './products-list.component';
import { ProductsApiService } from './products-api.service';
import { ProductListItem, ProductOptions } from './products.models';

function row(overrides: Partial<ProductListItem>): ProductListItem {
  return {
    productKey: 100,
    productId: 'CABLE-10M',
    manufId: 141,
    productDesc: 'CABLE ASSY 10 METER',
    manufName: 'BLACK BOX',
    manufShortName: 'BLKBOX',
    prodClassCd: 'CON',
    stockingCd: 'INV',
    prodInvTypeCd: 'INV',
    serialInd: 'N',
    countableInd: 'N',
    bundledProdInd: 'N',
    activeInd: 'Y',
    mfgListPrice: 30,
    lastUpdateDt: '2026-09-23T14:16:42',
    ...overrides,
  };
}

function page(items: ProductListItem[]): PagedResult<ProductListItem> {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('ProductsListComponent', () => {
  let list: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;
  let options: ProductOptions;

  async function render(url = '/setup/products'): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement };
  }

  function component(harness: RouterTestingHarness): ProductsListComponent {
    return harness.routeDebugElement!.componentInstance as ProductsListComponent;
  }

  beforeEach(() => {
    level = 'Update';
    options = { componentsPermission: 'Update', commentsPermission: 'View', serialIndicatorPermission: 'Update' };
    list = jasmine.createSpy('list').and.returnValue(of(page([row({}), row({ productKey: 101, productId: 'KIT-100', bundledProdInd: 'Y', activeInd: 'N' })])));
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/products', component: ProductsListComponent }]),
        {
          provide: ProductsApiService,
          useValue: { list, options: () => of(options), productClasses: () => of([{ code: 'CON', description: 'CONSUMABLES' }]) },
        },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('loads active and inactive products, paged on the server, with the legacy captions', async () => {
    const { element } = await render();
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, pageSize: 25, searchBy: 'productId', search: undefined, activeOnly: undefined }));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toContain('Product ID');
    expect(headers).toContain('Product Desc');
    expect(headers).toContain('Manuf Name');
    expect(headers).toContain('Manuf ID');
    expect(headers).toContain('Manuf Short Name');
    expect(headers).toContain('Bundled Ind');
    expect(element.textContent).toContain('CABLE-10M');
    expect(element.textContent).toContain('BLACK BOX');
    expect(element.textContent).toContain('BLKBOX');
  });

  it('searches by the legacy mode of the URL', async () => {
    await render('/setup/products?by=productDesc&q=CABLE&active=1');
    expect(list).toHaveBeenCalledWith(jasmine.objectContaining({ searchBy: 'productDesc', search: 'CABLE', activeOnly: true }));
  });

  it('does not search with fewer characters than the legacy screen', async () => {
    const { element } = await render('/setup/products?q=A');
    expect(list).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="products-search-error"]')!.textContent).toContain('Enter at least 2 characters of the Product ID.');
  });

  it('offers Components for bundled products and the popups by sub-form permission', async () => {
    const { harness } = await render();
    const screen = component(harness);
    expect(screen.actionsFor(row({}) as unknown as Record<string, unknown>).map((a) => a.id)).toEqual(['open', 'comments', 'history']);
    expect(screen.actionsFor(row({ bundledProdInd: 'Y' }) as unknown as Record<string, unknown>).map((a) => a.id)).toEqual([
      'open',
      'components',
      'comments',
      'history',
    ]);
  });

  it('hides the popups the user has no sub-form permission for', async () => {
    options = { componentsPermission: 'None', commentsPermission: 'None', serialIndicatorPermission: 'None' };
    const { harness } = await render();
    expect(component(harness).actionsFor(row({ bundledProdInd: 'Y' }) as unknown as Record<string, unknown>).map((a) => a.id)).toEqual(['open', 'history']);
  });

  it('opens the product form and the popups', async () => {
    const { harness } = await render();
    const screen = component(harness);
    const kit = row({ productKey: 101, productId: 'KIT-100', bundledProdInd: 'Y' }) as unknown as Record<string, unknown>;
    screen.onRowAction('open', kit);
    screen.onRowAction('components', kit);
    screen.onRowAction('comments', kit);
    screen.onRowAction('history', kit);
    expect(openDialog.calls.argsFor(0)[0]).toBe(ProductFormDialogComponent);
    expect(openDialog.calls.argsFor(0)[1].data).toEqual({ mode: 'edit', productKey: 101 });
    expect(openDialog.calls.argsFor(1)[0]).toBe(ProductComponentsDialogComponent);
    expect(openDialog.calls.argsFor(1)[1].data).toEqual({ productKey: 101, permission: 'Update' });
    expect(openDialog.calls.argsFor(2)[0]).toBe(ProductCommentsDialogComponent);
    expect(openDialog.calls.argsFor(2)[1].data).toEqual({ productKey: 101, productId: 'KIT-100', productDesc: 'CABLE ASSY 10 METER', permission: 'View' });
    expect(openDialog.calls.argsFor(3)[0]).toBe(ProductHistoryDialogComponent);
  });

  it('shows New Product only with Update and opens products read-only otherwise', async () => {
    level = 'View';
    const { harness, element } = await render();
    expect(element.querySelector('[data-testid="products-add"]')).toBeNull();
    component(harness).onRowAction('open', row({}) as unknown as Record<string, unknown>);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ mode: 'view', productKey: 100 });
  });

  it('keeps the list state in the URL', () => {
    const state = readProductListState(convertToParamMap({ by: 'containedPhrase', q: 'TELCO', page: '3', size: '50', sort: '-mfgListPrice', active: '1' }));
    expect(state).toEqual({ page: 3, pageSize: 50, searchBy: 'containedPhrase', search: 'TELCO', sortBy: 'mfgListPrice', desc: true, activeOnly: true });
    expect(toProductQueryParams(state)).toEqual({ page: 3, size: 50, by: 'containedPhrase', q: 'TELCO', sort: '-mfgListPrice', active: '1' });
    expect(readProductListState(convertToParamMap({ by: 'vendor', sort: 'comments' }))).toEqual(
      jasmine.objectContaining({ searchBy: 'productId', sortBy: null, activeOnly: false }),
    );
  });
});
