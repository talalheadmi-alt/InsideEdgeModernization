import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { ProductComponentsDialogComponent } from './product-components-dialog.component';
import { ProductFormDialogComponent, ProductFormDialogData } from './product-form-dialog.component';
import { cleanDescription, cleanProductId, defaultMaintenanceTaxCode, listPriceProblem, taxCodeLabel } from './product-form.rules';
import { ProductsApiService } from './products-api.service';
import { ProductDto, ProductOptions } from './products.models';

const TAX_CODES = [
  { taxCdType: 'HARDWARE', taxCd: 'P0000000', taxCdTypeDesc: 'HARDWARE SALES' },
  { taxCdType: 'MTC-AGREEMENTS', taxCd: 'SM020200', taxCdTypeDesc: 'MAINTENANCE AGREEMENTS' },
];

const RECORD: ProductDto = {
  productKey: 100,
  productId: 'CABLE-10M',
  manufId: 141,
  productDesc: 'CABLE ASSY 10 METER',
  prodInvTypeCd: 'INV',
  stockingCd: 'INV',
  prodClassCd: null,
  serialInd: 'N',
  mfgListPrice: 30,
  lastCost: 22.6,
  commissionBaseAmt: 0,
  countableInd: 'N',
  activeInd: 'Y',
  comments: 'KEEP DRY',
  bundledProdInd: 'N',
  taxCdType: 'HARDWARE',
  maintTaxCdType: 'MTC-AGREEMENTS',
  prod360ConsumableInd: 'Y',
  enteredBy: 11005,
  enteredDt: '2011-03-09T22:16:00',
  lastUpdateUserId: 10473,
  lastUpdateDt: '2026-09-23T14:16:42',
  rowVersion: 'AAAAAAAACQE=',
  manufName: 'BLACK BOX',
  enteredByName: '11005 - JONES, BOB',
  lastUpdateUserName: '10473 - SMITH, ANN',
  hasComponents: false,
};

