import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ConfirmDialogService } from '../../../core/services/confirm-dialog.service';
import { ToastService } from '../../../core/services/toast.service';
import { ShiftTemplateDialogData, ShiftTemplateFormDialogComponent } from './shift-template-form-dialog.component';
import { ShiftTemplatesApiService } from './shift-templates-api.service';
import { ShiftParameter, ShiftTechnician, ShiftTemplateRow } from './shift-templates.models';
import { OVERLAP_MESSAGE } from './shift-templates.rules';

const TODAY = '2026-03-10T00:00:00';

const TECHNICIAN: ShiftTechnician = { employeeId: 7, lastName: 'DOE', firstName: 'JOHN', fullName: 'DOE, JOHN', activeIndicator: 'Y', consultantIndicator: 'N' };

const PARAMETER: ShiftParameter = {
  employeeId: 7,
  travelFromHours: 1.5,
  travelToHours: 1.25,
  travelMaxHours: 3,
  alternateTravelToHours: 1,
  startTime: '07:30',
  endTime: '16:30',
  snapTimeHours: 2,
  overtimeHours: 2.5,
  costPerKm: 0.25,
  costPerHour: 25,
  costOvertime: 37.5,
  lastUpdateUserId: 10428,
  lastUpdateDate: '2026-01-05T10:00:00',
  rowVersion: 'AAAAAE1F2rU=',
};

const CURRENT: ShiftTemplateRow = {
  templateId: 11,
  employeeId: 7,
  startDate: '2026-01-01T00:00:00',
  endDate: '2026-12-31T00:00:00',
  recurrence: 'MON',
  startTime: '08:00',
  endTime: '17:00',
  travelToHours: 1.5,
  travelFromHours: 1.5,
  travelMaxHours: 3,
  snapTimeHours: 2,
  costPerKm: 0.25,
  costPerHour: 25,
  costOvertime: 37.5,
  alternateTravelToHours: 1,
  overtimeHours: 2,
  lastUpdateUserId: 12419,
  lastUpdateDate: '2026-01-05T10:00:00',
  rowVersion: 'AAAAAAAAB9E=',
  editable: 'Limited',
};

