import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { SITE_HISTORY_COLUMNS, SiteHistoryDialogComponent } from './site-history-dialog.component';
import { SitesApiService } from './sites-api.service';
import { SiteHistoryEntry } from './sites.models';

const CHANGE: SiteHistoryEntry = {
  lastChangedDt: '2022-05-31T12:40:01',
  oldSiteName: 'SU - 35',
  newSiteName: 'SU - 35 AKRON',
  oldSiteZip: '140019326',
  newSiteZip: '140019326',
  oldStatusCd: 'ONL',
  newStatusCd: 'N',
  reasonCd: null,
  lastUpdateUserId: 13632,
  lastUpdatedBy: '13632 - DUGAN, GERALD',
  lastUpdateDt: '2022-06-05T02:32:45',
  oldActiveInd: 'Y',
  newActiveInd: 'N',
};

describe('SiteHistoryDialogComponent', () => {
  let fixture: ComponentFixture<SiteHistoryDialogComponent>;
  let api: jasmine.SpyObj<SitesApiService>;
  let close: jasmine.Spy;

  function render(): HTMLElement {
    TestBed.configureTestingModule({
      imports: [SiteHistoryDialogComponent],
      providers: [
        { provide: SitesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: { siteId: 449191, siteName: 'SU - 35' } },
      ],
    });
    fixture = TestBed.createComponent(SiteHistoryDialogComponent);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<SitesApiService>('SitesApiService', ['history']);
    api.history.and.returnValue(of([CHANGE]));
    close = jasmine.createSpy('close');
  });

  it('shows the changes of the site with the legacy columns and date format', () => {
    const element = render();
    expect(api.history).toHaveBeenCalledWith(449191);
    expect(fixture.componentInstance.title).toBe('Site History of 449191 - SU - 35');
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(SITE_HISTORY_COLUMNS.map((column) => column.label));
    expect(headers[0]).toBe('Old Site Name');
    expect(headers[headers.length - 1]).toBe('New Active Ind');
    const cells = Array.from(element.querySelectorAll('[data-testid="site-history-row"] td')).map((td) => td.textContent!.trim());
    expect(cells[headers.indexOf('New Site Name')]).toBe('SU - 35 AKRON');
    expect(cells[headers.indexOf('Last Updated By')]).toBe('13632 - DUGAN, GERALD');
    expect(cells[headers.indexOf('Last Update Date')]).toBe('06/05/2022 02:32 AM');
    expect(cells[headers.indexOf('Reason Cd')]).toBe('');
    expect(cells[headers.indexOf('New Active Ind')]).toBe('N');
  });

  it('says when the site has no history and closes', () => {
    api.history.and.returnValue(of([]));
    const element = render();
    expect(element.querySelector('[data-testid="site-history-empty"]')).not.toBeNull();
    (element.querySelector('[data-testid="site-history-close"]') as HTMLButtonElement).click();
    expect(close).toHaveBeenCalled();
  });

  it('shows why the history could not be loaded', () => {
    api.history.and.returnValue(throwError(() => new HttpErrorResponse({ status: 404, error: { code: 'record.not_found', detail: 'The record was not found.' } })));
    const element = render();
    expect(element.querySelector('[data-testid="site-history-error"]')).not.toBeNull();
    expect(fixture.componentInstance.error()).toBe('The record was not found.');
  });
});
