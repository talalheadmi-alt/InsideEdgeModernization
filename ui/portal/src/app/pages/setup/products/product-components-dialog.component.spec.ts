import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { ComponentLine, ProductComponentsDialogComponent, ProductComponentsDialogData } from './product-components-dialog.component';
import { ProductsApiService } from './products-api.service';
import { ProductComponentsDto, ProductDto, ProductPartCandidate } from './products.models';

const KIT = {
  productKey: 7,
  productId: 'KIT-100',
  manufId: 139,
  productDesc: 'STORE KIT',
  prodInvTypeCd: 'INV',
  serialInd: 'N',
  mfgListPrice: 250,
  lastCost: 0,
  commissionBaseAmt: 0,
  countableInd: 'N',
  activeInd: 'Y',
  comments: 'KIT FOR STORES',
  bundledProdInd: 'Y',
  prod360ConsumableInd: 'Y',
  enteredBy: 1,
  enteredDt: '2020-01-01T00:00:00',
  lastUpdateUserId: 1,
  lastUpdateDt: '2026-01-01T00:00:00',
  rowVersion: 'AAAAAAAACQE=',
  manufName: 'ACME',
  hasComponents: true,
} as ProductDto;

const DATA: ProductComponentsDto = {
  product: KIT,
  parts: [
    { productId: 'PART-A', manufId: 141, productDesc: 'CABLE', manufShortName: 'BLKBOX', mfgListPrice: 5, qty: 1, lastUpdateUserId: 1, lastUpdateDt: '2026-01-01T00:00:00', rowVersion: 'rvA' },
    { productId: 'PART-B', manufId: 141, productDesc: 'PLATE', manufShortName: 'BLKBOX', mfgListPrice: 0, qty: 2, lastUpdateUserId: 1, lastUpdateDt: '2026-01-01T00:00:00', rowVersion: 'rvB' },
  ],
  hasAssemblyTransfers: true,
};

const PART_C: ProductPartCandidate = { productId: 'PART-C', manufId: 141, productDesc: 'JACK', manufName: 'BLACK BOX', manufShortName: 'BLKBOX', mfgListPrice: 3 };

describe('ProductComponentsDialogComponent', () => {
  let fixture: ComponentFixture<ProductComponentsDialogComponent>;
  let component: ProductComponentsDialogComponent;
  let api: jasmine.SpyObj<ProductsApiService>;
  let close: jasmine.Spy;

  function render(data: Partial<ProductComponentsDialogData> = {}): HTMLElement {
    TestBed.configureTestingModule({
      imports: [ProductComponentsDialogComponent],
      providers: [
        { provide: ProductsApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { productKey: 7, permission: 'Update', ...data } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ProductComponentsDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function typeQuantity(line: ComponentLine, value: string): void {
    const input = document.createElement('input');
    input.value = value;
    component.onQuantity(line, { target: input } as unknown as Event);
  }

  beforeEach(() => {
    close = jasmine.createSpy('close');
    api = jasmine.createSpyObj<ProductsApiService>('ProductsApiService', ['components', 'saveComponents', 'componentParts']);
    api.components.and.returnValue(of(DATA));
    api.saveComponents.and.returnValue(of({ ...DATA, product: { ...KIT, comments: 'NEW KIT', rowVersion: 'AAAAAAAACQI=' } }));
    api.componentParts.and.returnValue(of([PART_C]));
  });

  it('lists the component parts and warns about assembly transfers (legacy 20511)', () => {
    const element = render();
    expect(api.components).toHaveBeenCalledWith(7);
    expect(element.querySelectorAll('[data-testid="product-component-row"]').length).toBe(2);
    expect(element.querySelector('[data-testid="product-components-assembly"]')).not.toBeNull();
    expect((element.querySelector('[data-testid="product-components-comments"]') as HTMLTextAreaElement).value).toBe('KIT FOR STORES');
    expect(element.textContent).toContain('No list price');
  });

  it('shows the comments of the product form when it opens from the form', () => {
    render({ comments: 'EDITED IN THE FORM' });
    expect(component.comments()).toBe('EDITED IN THE FORM');
    expect(component.dirty()).toBeFalse();
    expect(component.buildRequest().comments).toBeUndefined();
  });

  it('adds active parts but not the bundle itself or a part already listed', () => {
    render();
    expect(component.canAdd({ ...PART_C, productId: 'KIT-100', manufId: 139 })).toBeFalse();
    expect(component.canAdd({ ...PART_C, productId: 'part-a' })).toBeFalse();
    component.add(PART_C);
    expect(component.lines().map((line) => line.productId)).toEqual(['PART-A', 'PART-B', 'PART-C']);
    expect(component.lines()[2].qty).toBe('');
    expect(component.dirty()).toBeTrue();
  });

  it('checks the quantities like the legacy grid before saving', () => {
    render();
    component.add(PART_C);
    typeQuantity(component.lines()[0], '0');
    component.save();
    expect(api.saveComponents).not.toHaveBeenCalled();
    expect(component.errors()).toEqual(['Component part 1: the quantity must be greater than 0.', 'Component part 3: enter the quantity.']);
    typeQuantity(component.lines()[1], '12x34567');
    expect(component.lines()[1].qty).toBe('123456');
  });

  it('saves every line, the removed lines and the changed comments, then returns the saved product', () => {
    render();
    typeQuantity(component.lines()[0], '3');
    component.remove(component.lines()[1]);
    component.add(PART_C);
    typeQuantity(component.lines()[1], '5');
    const textarea = document.createElement('textarea');
    textarea.value = 'NEW <KIT>';
    component.onComments({ target: textarea } as unknown as Event);

    component.save();

    expect(api.saveComponents).toHaveBeenCalledWith(7, {
      rowVersion: KIT.rowVersion,
      parts: [
        { productId: 'PART-A', manufId: 141, qty: 3, originalProductId: 'PART-A', originalManufId: 141, rowVersion: 'rvA' },
        { productId: 'PART-C', manufId: 141, qty: 5 },
      ],
      removed: [{ productId: 'PART-B', manufId: 141, rowVersion: 'rvB' }],
      comments: 'NEW KIT',
    });
    expect(component.dirty()).toBeFalse();
    component.requestClose();
    expect(close).toHaveBeenCalledWith({ product: jasmine.objectContaining({ comments: 'NEW KIT', rowVersion: 'AAAAAAAACQI=' }) });
  });

  it('shows a conflict and the line errors of the server', () => {
    api.saveComponents.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render();
    component.save();
    expect(component.conflict()).toBeTrue();

    api.saveComponents.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { parts: ['Component part 2: the product ID is not an active product of the manufacturer.'] } },
          }),
      ),
    );
    component.save();
    expect(component.errors()).toEqual(['Component part 2: the product ID is not an active product of the manufacturer.']);
  });

  it('searches active parts once two letters are typed', fakeAsync(() => {
    render();
    const input = document.createElement('input');
    input.value = 'p';
    component.onSearch({ target: input } as unknown as Event);
    tick(300);
    expect(api.componentParts).not.toHaveBeenCalled();
    input.value = 'pa';
    component.onSearch({ target: input } as unknown as Event);
    tick(300);
    expect(api.componentParts).toHaveBeenCalledWith('PA');
    expect(component.candidates()).toEqual([PART_C]);
  }));

  it('is read-only with the View permission', () => {
    const element = render({ permission: 'View' });
    expect(element.querySelector('[data-testid="product-components-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="product-components-search"]')).toBeNull();
    expect(element.querySelector('[data-testid="product-component-remove"]')).toBeNull();
    component.requestClose();
    expect(close).toHaveBeenCalledWith(undefined);
  });
});
