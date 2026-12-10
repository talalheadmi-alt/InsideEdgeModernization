import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { PRODUCT_HISTORY_COLUMNS, ProductHistoryDialogComponent } from './product-history-dialog.component';
import { ProductsApiService } from './products-api.service';
import { ProductHistoryDto } from './products.models';

const CHANGE: ProductHistoryDto = {
  lastChangedDt: '2016-10-28T18:40:08',
  lastUpdatedBy: '10473 - SMITH, ANN',
  lastUpdateDt: '2026-09-23T14:16:42',
  oldActiveInd: 'N',
  newActiveInd: 'Y',
  oldSerialInd: 'N',
  newSerialInd: 'N',
  oldProdInvTypeCd: 'INV',
  newProdInvTypeCd: 'INV',
  oldMfgListPrice: 3,
  newMfgListPrice: 2.67,
  oldBundledProdInd: 'N',
  newBundledProdInd: 'N',
  oldCountableInd: 'Y',
  newCountableInd: 'Y',
  mergedToProductId: null,
  mergedToManufId: null,
  oldTaxCdType: 'HARDWARE',
  newTaxCdType: 'HARDWARE',
  oldMaintTaxCdType: 'MTC-AGREEMENTS',
  newMaintTaxCdType: 'MTC-AGREEMENTS',
  oldProd360ConsumableInd: null,
  newProd360ConsumableInd: 'N',
};

describe('ProductHistoryDialogComponent', () => {
  let history: jasmine.Spy;

  function render(): HTMLElement {
    TestBed.configureTestingModule({
      imports: [ProductHistoryDialogComponent],
      providers: [
        { provide: ProductsApiService, useValue: { history } },
        { provide: DialogRef, useValue: { close: jasmine.createSpy('close') } },
        { provide: DIALOG_DATA, useValue: { productKey: 5, productId: '41087-2WP', productDesc: 'WALL PLATE' } },
      ],
    });
    const fixture = TestBed.createComponent(ProductHistoryDialogComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('lists the changes with the columns and captions of the legacy popup', () => {
    history = jasmine.createSpy('history').and.returnValue(of([CHANGE]));
    const element = render();

    expect(history).toHaveBeenCalledWith(5);
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers.length).toBe(22);
    expect(headers[0]).toBe('Updated By');
    expect(headers[1]).toBe('Updated Date');
    expect(headers).toContain('Merged to Manuf');
    expect(headers[21]).toBe('New ARS Consumable Ind');
    const cells = Array.from(element.querySelectorAll('[data-testid="product-history-row"] td')).map((td) => td.textContent!.trim());
    expect(cells[0]).toBe('10473 - SMITH, ANN');
    expect(cells[1]).toBe('09/23/2026 02:16 PM');
    expect(cells[8]).toBe('3.00');
    expect(cells[9]).toBe('2.67');
    expect(cells[15]).toBe('');
  });

  it('shows an empty history and a load error', () => {
    history = jasmine.createSpy('history').and.returnValue(of([]));
    expect(render().querySelector('[data-testid="product-history-empty"]')).not.toBeNull();

    TestBed.resetTestingModule();
    history = jasmine.createSpy('history').and.returnValue(throwError(() => new HttpErrorResponse({ status: 404, error: { detail: 'The record was not found.' } })));
    expect(render().querySelector('[data-testid="product-history-error"]')!.textContent).toContain('The record was not found.');
  });

  it('keeps the legacy column order', () => {
    expect(PRODUCT_HISTORY_COLUMNS.map((column) => column.label).slice(2, 6)).toEqual(['Old Active Ind', 'New Active Ind', 'Old Serial Ind', 'New Serial Ind']);
  });
});
