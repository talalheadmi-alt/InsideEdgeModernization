import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { LaborCodesApiService } from './labor-codes-api.service';
import { LaborRateDto, LaborRateSheet, SubFormPermission } from './labor-codes.models';
import { DISCARD_RATES_MESSAGE, LaborRatesDialogComponent, STANDARD_RATES_QUESTION } from './labor-rates-dialog.component';
import { RatePart } from './labor-rates.rules';

function fullRates(): LaborRateDto[] {
  const rates: LaborRateDto[] = [];
  for (let hourId = 1; hourId <= 24; hourId++) {
    for (let dayId = 1; dayId <= 8; dayId++) {
      rates.push({ dayId, hourId, straightTimeRate: 250, minimumBillingHours: 3, lastUpdateUserId: 1, lastUpdateDt: '2024-01-01T00:00:00', rowVersion: `v${dayId}-${hourId}` });
    }
  }
  return rates;
}

const SHEET: LaborRateSheet = {
  clientId: 19,
  clientName: 'AT&T SOLUTIONS',
  contractCd: 'ATTS001',
  contractName: 'PITNEY BOWES',
  isFinalized: false,
  rates: fullRates(),
};

describe('LaborRatesDialogComponent', () => {
  let fixture: ComponentFixture<LaborRatesDialogComponent>;
  let component: LaborRatesDialogComponent;
  let api: jasmine.SpyObj<LaborCodesApiService>;
  let confirm: jasmine.Spy;
  let toasts: jasmine.SpyObj<ToastService>;
  let close: jasmine.Spy;

  function render(permission: SubFormPermission): HTMLElement {
    TestBed.configureTestingModule({
      imports: [LaborRatesDialogComponent],
      providers: [
        { provide: LaborCodesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { permission } },
        { provide: ConfirmDialogService, useValue: { confirm } },
        { provide: ToastService, useValue: toasts },
      ],
    });
    fixture = TestBed.createComponent(LaborRatesDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  /** Legacy: the grid of one client contract. */
  function openContract(): HTMLElement {
    component.clientSearch.set('19');
    component.findClients();
    component.selectContract('ATTS001');
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  function cell(hour: number, day: number, part: RatePart): HTMLInputElement {
    return (fixture.nativeElement as HTMLElement).querySelector(`[data-testid="rate-cell-${hour}-${day}-${part}"]`) as HTMLInputElement;
  }

  function enter(hour: number, day: number, part: RatePart, value: string): void {
    const input = cell(hour, day, part);
    input.value = value;
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<LaborCodesApiService>('LaborCodesApiService', ['rateClients', 'rateContracts', 'rates', 'saveRates', 'copyRates']);
    api.rateClients.and.returnValue(of([{ clientId: 19, clientName: 'AT&T SOLUTIONS', activeInd: 'Y' }]));
    api.rateContracts.and.returnValue(
      of([
        { contractCd: 'ATTS001', contractName: 'PITNEY BOWES', finalizedInd: 'N', endDt: '2030-01-01T00:00:00', rateCount: 192 },
        { contractCd: 'ATTS002', contractName: 'W.W. GRAINGER', finalizedInd: 'N', endDt: '2030-01-01T00:00:00', rateCount: 0 },
      ]),
    );
    api.rates.and.returnValue(of(SHEET));
    api.saveRates.and.returnValue(of({ processedHours: 1, sheet: SHEET }));
    confirm = jasmine.createSpy('confirm').and.returnValue(of(true));
    toasts = jasmine.createSpyObj<ToastService>('ToastService', ['success', 'warning', 'error']);
    close = jasmine.createSpy('close');
  });

  it('finds a client, lists its contracts and shows the 24 by 8 grid of one contract', () => {
    render('Update');
    const element = openContract();
    expect(api.rateClients).toHaveBeenCalledWith('19');
    expect(api.rateContracts).toHaveBeenCalledWith(19);
    expect(api.rates).toHaveBeenCalledWith(19, 'ATTS001');
    expect(component.contractOptions().map((option) => option.label)).toEqual(['ATTS001 - PITNEY BOWES (192 rates)', 'ATTS002 - W.W. GRAINGER (0 rates)']);
    expect(element.querySelectorAll('[data-testid="labor-rates-grid"] tbody tr').length).toBe(24);
    expect(cell(0, 0, 'rate').value).toBe('$250.00');
    expect(cell(23, 7, 'hours').value).toBe('3.00');
    expect(element.querySelector('[data-testid="labor-rates-contract"]')!.textContent).toContain('ATTS001 - PITNEY BOWES');
  });

  it('carries a Monday rate to the weekdays and saves every day of the changed hour', () => {
    render('Update');
    openContract();
    enter(3, 1, 'rate', '95.5');
    expect(cell(3, 5, 'rate').value).toBe('$95.50');
    expect(cell(3, 6, 'rate').value).toBe('$250.00');
    expect(component.changedCount()).toBe(1);

    component.save();

    const body = api.saveRates.calls.mostRecent().args[0];
    expect(body.clientId).toBe(19);
    expect(body.contractCd).toBe('ATTS001');
    expect(body.rates.length).toBe(8);
    expect(body.rates.every((rate) => rate.hourId === 4)).toBeTrue();
    expect(body.rates.filter((rate) => rate.straightTimeRate === 95.5).map((rate) => rate.dayId)).toEqual([2, 3, 4, 5, 6]);
    expect(body.rates.find((rate) => rate.dayId === 1)).toEqual({ dayId: 1, hourId: 4, straightTimeRate: 250, minimumBillingHours: 3, rowVersion: 'v1-4' });
    expect(toasts.success).toHaveBeenCalledWith('1 labor rate row(s) were processed.');
  });

  it('uses Sunday for Saturday and Holiday', () => {
    render('Update');
    openContract();
    enter(10, 0, 'hours', '4');
    expect(cell(10, 6, 'hours').value).toBe('4.00');
    expect(cell(10, 7, 'hours').value).toBe('4.00');
  });

  it('puts a value in the wrong format back (legacy messages 142 and 158)', () => {
    render('Update');
    openContract();
    enter(0, 0, 'hours', '0');
    expect(cell(0, 0, 'hours').value).toBe('3.00');
    expect(component.cellError()).toContain('Sunday 12-1AM Hrs');
    enter(0, 0, 'rate', '1000');
    expect(cell(0, 0, 'rate').value).toBe('$250.00');
    expect(component.cellError()).toContain('3 digits before and 2 after');
    expect(component.dirty()).toBeFalse();
  });

  it('shows a conflict when another user changed a rate', () => {
    api.saveRates.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render('Update');
    openContract();
    enter(2, 2, 'rate', '80');
    component.save();
    fixture.detectChanges();
    expect(component.conflict()).toBeTrue();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="labor-rates-conflict"]')).not.toBeNull();
  });

  it('asks before another contract replaces unsaved changes', () => {
    confirm.and.returnValue(of(false));
    render('Update');
    openContract();
    enter(2, 2, 'rate', '80');
    component.selectContract('ATTS002');
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: DISCARD_RATES_MESSAGE }));
    expect(api.rates).not.toHaveBeenCalledWith(19, 'ATTS002');
    expect(component.contractCd()).toBe('ATTS001');
  });

  it('is read-only with View on the labor rates sub-form permission', () => {
    render('View');
    const element = openContract();
    expect(cell(0, 0, 'rate').readOnly).toBeTrue();
    expect(element.querySelector('[data-testid="labor-rates-save"]')).toBeNull();
    expect(element.querySelector('[data-testid="labor-rates-tab-copy"]')).toBeNull();
    expect(element.querySelector('[data-testid="labor-rates-view-only"]')).not.toBeNull();
  });

  it('is read-only for a finalized contract', () => {
    api.rates.and.returnValue(of({ ...SHEET, isFinalized: true }));
    render('Update');
    const element = openContract();
    expect(component.canEdit()).toBeFalse();
    expect(element.querySelector('[data-testid="labor-rates-finalized"]')).not.toBeNull();
    expect(element.querySelector('[data-testid="labor-rates-save"]')).toBeNull();
  });

  it('copies another contract and offers the standard rates when it is not found (legacy message 117)', () => {
    api.copyRates.and.returnValues(
      throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'labor_rates.copy_source_not_found' } })),
      of({ copiedRates: 192, sheet: SHEET }),
    );
    render('Update');
    openContract();
    component.setTab('copy');
    fixture.detectChanges();
    const contract = (fixture.nativeElement as HTMLElement).querySelector('[data-testid="labor-rates-copy-contract"]') as HTMLInputElement;
    contract.value = 'old';
    contract.dispatchEvent(new Event('input'));
    const client = (fixture.nativeElement as HTMLElement).querySelector('[data-testid="labor-rates-copy-client"]') as HTMLInputElement;
    client.value = '77a';
    client.dispatchEvent(new Event('input'));

    component.copy();

    expect(api.copyRates.calls.argsFor(0)[0]).toEqual({ clientId: 19, contractCd: 'ATTS001', fromClientId: 77, fromContractCd: 'OLD', useStandardRates: false });
    expect(confirm).toHaveBeenCalledWith(jasmine.objectContaining({ message: STANDARD_RATES_QUESTION }));
    expect(api.copyRates.calls.argsFor(1)[0]).toEqual({ clientId: 19, contractCd: 'ATTS001', fromClientId: null, fromContractCd: null, useStandardRates: true });
    expect(toasts.success).toHaveBeenCalledWith('The labor rates were copied (192 rates).');
    expect(component.tab()).toBe('rates');
  });

  it('refuses to copy a contract onto itself (legacy message 760)', () => {
    render('Update');
    openContract();
    component.copyContractCd.set('ATTS001');
    component.copyClientId.set('19');
    component.copy();
    expect(component.copyError()).toBe('Select a different contract to copy the labor rates from.');
    expect(api.copyRates).not.toHaveBeenCalled();
  });
});
