import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { ShiftParameterDialogData, ShiftParameterFormDialogComponent } from './shift-parameter-form-dialog.component';
import { ShiftTemplatesApiService } from './shift-templates-api.service';
import { ShiftParameter, ShiftTechnician } from './shift-templates.models';

const TECHNICIAN: ShiftTechnician = {
  employeeId: 7,
  lastName: 'DOE',
  firstName: 'JOHN',
  fullName: 'DOE, JOHN',
  activeIndicator: 'Y',
  consultantIndicator: 'N',
  zone: 4,
};

const PARAMETER: ShiftParameter = {
  employeeId: 7,
  travelFromHours: 1.5,
  travelToHours: 1.25,
  travelMaxHours: 3,
  alternateTravelToHours: 1,
  startTime: '08:00',
  endTime: '17:00',
  snapTimeHours: 2,
  overtimeHours: 2.5,
  costPerKm: 0.25,
  costPerHour: 25,
  costOvertime: 37.5,
  lastUpdateUserId: 10428,
  lastUpdateDate: '2026-01-05T10:00:00',
  lastUpdateName: 'SHAH, PRITI K.',
  rowVersion: 'AAAAAE1F2rU=',
};

describe('ShiftParameterFormDialogComponent', () => {
  let fixture: ComponentFixture<ShiftParameterFormDialogComponent>;
  let component: ShiftParameterFormDialogComponent;
  let api: jasmine.SpyObj<ShiftTemplatesApiService>;
  let close: jasmine.Spy;

  function render(overrides: Partial<ShiftParameterDialogData> = {}): void {
    const data: ShiftParameterDialogData = { mode: 'create', technician: TECHNICIAN, parameter: null, arsValidIndicator: 'Y', ...overrides };
    TestBed.configureTestingModule({
      imports: [ShiftParameterFormDialogComponent],
      providers: [
        { provide: ShiftTemplatesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ShiftParameterFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<ShiftTemplatesApiService>('ShiftTemplatesApiService', ['createParameter', 'updateParameter']);
    api.createParameter.and.returnValue(of(PARAMETER));
    api.updateParameter.and.returnValue(of(PARAMETER));
    close = jasmine.createSpy('close');
  });

  it('starts a new parameter with zeros, no times and ARS Valid Ind N, and needs the times', () => {
    render();
    const value = component.form.getRawValue();
    expect([value.travelFromHours, value.travelToHours, value.costPerKm, value.costOvertime, value.arsValidIndicator]).toEqual([0, 0, 0, 0, 'N']);

    component.save();

    expect(api.createParameter).not.toHaveBeenCalled();
    expect(component.errorOf('startTime')).toBe('Invalid Start Time');
    expect(component.errorOf('endTime')).toBe('Invalid End Time');
    expect(component.formError()).toBe('Check the highlighted fields.');
  });

  it('keeps the hours between 0 and 24 and the costs between 0 and 9999.99', () => {
    render();
    component.form.patchValue({ travelMaxHours: 24.5, costPerKm: 10000, travelToHours: -1, snapTimeHours: null });
    component.form.markAllAsTouched();

    expect(component.errorOf('travelMaxHours')).toBe('Travel Max Hrs should be 24 or less.');
    expect(component.errorOf('costPerKm')).toBe('Cost Km should be 9999.99 or less.');
    expect(component.errorOf('travelToHours')).toBe('Travel To Hrs should be greater or equal to 0');
    expect(component.errorOf('snapTimeHours')).toBe('Snap Time Hrs is required.');
    component.form.patchValue({ travelMaxHours: 24 });
    expect(component.errorOf('travelMaxHours')).toBeNull();
  });

  it('lets the end time equal the start time but not come before it', () => {
    render();
    component.form.patchValue({ startTime: '17:00', endTime: '08:00' });
    component.form.markAllAsTouched();
    expect(component.errorOf('endTime')).toBe('End Time should be greater than Start Time');
    component.form.patchValue({ endTime: '17:00' });
    expect(component.errorOf('endTime')).toBeNull();
  });

  it('shows a valid time as HH:MM when the field is left', () => {
    render();
    component.form.controls.startTime.setValue('7:05');
    component.formatTime('startTime');
    expect(component.form.controls.startTime.value).toBe('07:05');
  });

  it('adds the parameter with HH:MM times and the ARS Valid Ind', () => {
    render();
    component.form.patchValue({ startTime: '8:00', endTime: '17:30', travelToHours: 1.5, arsValidIndicator: 'Y' });
    component.save();
    expect(api.createParameter).toHaveBeenCalledWith(7, jasmine.objectContaining({ startTime: '08:00', endTime: '17:30', travelToHours: 1.5, arsValidIndicator: 'Y' }));
    expect(api.createParameter.calls.mostRecent().args[1].rowVersion).toBeUndefined();
    expect(close).toHaveBeenCalledWith({ kind: 'saved', parameter: PARAMETER });
  });

  it('edits the parameter with the row version read and the ARS Valid Ind of the technician', () => {
    render({ mode: 'edit', parameter: PARAMETER, arsValidIndicator: 'Y' });
    expect(component.form.getRawValue()).toEqual(jasmine.objectContaining({ travelToHours: 1.25, startTime: '08:00', costOvertime: 37.5, arsValidIndicator: 'Y' }));
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="parameter-updated"]')!.textContent).toContain('SHAH, PRITI K.');

    component.form.patchValue({ costPerHour: 30 });
    component.save();

    expect(api.updateParameter).toHaveBeenCalledWith(7, jasmine.objectContaining({ costPerHour: 30, rowVersion: PARAMETER.rowVersion }));
  });

  it('shows the server messages on the fields and the others on the form', () => {
    api.updateParameter.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { travelToHours: ['Travel To Hrs should be greater or equal to 0'], '': ['Something else.'] } } })),
    );
    render({ mode: 'edit', parameter: PARAMETER });
    component.save();
    expect(component.errorOf('travelToHours')).toBe('Travel To Hrs should be greater or equal to 0');
    expect(component.formError()).toBe('Something else.');
    expect(close).not.toHaveBeenCalled();
  });

  it('shows a conflict with a reload button', () => {
    api.updateParameter.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    render({ mode: 'edit', parameter: PARAMETER });
    component.save();
    expect(component.conflict()).toBeTrue();
    component.reload();
    expect(close).toHaveBeenCalledWith({ kind: 'reload' });
  });

  it('is read-only in view mode', () => {
    render({ mode: 'view', parameter: PARAMETER });
    expect(component.form.disabled).toBeTrue();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="parameter-save"]')).toBeNull();
    component.save();
    expect(api.updateParameter).not.toHaveBeenCalled();
  });
});
