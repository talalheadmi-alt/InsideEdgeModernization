import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { GL_CODE_MESSAGE, ManufacturerFormDialogComponent, ManufacturerFormDialogData } from './manufacturer-form-dialog.component';
import { ManufacturersApiService } from './manufacturers-api.service';
import { ManufacturerCountryLookup, ManufacturerDto } from './manufacturers.models';

const COUNTRIES: ManufacturerCountryLookup[] = [
  { countryCode: 'CA', countryName: 'Canada', zipMask: 'L0L 0L0', phoneMask: null },
  { countryCode: 'US', countryName: 'United States', zipMask: '00000-9999', phoneMask: '(000) 000-0000' },
];

const RECORD: ManufacturerDto = {
  manufId: 800,
  manufName: 'TCL TECHNOLOGY GROUP',
  manufShortName: 'TCL',
  manufZip: '92618',
  manufPhoneNum: '1773541537',
  manufCountry: 'US',
  glManufCd: '00',
  activeInd: 'Y',
  allowCodeoffInd: 'Y',
  lastUpdateUserId: 1,
  lastUpdateDt: '2024-12-25T14:05:00',
  rowVersion: 'AAAAAAAAB9E=',
  lastUpdateUserName: '1 - Admin, Sys',
};

describe('ManufacturerFormDialogComponent', () => {
  let fixture: ComponentFixture<ManufacturerFormDialogComponent>;
  let component: ManufacturerFormDialogComponent;
  let api: jasmine.SpyObj<ManufacturersApiService>;
  let close: jasmine.Spy;

  function render(data: ManufacturerFormDialogData): void {
    TestBed.configureTestingModule({
      imports: [ManufacturerFormDialogComponent],
      providers: [
        { provide: ManufacturersApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ManufacturerFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  function fill(): void {
    component.form.patchValue({ manufName: 'tcl', manufShortName: 'tcl', manufZip: '92618', manufPhoneNum: '9495551234', glManufCd: '00' });
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<ManufacturersApiService>('ManufacturersApiService', ['get', 'create', 'update', 'countries', 'states']);
    api.countries.and.returnValue(of(COUNTRIES));
    api.states.and.returnValue(of([{ stateCode: 'CA', stateName: 'California', country: 'US' }]));
    api.get.and.returnValue(of(RECORD));
    api.create.and.returnValue(of(RECORD));
    api.update.and.returnValue(of(RECORD));
    close = jasmine.createSpy('close');
  });

  it('starts a new record with country US and Active checked (legacy NewRecord)', () => {
    render({ mode: 'create' });
    expect(component.form.controls.manufCountry.value).toBe('US');
    expect(component.form.controls.activeInd.value).toBe('Y');
    expect(api.states).toHaveBeenCalledWith('US');
  });

  it('requires the legacy mandatory fields and a two-digit GL code', () => {
    render({ mode: 'create' });
    component.save();
    expect(api.create).not.toHaveBeenCalled();
    expect(component.errorOf('manufName', 'Manuf Long Name')).toBe('Manuf Long Name is required.');
    expect(component.errorOf('glManufCd', 'GL Manuf Code')).toBe('GL Manuf Code is required.');
    fill();
    component.form.controls.glManufCd.setValue('1');
    component.save();
    expect(component.errorOf('glManufCd', 'GL Manuf Code')).toBe(GL_CODE_MESSAGE);
  });

  it('checks the zip and phone masks of the country', () => {
    render({ mode: 'create' });
    fill();
    component.form.controls.manufPhoneNum.setValue('123');
    component.form.controls.manufPhoneNum.markAsTouched();
    expect(component.errorOf('manufPhoneNum', 'Phone')).toBe('Phone number must match (000) 000-0000.');
  });

  it('upper-cases the text and creates the record', () => {
    render({ mode: 'create' });
    fill();
    component.form.controls.manufAddr1.setValue(' 1 main st ');
    component.save();
    expect(api.create).toHaveBeenCalledWith(
      jasmine.objectContaining({ manufName: 'TCL', manufShortName: 'TCL', manufAddr1: '1 MAIN ST', manufState: null, manufCountry: 'US', activeInd: 'Y' }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: RECORD });
  });

  it('updates with the row version and shows a conflict', () => {
    api.update.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', manufId: 800 });
    component.form.controls.manufName.setValue('TCL GROUP');
    component.save();
    expect(api.update).toHaveBeenCalledWith(800, jasmine.objectContaining({ manufName: 'TCL GROUP', rowVersion: RECORD.rowVersion }));
    expect(component.conflict()).toBeTrue();
  });

  it('is read-only without Update', () => {
    render({ mode: 'view', manufId: 800 });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="manufacturer-save"]')).toBeNull();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('1 - Admin, Sys');
  });
});