describe('ShiftTemplateFormDialogComponent', () => {
  let fixture: ComponentFixture<ShiftTemplateFormDialogComponent>;
  let component: ShiftTemplateFormDialogComponent;
  let api: jasmine.SpyObj<ShiftTemplatesApiService>;
  let close: jasmine.Spy;

  function render(overrides: Partial<ShiftTemplateDialogData> = {}): void {
    const data: ShiftTemplateDialogData = {
      mode: 'create',
      technician: TECHNICIAN,
      parameter: PARAMETER,
      otherRows: [CURRENT],
      recurrences: [
        { code: 'MON', description: 'MONDAY (WEEKLY)' },
        { code: 'TUE', description: 'TUESDAY (WEEKLY)' },
      ],
      today: TODAY,
      ...overrides,
    };
    TestBed.configureTestingModule({
      imports: [ShiftTemplateFormDialogComponent],
      providers: [
        { provide: ShiftTemplatesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ConfirmDialogService, useValue: { confirm: () => of(true) } },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ShiftTemplateFormDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<ShiftTemplatesApiService>('ShiftTemplatesApiService', ['createTemplate', 'updateTemplate']);
    api.createTemplate.and.returnValue(of(CURRENT));
    api.updateTemplate.and.returnValue(of(CURRENT));
    close = jasmine.createSpy('close');
  });

  it('starts a new row with the times, hours and costs of the Shift Parameter and needs the dates and a recurrence', () => {
    render();
    const value = component.form.getRawValue();
    expect([value.startTime, value.endTime, value.travelToHours, value.costOvertime, value.overtimeHours]).toEqual(['07:30', '16:30', 1.25, 37.5, 2.5]);

    component.save();

    expect(api.createTemplate).not.toHaveBeenCalled();
    expect(component.errorOf('startDate')).toBe('Invalid Scheduled Start Date');
    expect(component.errorOf('endDate')).toBe('Invalid Scheduled End Date');
    expect(component.errorOf('recurrence')).toBe('Recurrence cannot be empty');
  });

  it('starts a new row today or later and ends it on or after its start', () => {
    render();
    component.form.patchValue({ startDate: '2026-03-09T00:00:00', endDate: '2026-03-08T00:00:00' });
    component.form.markAllAsTouched();
    expect(component.errorOf('startDate')).toBe('Scheduled Start Date cannot be less than today');

    component.form.patchValue({ startDate: '2026-03-12T00:00:00' });
    expect(component.errorOf('startDate')).toBeNull();
    expect(component.errorOf('endDate')).toBe('Scheduled End Date should be greater than Scheduled Start Date');

    component.form.patchValue({ endDate: '2026-03-12T00:00:00' });
    expect(component.errorOf('endDate')).toBeNull();
  });

  it('refuses the same recurrence in overlapping dates of another row, end dates included', () => {
    render();
    component.form.patchValue({ startDate: '2026-12-31T00:00:00', endDate: '2027-01-31T00:00:00' });
    component.setRecurrence('MON');
    component.save();
    expect(component.formError()).toBe(OVERLAP_MESSAGE);
    expect(api.createTemplate).not.toHaveBeenCalled();

    component.setRecurrence('TUE');
    component.save();
    expect(api.createTemplate).toHaveBeenCalledWith(
      7,
      jasmine.objectContaining({ startDate: '2026-12-31T00:00:00', endDate: '2027-01-31T00:00:00', recurrence: 'TUE', startTime: '07:30', endTime: '16:30', costPerKm: 0.25 }),
    );
    expect(close).toHaveBeenCalledWith({ kind: 'saved', row: CURRENT });
  });

  it('changes only the end date, hours and costs of the current template and sends the rest unchanged', () => {
    render({ mode: 'edit', row: CURRENT, otherRows: [] });
    expect(['startDate', 'recurrence', 'startTime', 'endTime'].map((name) => component.isLocked(name as 'startDate'))).toEqual([true, true, true, true]);
    expect(component.isLocked('endDate')).toBeFalse();
    expect(component.isLocked('travelToHours')).toBeFalse();

    component.form.patchValue({ endDate: '2026-06-30T00:00:00', travelToHours: 2.25 });
    component.save();

    expect(api.updateTemplate).toHaveBeenCalledWith(
      7,
      11,
      jasmine.objectContaining({ startDate: '2026-01-01T00:00:00', recurrence: 'MON', startTime: '08:00', endTime: '17:00', endDate: '2026-06-30T00:00:00', travelToHours: 2.25, rowVersion: CURRENT.rowVersion }),
    );
  });

  it('lets a future row change every field', () => {
    render({ mode: 'edit', row: { ...CURRENT, startDate: '2027-01-01T00:00:00', endDate: '2027-06-30T00:00:00', editable: 'All' }, otherRows: [] });
    expect(['startDate', 'endDate', 'recurrence', 'startTime', 'endTime'].some((name) => component.isLocked(name as 'startDate'))).toBeFalse();
  });

  it('shows a row that ended before today read-only', () => {
    render({ mode: 'view', row: { ...CURRENT, endDate: '2026-03-01T00:00:00', editable: 'None' } });
    expect(component.form.disabled).toBeTrue();
    expect(component.description()).toContain('ended before today');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('[data-testid="row-save"]')).toBeNull();
    component.save();
    expect(api.updateTemplate).not.toHaveBeenCalled();
  });

  it('shows the server messages and a conflict', () => {
    api.updateTemplate.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: { code: 'validation.failed', errors: { '': [OVERLAP_MESSAGE], endDate: ['Invalid Scheduled End Date'] } } })),
    );
    render({ mode: 'edit', row: CURRENT, otherRows: [] });
    component.save();
    expect(component.formError()).toBe(OVERLAP_MESSAGE);
    expect(component.errorOf('endDate')).toBe('Invalid Scheduled End Date');

    api.updateTemplate.and.returnValue(throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })));
    component.form.patchValue({ endDate: '2026-07-31T00:00:00' });
    component.save();
    expect(component.conflict()).toBeTrue();
    component.reload();
    expect(close).toHaveBeenCalledWith({ kind: 'reload' });
  });
});
