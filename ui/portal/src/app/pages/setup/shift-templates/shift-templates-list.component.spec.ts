import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Observable, Subject, of } from 'rxjs';
import { PermissionLevel } from '../../../core/auth/auth.models';
import { MenuPermissionService } from '../../../core/navigation/menu-permission.service';
import { NavigationService } from '../../../core/navigation/navigation.service';
import { DialogService } from '../../../core/services/dialog.service';
import { ShiftParameterFormDialogComponent } from './shift-parameter-form-dialog.component';
import { ShiftTemplateDatesDialogComponent } from './shift-template-dates-dialog.component';
import { ShiftTemplateFormDialogComponent } from './shift-template-form-dialog.component';
import { ShiftTemplatesApiService } from './shift-templates-api.service';
import { ShiftTemplatesListComponent } from './shift-templates-list.component';
import { PagedTechnicians, ShiftParameter, ShiftTechnician, ShiftTemplateDetails, ShiftTemplateRow } from './shift-templates.models';
import { PARAMETER_REQUIRED_MESSAGE } from './shift-templates.rules';

const TODAY = '2026-03-10T00:00:00';

const TECHNICIAN: ShiftTechnician = {
  employeeId: 7,
  lastName: 'DOE',
  firstName: 'JOHN',
  fullName: 'DOE, JOHN',
  city: 'DALLAS',
  state: 'TX',
  zip: '75001',
  country: 'US',
  activeIndicator: 'Y',
  consultantIndicator: 'N',
  zone: 4,
  titleDescription: 'FIELD TECHNICIAN',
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

function row(templateId: number, recurrence: string, startDate: string, endDate: string, editable: ShiftTemplateRow['editable']): ShiftTemplateRow {
  return {
    templateId,
    employeeId: 7,
    startDate: `${startDate}T00:00:00`,
    endDate: `${endDate}T00:00:00`,
    recurrence,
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
    rowVersion: `V${templateId}`,
    editable,
  };
}

const PAST = row(10, 'MON', '2025-01-06', '2025-12-31', 'None');
const CURRENT = row(11, 'MON', '2026-01-01', '2026-12-31', 'Limited');
const CURRENT_TUESDAY = row(12, 'TUE', '2026-01-01', '2026-12-31', 'Limited');
const FUTURE = row(13, 'WED', '2027-01-01', '2027-06-30', 'All');

const DETAILS: ShiftTemplateDetails = {
  technician: TECHNICIAN,
  arsValidIndicator: 'Y',
  parameter: PARAMETER,
  templates: [PAST, CURRENT, CURRENT_TUESDAY, FUTURE],
  today: TODAY,
};

function page(items: ShiftTechnician[]): PagedTechnicians {
  return { items, page: 1, pageSize: 25, totalCount: items.length, totalPages: 1 };
}

describe('ShiftTemplatesListComponent', () => {
  let api: jasmine.SpyObj<ShiftTemplatesApiService>;
  let openDialog: jasmine.Spy;
  let level: PermissionLevel;

  async function render(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: ShiftTemplatesListComponent }> {
    const harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl('/setup/shift-templates', ShiftTemplatesListComponent);
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement as HTMLElement, component };
  }

  async function renderSelected(): Promise<{ harness: RouterTestingHarness; element: HTMLElement; component: ShiftTemplatesListComponent }> {
    const rendered = await render();
    rendered.component.onTechnicianAction('open', { employeeId: 7 });
    rendered.harness.detectChanges();
    return rendered;
  }

  function dialogData(component: unknown): Record<string, unknown> {
    const call = [...openDialog.calls.all()].reverse().find((c) => c.args[0] === component);
    return (call?.args[1] as { data: Record<string, unknown> }).data;
  }

  beforeEach(() => {
    level = 'Update';
    api = jasmine.createSpyObj<ShiftTemplatesApiService>('ShiftTemplatesApiService', [
      'technicians',
      'searchByLastName',
      'details',
      'createParameter',
      'updateParameter',
      'createTemplate',
      'updateTemplate',
      'addTemplate',
      'recurrences',
    ]);
    api.technicians.and.returnValue(of(page([TECHNICIAN])));
    api.searchByLastName.and.returnValue(of([{ employeeId: 7, lastName: 'DOE', firstName: 'JOHN', employeeTypeDescription: 'TECHNICIAN', activeIndicator: 'Y' }]));
    api.details.and.returnValue(of(DETAILS));
    api.recurrences.and.returnValue(
      of([
        { code: 'MON', description: 'MONDAY (WEEKLY)' },
        { code: 'TUE', description: 'TUESDAY (WEEKLY)' },
      ]),
    );
    openDialog = jasmine.createSpy('open').and.callFake(() => ({ closed: new Subject(), close: () => undefined }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'setup/shift-templates', component: ShiftTemplatesListComponent }]),
        { provide: ShiftTemplatesApiService, useValue: api },
        { provide: DialogService, useValue: { open: openDialog } },
        { provide: NavigationService, useValue: { trailFor: () => [{ label: 'Maintain' }, { label: 'Field Technicians' }] } },
        { provide: MenuPermissionService, useValue: { levelOf: () => of(level) } },
      ],
    });
  });

  it('lists every technician when it opens, with the legacy Tech columns', async () => {
    const { element } = await render();

    expect(api.technicians).toHaveBeenCalledWith({ page: 1, pageSize: 25, employeeId: undefined, sortBy: undefined, desc: undefined });
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(jasmine.arrayContaining(['Tech Id', 'Tech Name', 'City', 'State', 'Zip', 'Country', 'Active', 'Consultant', 'Zone', 'Emp Title']));
    expect(element.textContent).toContain('DOE, JOHN');
    expect(api.details).not.toHaveBeenCalled();
  });

  it('opens a technician with its Shift Parameter and its current template rows', async () => {
    const { element, component } = await renderSelected();

    expect(api.details).toHaveBeenCalledWith(7);
    expect(element.querySelector('[data-testid="selected-technician"]')!.textContent).toContain('DOE, JOHN (7)');
    const parameter = element.querySelector('[data-testid="parameter-values"]')!.textContent!;
    ['Travel From Hrs', '1.50', 'Travel To Hrs', '1.25', 'Start Time', '08:00', 'Cost OT', '37.50', 'ARS Valid Ind', 'Yes', 'SHAH, PRITI K.'].forEach((text) => expect(parameter).toContain(text));
    const headers = Array.from(element.querySelectorAll('thead th')).map((th) => th.textContent!.trim());
    expect(headers).toEqual(jasmine.arrayContaining(['Emp Id', 'Sched Start Dt', 'Sched End Dt', 'Recurrence', 'Start Time', 'End Time', 'Travel To Hrs', 'Cost Km', 'Alt Travel To Hrs', 'OverTime Hrs']));
    expect(component.currentOnly()).toBeTrue();
    expect(component.visibleTemplates().map((t) => t.templateId)).toEqual([11, 12, 13]);
  });

  it('shows the rows that ended when Display Current Template is cleared', async () => {
    const { component } = await renderSelected();
    component.setCurrentOnly(false);
    expect(component.visibleTemplates().map((t) => t.templateId)).toEqual([10, 11, 12, 13]);
  });

  it('retrieves and opens the technician of a Tech Id, and Reset lists every technician again', async () => {
    const { component } = await render();
    component.onEmployeeIdInput({ target: { value: '7a' } } as unknown as Event);
    component.retrieve();

    expect(api.technicians).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 7, page: 1 }));
    expect(api.details).toHaveBeenCalledWith(7);

    component.reset();
    expect(api.technicians.calls.mostRecent().args[0]).toEqual(jasmine.objectContaining({ employeeId: undefined }));
    expect(component.selected()).toBeNull();
    expect(component.details()).toBeNull();
  });

  it('opens the technician picked from the last name search', async () => {
    const { component } = await render();
    component.pickMatch('7');

    expect(component.employeeIdText()).toBe('7');
    expect(api.technicians).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 7 }));
    expect(api.details).toHaveBeenCalledWith(7);
  });

  it('sorts the technicians on the server', async () => {
    const { component } = await render();
    component.onSortChange({ key: 'fullName', direction: 'desc' });
    expect(api.technicians).toHaveBeenCalledWith(jasmine.objectContaining({ page: 1, sortBy: 'fullName', desc: true }));
  });

  it('needs a Shift Parameter before Add and Add Template, and offers to add one', async () => {
    api.details.and.returnValue(of({ ...DETAILS, parameter: null, templates: [] }));
    const { element, component } = await renderSelected();

    expect(element.querySelector('[data-testid="no-parameter"]')).not.toBeNull();
    component.addRow();
    expect(component.templateError()).toBe(PARAMETER_REQUIRED_MESSAGE);
    component.addTemplate();
    expect(openDialog).not.toHaveBeenCalled();

    component.openParameter();
    expect(openDialog).toHaveBeenCalledWith(ShiftParameterFormDialogComponent, jasmine.objectContaining({ data: jasmine.objectContaining({ mode: 'create', arsValidIndicator: 'Y' }) }));
  });

  it('opens a new row with the parameter, the current template with its locks and an ended row read-only', async () => {
    const { component } = await renderSelected();

    component.addRow();
    expect(dialogData(ShiftTemplateFormDialogComponent)).toEqual(jasmine.objectContaining({ mode: 'create', parameter: PARAMETER, today: TODAY }));
    expect((dialogData(ShiftTemplateFormDialogComponent)['otherRows'] as ShiftTemplateRow[]).length).toBe(4);

    component.onTemplateAction('open', { templateId: 11 });
    const edit = dialogData(ShiftTemplateFormDialogComponent);
    expect(edit).toEqual(jasmine.objectContaining({ mode: 'edit', row: CURRENT }));
    expect((edit['otherRows'] as ShiftTemplateRow[]).map((t) => t.templateId)).toEqual([10, 12, 13]);

    component.onTemplateAction('open', { templateId: 10 });
    expect(dialogData(ShiftTemplateFormDialogComponent)).toEqual(jasmine.objectContaining({ mode: 'view', row: PAST }));
    expect(component.templateActions({ editable: 'None' }).map((a) => a.label)).toEqual(['View']);
    expect(component.templateActions({ editable: 'Limited' }).map((a) => a.label)).toEqual(['Edit']);
  });

  it('opens Add Template with the note of a current template and shows the saved template', async () => {
    const saved: ShiftTemplateDetails = { ...DETAILS, templates: [...DETAILS.templates, row(20, 'MON', '2026-04-01', '2026-12-31', 'All')] };
    openDialog.and.callFake((component: unknown) => ({
      closed: (component === ShiftTemplateDatesDialogComponent ? of({ kind: 'saved', details: saved }) : new Subject()) as Observable<unknown>,
      close: () => undefined,
    }));
    const { component } = await renderSelected();

    component.addTemplate();

    expect(dialogData(ShiftTemplateDatesDialogComponent)).toEqual(jasmine.objectContaining({ currentTemplate: true, today: TODAY }));
    expect((dialogData(ShiftTemplateDatesDialogComponent)['recurrences'] as unknown[]).length).toBe(2);
    expect(component.details()).toBe(saved);
    expect(api.details).toHaveBeenCalledTimes(1);
  });

  it('reloads the technician after a popup saved', async () => {
    openDialog.and.callFake(() => ({ closed: of({ kind: 'saved' }), close: () => undefined }));
    const { component } = await renderSelected();

    component.openParameter();

    expect(dialogData(ShiftParameterFormDialogComponent)).toEqual(jasmine.objectContaining({ mode: 'edit', parameter: PARAMETER }));
    expect(api.details).toHaveBeenCalledTimes(2);
  });

  it('is read-only with View only', async () => {
    level = 'View';
    const { element, component } = await renderSelected();

    expect(element.querySelector('[data-testid="add-row"]')).toBeNull();
    expect(element.querySelector('[data-testid="add-template"]')).toBeNull();
    expect(element.querySelector('[data-testid="parameter-open"]')!.textContent!.trim()).toBe('View');
    expect(component.templateActions({ editable: 'All' }).map((a) => a.label)).toEqual(['View']);
    component.addRow();
    component.addTemplate();
    expect(openDialog).not.toHaveBeenCalled();

    component.openParameter();
    expect(dialogData(ShiftParameterFormDialogComponent)).toEqual(jasmine.objectContaining({ mode: 'view' }));
    component.onTemplateAction('open', { templateId: 13 });
    expect(dialogData(ShiftTemplateFormDialogComponent)).toEqual(jasmine.objectContaining({ mode: 'view', row: FUTURE }));
  });
});
