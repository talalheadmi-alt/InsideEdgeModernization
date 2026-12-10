import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { Subject, of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { LaborCodeCommentsDialogComponent } from './labor-code-comments-dialog.component';
import {
  ANGLE_BRACKETS_MESSAGE,
  LABOR_CODE_CHARACTERS_MESSAGE,
  LaborCodeFormDialogComponent,
  LaborCodeFormDialogData,
  amountValidator,
  formatAmount,
  parseAmount,
} from './labor-code-form-dialog.component';
import { LaborCodesApiService } from './labor-codes-api.service';
import { LaborCodeDto } from './labor-codes.models';

const RECORD: LaborCodeDto = {
  laborCd: 'T-INSTALL-01',
  laborTypeCd: 'SRV',
  laborDesc: 'INSTALL A ROUTER',
  listPrice: 150,
  activeInd: 'Y',
  numOfTrips: 2,
  etc: 1.5,
  comments: 'Call the site first.',
  commonInd: 'N',
  laborClassCd: 'IN',
  restrictedInd: 'Y',
  taxCdType: 'INSTALL-NO-HDW-SALE',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
  laborTypeDesc: 'SERVICE',
  laborClassDesc: 'INSTALLATION',
  taxCdTypeDesc: 'INSTALLATION (NO HARDWARE SALE)',
  lastUpdateUserName: '1 - Admin, Sys',
};

describe('LaborCodeFormDialogComponent', () => {
  let fixture: ComponentFixture<LaborCodeFormDialogComponent>;
  let component: LaborCodeFormDialogComponent;
  let api: jasmine.SpyObj<LaborCodesApiService>;
  let close: jasmine.Spy;
  let openDialog: jasmine.Spy;

  function render(data: LaborCodeFormDialogData): HTMLElement {
    TestBed.configureTestingModule({
      imports: [LaborCodeFormDialogComponent],
      providers: [
        { provide: LaborCodesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(LaborCodeFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function fill(): void {
    component.form.patchValue({ laborCd: ' t-install-01 ', laborDesc: ' install a router', laborTypeCd: 'SRV', laborClassCd: 'IN', taxCdType: 'INSTALL-NO-HDW-SALE' });
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<LaborCodesApiService>('LaborCodesApiService', ['get', 'create', 'update', 'laborTypes', 'laborClasses', 'taxCodes']);
    api.laborTypes.and.returnValue(of([{ code: 'SRV', description: 'SERVICE' }, { code: 'SUR', description: 'SURCHARGE' }]));
    api.laborClasses.and.returnValue(of([{ code: 'IN', description: 'INSTALLATION' }]));
    api.taxCodes.and.returnValue(
      of([
        { taxCdType: 'INSTALL-NO-HDW-SALE', taxCd: 'SI020200', taxCdTypeDesc: 'INSTALLATION (NO HARDWARE SALE)' },
        { taxCdType: 'PROFESSIONAL-SVCS', taxCd: 'SP140000', taxCdTypeDesc: 'PROFESSIONAL SERVICES' },
      ]),
    );
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    close = jasmine.createSpy('close');
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
  });

  it('starts a new labor code with Active checked and the other boxes clear (legacy btnAdd_Click)', () => {
    const element = render({ mode: 'create' });
    expect(component.form.controls.activeInd.value).toBe('Y');
    expect(component.form.controls.commonInd.value).toBe('N');
    expect(component.form.controls.restrictedInd.value).toBe('N');
    expect(component.form.controls.laborCd.enabled).toBeTrue();
    expect(component.taxOptions()[0]).toEqual({ value: 'INSTALL-NO-HDW-SALE', label: 'INSTALL-NO-HDW-SALE (SI020200) - INSTALLATION (NO HARDWARE SALE)' });
    expect(element.querySelector('[data-testid="labor-code-note"]')!.textContent).toContain("'Active' check box");
    expect(element.querySelector('[data-testid="labor-code-updated-by"]')).toBeNull();
  });

  it('requires the legacy yellow fields', () => {
    render({ mode: 'create' });
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('laborCd', 'Labor Code')).toBe('Labor Code is required.');
    expect(component.errorOf('laborDesc', 'Labor Description')).toBe('Labor Description is required.');
    expect(component.errorOf('laborTypeCd', 'Labor Type Code')).toBe('Labor Type Code is required.');
    expect(component.errorOf('laborClassCd', 'Labor Class Code')).toBe('Labor Class Code is required.');
    expect(component.errorOf('taxCdType', 'Tax Code')).toBe('Tax Code is required.');
    expect(component.formError()).toBe('Check the highlighted fields.');
  });

  it('upper-cases the text and saves blank numbers as 0 like legacy SaveLabor', () => {
    render({ mode: 'create' });
    fill();
    component.save();
    expect(api.create).toHaveBeenCalledWith({
      laborCd: 'T-INSTALL-01',
      laborDesc: 'INSTALL A ROUTER',
      laborTypeCd: 'SRV',
      laborClassCd: 'IN',
      taxCdType: 'INSTALL-NO-HDW-SALE',
      listPrice: 0,
      etc: 0,
      numOfTrips: 0,
      comments: null,
      commonInd: 'N',
      restrictedInd: 'N',
      activeInd: 'Y',
    });
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: RECORD });
  });

  it('checks the legacy characters and number boxes', () => {
    render({ mode: 'create' });
    component.form.patchValue({ laborCd: 'T-T&T', laborDesc: 'A <B>', listPrice: '12345678', etc: '1.255', numOfTrips: '100' });
    component.form.markAllAsTouched();
    expect(component.errorOf('laborCd', 'Labor Code')).toBe(LABOR_CODE_CHARACTERS_MESSAGE);
    expect(component.errorOf('laborDesc', 'Labor Description')).toBe(ANGLE_BRACKETS_MESSAGE);
    expect(component.errorOf('listPrice', 'List Price')).toContain('List Price');
    expect(component.errorOf('etc', 'ETC')).toContain('ETC');
    expect(component.errorOf('numOfTrips', 'Number of Trips')).toContain('Number of Trips');
    expect(amountValidator(7)(new FormControl('$1,234,567.89'))).toBeNull();
    expect(amountValidator(7)(new FormControl('-1'))).toEqual({ amount: true });
    expect(parseAmount('$1,250.50')).toBe(1250.5);
    expect(parseAmount('.')).toBe(0);
    expect(formatAmount(150)).toBe('150.00');
    expect(formatAmount(null)).toBe('');
  });

  it('shows the stored values and updates without the code, with the row version', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', laborCd: 'T-INSTALL-01' });
    expect(api.get).toHaveBeenCalledWith('T-INSTALL-01');
    expect(component.form.controls.listPrice.value).toBe('150.00');
    expect(component.form.controls.etc.value).toBe('1.50');
    expect(component.form.controls.numOfTrips.value).toBe('2');
    expect(component.form.controls.laborCd.disabled).toBeTrue();
    component.form.controls.laborDesc.setValue('INSTALL TWO ROUTERS');
    component.save();
    const [laborCd, body] = api.update.calls.mostRecent().args;
    expect(laborCd).toBe('T-INSTALL-01');
    expect(body).toEqual(
      jasmine.objectContaining({ laborDesc: 'INSTALL TWO ROUTERS', listPrice: 150, etc: 1.5, numOfTrips: 2, comments: 'Call the site first.', restrictedInd: 'Y', rowVersion: RECORD.rowVersion }),
    );
    expect('laborCd' in body).toBeFalse();
    expect(component.conflict()).toBeTrue();
  });

  it('shows the server field errors under the fields', () => {
    api.create.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { laborCd: ['This labor code already exists.'] } } })),
    );
    render({ mode: 'create' });
    fill();
    component.save();
    expect(component.errorOf('laborCd', 'Labor Code')).toBe('This labor code already exists.');
  });

  it('keeps a stored type that is no longer active in the dropdown', () => {
    api.get.and.returnValue(of({ ...RECORD, laborTypeCd: 'EGI', laborTypeDesc: 'ENGINEERING INTERNAL' }));
    render({ mode: 'edit', laborCd: 'ENG-DESIGN-CONFIG' });
    expect(component.typeOptions().find((option) => option.value === 'EGI')?.label).toBe('EGI - ENGINEERING INTERNAL (inactive)');
    expect(component.form.controls.laborTypeCd.value).toBe('EGI');
  });

  it('edits the comments in the Comments popup', () => {
    openDialog.and.returnValue({ closed: of('Call the site first. Bring a ladder.'), close: () => undefined });
    render({ mode: 'edit', laborCd: 'T-INSTALL-01' });
    component.openComments();
    expect(openDialog.calls.mostRecent().args[0]).toBe(LaborCodeCommentsDialogComponent);
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ comments: 'Call the site first.', readOnly: false });
    expect(component.form.controls.comments.value).toBe('Call the site first. Bring a ladder.');
    expect(component.form.dirty).toBeTrue();
  });

  it('is read-only without Update', () => {
    const element = render({ mode: 'view', laborCd: 'T-INSTALL-01' });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect(element.querySelector('[data-testid="labor-code-save"]')).toBeNull();
    expect(element.textContent).toContain('1 - Admin, Sys');
    expect(element.querySelector('[data-testid="labor-code-updated-at"]')!.textContent).toContain('12/25/2024 02:05 PM');
    component.openComments();
    expect(openDialog.calls.mostRecent().args[1].data).toEqual({ comments: 'Call the site first.', readOnly: true });
  });

  it('closes when the labor code no longer exists', () => {
    api.get.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    render({ mode: 'edit', laborCd: 'GONE' });
    expect(close).toHaveBeenCalledWith({ kind: 'missing' });
  });
});
