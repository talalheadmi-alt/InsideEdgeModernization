import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ToastService } from '../../../core/services/toast.service';
import { ShiftTemplateDatesDialogComponent, ShiftTemplateDatesDialogData } from './shift-template-dates-dialog.component';
import { ShiftTemplatesApiService } from './shift-templates-api.service';
import { ShiftTemplateDetails } from './shift-templates.models';
import { CURRENT_TEMPLATE_NOTE, NO_RECURRENCE_MESSAGE } from './shift-templates.rules';

const DETAILS: ShiftTemplateDetails = {
  technician: { employeeId: 7, lastName: 'DOE', firstName: 'JOHN', fullName: 'DOE, JOHN', activeIndicator: 'Y', consultantIndicator: 'N' },
  arsValidIndicator: 'Y',
  parameter: null,
  templates: [],
  today: '2026-03-10T00:00:00',
};

describe('ShiftTemplateDatesDialogComponent', () => {
  let fixture: ComponentFixture<ShiftTemplateDatesDialogComponent>;
  let component: ShiftTemplateDatesDialogComponent;
  let api: jasmine.SpyObj<ShiftTemplatesApiService>;
  let close: jasmine.Spy;

  function render(overrides: Partial<ShiftTemplateDatesDialogData> = {}): HTMLElement {
    const data: ShiftTemplateDatesDialogData = {
      technician: DETAILS.technician,
      recurrences: [
        { code: 'FRI', description: 'FRIDAY (WEEKLY)' },
        { code: 'MON', description: 'MONDAY (WEEKLY)' },
        { code: 'TUE', description: 'TUESDAY (WEEKLY)' },
      ],
      currentTemplate: true,
      today: '2026-03-10T00:00:00',
      ...overrides,
    };
    TestBed.configureTestingModule({
      imports: [ShiftTemplateDatesDialogComponent],
      providers: [
        { provide: ShiftTemplatesApiService, useValue: api },
        { provide: DialogRef, useValue: { close } },
        { provide: DIALOG_DATA, useValue: data },
        { provide: ToastService, useValue: jasmine.createSpyObj('ToastService', ['success', 'warning', 'error']) },
      ],
    });
    fixture = TestBed.createComponent(ShiftTemplateDatesDialogComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  beforeEach(() => {
    api = jasmine.createSpyObj<ShiftTemplatesApiService>('ShiftTemplatesApiService', ['addTemplate']);
    api.addTemplate.and.returnValue(of(DETAILS));
    close = jasmine.createSpy('close');
  });

  it('checks the dates like the legacy popup', () => {
    render();
    component.ok();
    expect(component.errorOf('startDate')).toBe('Please enter Start Date');
    expect(component.errorOf('endDate')).toBe('Please enter End Date');

    component.form.patchValue({ startDate: '2026-03-09T00:00:00', endDate: '2026-04-30T00:00:00' });
    expect(component.errorOf('startDate')).toBe('Please enter Start Date >= Today');

    component.form.patchValue({ startDate: '2026-03-10T00:00:00', endDate: '2026-03-10T00:00:00' });
    expect(component.errorOf('startDate')).toBeNull();
    expect(component.errorOf('endDate')).toBe('Please enter End Date > Start Date');
    component.ok();
    expect(api.addTemplate).not.toHaveBeenCalled();
  });

  it('shows the legacy note only when a template is valid today', () => {
    expect(render().querySelector('[data-testid="dates-note"]')!.textContent).toContain(CURRENT_TEMPLATE_NOTE);
  });

  it('has no note without a current template', () => {
    expect(render({ currentTemplate: false }).querySelector('[data-testid="dates-note"]')).toBeNull();
  });

  it('adds the template for the ticked recurrences', () => {
    render();
    expect(['FRI', 'MON', 'TUE'].every((code) => component.isPicked(code))).toBeTrue();
    component.toggle('FRI', false);
    component.form.patchValue({ startDate: '2026-04-01T00:00:00', endDate: '2026-12-31T00:00:00' });

    component.ok();

    expect(api.addTemplate).toHaveBeenCalledWith(7, { startDate: '2026-04-01T00:00:00', endDate: '2026-12-31T00:00:00', recurrences: ['MON', 'TUE'] });
    expect(close).toHaveBeenCalledWith({ kind: 'saved', details: DETAILS });
  });

  it('needs at least one recurrence', () => {
    render();
    ['FRI', 'MON', 'TUE'].forEach((code) => component.toggle(code, false));
    component.form.patchValue({ startDate: '2026-04-01T00:00:00', endDate: '2026-12-31T00:00:00' });
    component.ok();
    expect(component.recurrenceError()).toBe(NO_RECURRENCE_MESSAGE);
    expect(api.addTemplate).not.toHaveBeenCalled();
  });

  it('shows the server messages', () => {
    api.addTemplate.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { '': ['Duplicate recurrence row not allowed for given time period'], recurrences: ['Select an active recurrence from the list.'] } },
          }),
      ),
    );
    render();
    component.form.patchValue({ startDate: '2026-04-01T00:00:00', endDate: '2026-12-31T00:00:00' });
    component.ok();
    expect(component.formError()).toBe('Duplicate recurrence row not allowed for given time period');
    expect(component.recurrenceError()).toBe('Select an active recurrence from the list.');
    expect(close).not.toHaveBeenCalled();
  });
});