describe('ProductFormDialogComponent', () => {
  let fixture: ComponentFixture<ProductFormDialogComponent>;
  let component: ProductFormDialogComponent;
  let api: jasmine.SpyObj<ProductsApiService>;
  let close: jasmine.Spy;
  let openDialog: jasmine.Spy;
  let options: ProductOptions;

  function render(data: ProductFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [ProductFormDialogComponent],
      providers: [
        { provide: ProductsApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
        { provide: AuthService, useValue: { user: () => ({ employeeId: 7, fullName: 'Doe, John' }) } },
      ],
    });
    fixture = TestBed.createComponent(ProductFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function fill(): void {
    component.form.patchValue({
      productId: 'cable-20m',
      manufId: 141,
      productDesc: 'cable assy',
      mfgListPrice: '45.50',
      stockingCd: 'INV',
      taxCdType: 'HARDWARE',
      prodInvTypeCd: 'INV',
    });
  }

  beforeEach(() => {
    options = { componentsPermission: 'Update', commentsPermission: 'View', serialIndicatorPermission: 'Update' };
    api = jasmine.createSpyObj<ProductsApiService>('ProductsApiService', [
      'get',
      'create',
      'update',
      'delete',
      'manufacturers',
      'productClasses',
      'stockingCodes',
      'inventoryTypes',
      'taxCodes',
      'options',
    ]);
    api.manufacturers.and.returnValue(of([{ manufId: 141, manufName: 'BLACK BOX', manufShortName: 'BLKBOX' }]));
    api.productClasses.and.returnValue(of([{ code: 'CON', description: 'CONSUMABLES' }]));
    api.stockingCodes.and.returnValue(of([{ code: 'INV', description: 'INVENTORY' }]));
    api.inventoryTypes.and.returnValue(of([{ code: 'INV', description: 'FULLY TRACKED' }]));
    api.taxCodes.and.returnValue(of(TAX_CODES));
    api.options.and.callFake(() => of(options));
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of({ ...RECORD, productKey: 200, productId: 'CABLE-20M' }));
    api.update.and.returnValue(of(RECORD));
    api.delete.and.returnValue(of(undefined));
    close = jasmine.createSpy('close');
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
  });

  it('starts a new product like the legacy New button', () => {
    const element = render({ mode: 'create' });
    const v = component.form.getRawValue();
    expect([v.activeInd, v.serialInd, v.countableInd, v.bundledProdInd, v.prod360ConsumableInd]).toEqual(['Y', 'Y', 'N', 'N', 'Y']);
    expect(v.maintTaxCdType).toBe('MTC-AGREEMENTS');
    expect(element.querySelector('[data-testid="product-entered-by"]')!.textContent).toBe('7 - Doe, John');
    expect(element.querySelector('[data-testid="product-last-cost"]')!.textContent).toBe('$0.00');
    expect(element.querySelector('[data-testid="product-delete"]')).toBeNull();
    expect(element.querySelector('[data-testid="product-open-history"]')).toBeNull();
  });

  it('requires the legacy mandatory fields of a new product, not the maintenance tax code', () => {
    render({ mode: 'create' });
    component.form.controls.maintTaxCdType.setValue('');
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('productId', 'Product ID')).toBe('Product ID is required.');
    expect(component.errorOf('manufId', 'Manufacturer')).toBe('Manufacturer is required.');
    expect(component.errorOf('productDesc', 'Product Desc')).toBe('Product Desc is required.');
    expect(component.errorOf('mfgListPrice', 'Manufacturer List Price')).toBe('Manufacturer List Price is required.');
    expect(component.errorOf('stockingCd', 'Stocking Code')).toBe('Stocking Code is required.');
    expect(component.errorOf('taxCdType', 'Tax Code')).toBe('Tax Code is required.');
    expect(component.errorOf('prodInvTypeCd', 'Inventory Tracking')).toBe('Inventory Tracking is required.');
    expect(component.errorOf('maintTaxCdType', 'Maintenance Tax Code')).toBeNull();
  });

  it('checks two characters, the list price and the characters the legacy boxes remove', () => {
    render({ mode: 'create' });
    fill();
    component.form.patchValue({ productId: 'A', productDesc: 'B', mfgListPrice: '-1' });
    component.form.markAllAsTouched();
    expect(component.errorOf('productId', 'Product ID')).toBe('Product ID must have at least 2 characters.');
    expect(component.errorOf('productDesc', 'Product Desc')).toBe('Product Desc must have at least 2 characters.');
    expect(component.errorOf('mfgListPrice', 'Manufacturer List Price')).toBe('Manufacturer List Price cannot be negative.');
    expect(listPriceProblem('12345678')).toBe('digits');
    expect(listPriceProblem('1.234')).toBe('digits');
    expect(listPriceProblem('$1,234,567.89')).toBeNull();
    expect(cleanProductId(`ab"&'<>c`)).toBe('ABC');
    expect(cleanDescription('cable <10m>')).toBe('CABLE 10M');
    expect(taxCodeLabel(TAX_CODES[1])).toBe('MTC-AGREEMENTS (SM020200) - MAINTENANCE AGREEMENTS');
    expect(defaultMaintenanceTaxCode(TAX_CODES)).toBe('MTC-AGREEMENTS');
  });

  it('creates the product with upper-case text and stays open on the saved product', () => {
    render({ mode: 'create' });
    fill();
    component.save();
    expect(api.create).toHaveBeenCalledWith({
      productId: 'CABLE-20M',
      manufId: 141,
      productDesc: 'CABLE ASSY',
      prodClassCd: null,
      mfgListPrice: 45.5,
      stockingCd: 'INV',
      taxCdType: 'HARDWARE',
      maintTaxCdType: 'MTC-AGREEMENTS',
      prodInvTypeCd: 'INV',
      comments: null,
      activeInd: 'Y',
      serialInd: 'Y',
      countableInd: 'N',
      bundledProdInd: 'N',
      prod360ConsumableInd: 'Y',
    });
    expect(component.mode()).toBe('edit');
    expect(component.record()!.productKey).toBe(200);
    expect(close).not.toHaveBeenCalled();
    component.requestClose();
    expect(close).toHaveBeenCalledWith({ kind: 'saved' });
  });

  it('changes Serial Ind only with the field permission and keeps Bundled Product while there are parts', () => {
    options = { ...options, serialIndicatorPermission: 'View' };
    const element = render({ mode: 'edit', productKey: 100 });
    expect(component.form.controls.serialInd.disabled).toBeTrue();
    expect(element.querySelector('[data-testid="product-serial-locked"]')).not.toBeNull();

    TestBed.resetTestingModule();
    options = { ...options, serialIndicatorPermission: 'Update' };
    api.get.and.returnValue(of({ ...RECORD, bundledProdInd: 'Y', hasComponents: true }));
    render({ mode: 'edit', productKey: 100 });
    expect(component.form.controls.serialInd.enabled).toBeTrue();
    expect(component.form.controls.bundledProdInd.disabled).toBeTrue();
  });

  it('updates with the row version, needs the maintenance tax code and shows a conflict', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', productKey: 100 });
    expect(component.form.controls.mfgListPrice.value).toBe('30.00');
    component.form.controls.maintTaxCdType.setValue('');
    component.save();
    expect(component.errorOf('maintTaxCdType', 'Maintenance Tax Code')).toBe('Maintenance Tax Code is required.');
    expect(api.update).not.toHaveBeenCalled();

    component.form.controls.maintTaxCdType.setValue('MTC-AGREEMENTS');
    component.form.controls.productDesc.setValue('cable assy 10m black');
    component.save();
    expect(api.update).toHaveBeenCalledWith(100, jasmine.objectContaining({ productDesc: 'CABLE ASSY 10M BLACK', rowVersion: RECORD.rowVersion }));
    expect(component.conflict()).toBeTrue();
  });

  it('shows the server rules under their fields', () => {
    api.update.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { serialInd: ['Serial Ind cannot be changed: the product is on an RMA.'] } },
          }),
      ),
    );
    render({ mode: 'edit', productKey: 100 });
    component.form.controls.serialInd.setValue('Y');
    component.save();
    expect(component.errorOf('serialInd', 'Serial Ind')).toContain('cannot be changed');
  });

  it('deletes after the confirmation, or shows why the product was not deleted', () => {
    render({ mode: 'edit', productKey: 100 });
    component.deleteProduct();
    expect(api.delete).toHaveBeenCalledWith(100, RECORD.rowVersion);
    expect(close).toHaveBeenCalledWith({ kind: 'deleted' });

    close.calls.reset();
    api.delete.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'product.in_use', detail: 'The product was not deleted: it is on an RMA.' } })),
    );
    component.deleteProduct();
    expect(component.formError()).toBe('The product was not deleted: it is on an RMA.');
    expect(close).not.toHaveBeenCalled();
  });

  it('opens Components of a bundled product with the form comments and takes the saved product back', () => {
    const closed = new Subject<unknown>();
    openDialog.and.returnValue({ closed, close: () => undefined });
    api.get.and.returnValue(of({ ...RECORD, bundledProdInd: 'Y' }));
    const element = render({ mode: 'edit', productKey: 100 });
    component.form.controls.productDesc.setValue('EDITED DESC');
    component.form.controls.productDesc.markAsDirty();
    fixture.detectChanges();

    (element.querySelector('[data-testid="product-open-components"]') as HTMLButtonElement).click();
    expect(openDialog.calls.mostRecent().args[0]).toBe(ProductComponentsDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ productKey: 100, permission: 'Update', comments: 'KEEP DRY' });

    closed.next({ product: { ...RECORD, bundledProdInd: 'Y', comments: 'NEW KIT', rowVersion: 'AAAAAAAACQI=' } });
    expect(component.record()!.rowVersion).toBe('AAAAAAAACQI=');
    expect(component.form.controls.comments.value).toBe('NEW KIT');
    expect(component.form.controls.productDesc.value).toBe('EDITED DESC');
  });

  it('is read-only without Update', () => {
    const element = render({ mode: 'view', productKey: 100 });
    fixture.detectChanges();
    expect(component.form.disabled).toBeTrue();
    expect(api.options).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="product-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="product-delete"]')).toBeNull();
    expect(element.textContent).toContain('10473 - SMITH, ANN');
    expect(element.querySelector('[data-testid="product-entered-dt"]')!.textContent).toBe('03/09/2011 10:16 PM');
    expect(element.querySelector('[data-testid="product-open-history"]')).not.toBeNull();
  });
});
