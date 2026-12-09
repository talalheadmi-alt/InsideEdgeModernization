import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ToastService } from '../../../../core/services/toast.service';
import { SetupApiService } from '../../../../core/setup/setup-api.service';
import { SetupRecord } from '../../../../core/setup/setup.models';
import { makeSchema } from '../../../../testing/setup-testing';
import { RecordDialogData, SetupRecordDialogComponent } from './setup-record-dialog.component';

const RECORD: SetupRecord = {
  countryCd: 'US',
  countryDesc: 'United States',
  activeInd: 'Y',
  lastUpdateUserId: 42,
  lastUpdateDt: '2026-12-01T10:00:00',
  rowVersion: 'rv1',
};

describe('SetupRecordDialogComponent', () => {
  const schema = makeSchema();
  let fixture: ComponentFixture<SetupRecordDialogComponent>;
  let element: HTMLElement;
  let api: { get: jasmine.Spy; create: jasmine.Spy; update: jasmine.Spy; lookups: jasmine.Spy };
  let close: jasmine.Spy;

  function render(data: RecordDialogData): void {
    TestBed.configureTestingModule({
      imports: [SetupRecordDialogComponent],
      providers: [
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogRef, useValue: { close } },
        { provide: SetupApiService, useValue: api },
      ],
    });
    fixture = TestBed.createComponent(SetupRecordDialogComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
  }

  function type(id: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    input.dispatchEvent(new Event('blur'));
    fixture.detectChanges();
  }

  function save(): void {
    element.querySelector<HTMLButtonElement>('[data-testid="record-save"]')!.click();
    fixture.detectChanges();
  }

  function error(status: number, body: unknown) {
    return throwError(() => new HttpErrorResponse({ status, error: body }));
  }

  beforeEach(() => {
    close = jasmine.createSpy('close');
    api = {
      get: jasmine.createSpy('get').and.returnValue(of(RECORD)),
      create: jasmine.createSpy('create').and.callFake((_schema: unknown, body: SetupRecord) => of({ ...body, rowVersion: 'new' })),
      update: jasmine.createSpy('update').and.callFake((_schema: unknown, _keys: unknown, body: SetupRecord) => of({ ...RECORD, ...body })),
      lookups: jasmine.createSpy('lookups').and.returnValue(of([])),
    };
  });

  it('creates a record with the column defaults', () => {
    render({ schema, mode: 'create' });
    const success = spyOn(TestBed.inject(ToastService), 'success').and.returnValue(1);

    expect(element.querySelector('[data-testid="dialog-title"]')!.textContent).toContain('New Countries record');
    expect(element.textContent).not.toContain('Last updated');
    type('setup-countryCd', ' CA ');
    type('setup-countryDesc', 'Canada');
    save();

    expect(api.create).toHaveBeenCalledWith(schema, { countryCd: 'CA', countryDesc: 'Canada', activeInd: 'Y' });
    expect(success).toHaveBeenCalledWith('The record was created.');
    expect(close).toHaveBeenCalledWith({ kind: 'saved', record: jasmine.objectContaining({ countryCd: 'CA' }) });
  });

  it('checks required fields before calling the API', () => {
    render({ schema, mode: 'create' });
    save();

    expect(api.create).not.toHaveBeenCalled();
    expect(element.querySelector('[data-testid="record-error"]')!.textContent).toContain('Check the highlighted fields.');
    expect(element.querySelector('[data-error-for="setup-countryCd"]')!.textContent).toContain('Country code is required.');
  });

  it('loads the record for edit, keeps the key read-only and shows who changed it last', () => {
    render({ schema, mode: 'edit', keyValues: ['US'] });

    expect(api.get).toHaveBeenCalledWith(schema, ['US'], { handleErrors: true });
    expect(element.querySelector('[data-readonly-field="countryCd"]')!.textContent).toContain('US');
    expect(element.querySelector<HTMLInputElement>('#setup-countryDesc')!.value).toBe('United States');
    expect(element.querySelector('[data-testid="record-last-updated"]')!.textContent).toContain('Last updated by employee 42 on Dec 01, 2026');
  });

  it('saves changes with the row version', () => {
    render({ schema, mode: 'edit', keyValues: ['US'] });
    type('setup-countryDesc', 'USA');
    save();

    expect(api.update).toHaveBeenCalledWith(schema, ['US'], { countryDesc: 'USA', activeInd: 'Y', rowVersion: 'rv1' });
    expect(close).toHaveBeenCalledWith(jasmine.objectContaining({ kind: 'saved' }));
  });

  it('offers a reload after a conflict', () => {
    render({ schema, mode: 'edit', keyValues: ['US'] });
    api.update.and.returnValue(error(409, { code: 'record.concurrency_conflict' }));
    type('setup-countryDesc', 'USA');
    save();

    expect(element.querySelector('[data-testid="record-conflict"]')).not.toBeNull();
    element.querySelector<HTMLButtonElement>('[data-testid="record-conflict"] button')!.click();
    fixture.detectChanges();

    expect(api.get).toHaveBeenCalledTimes(2);
    expect(element.querySelector('[data-testid="record-conflict"]')).toBeNull();
    expect(element.querySelector<HTMLInputElement>('#setup-countryDesc')!.value).toBe('United States');
  });

  it('marks the key on a duplicate and offers to open an inactive one', () => {
    render({ schema, mode: 'create' });
    api.create.and.returnValue(error(409, { code: 'record.duplicate' }));
    api.get.and.returnValue(of({ ...RECORD, countryCd: 'CA', activeInd: 'N' }));
    type('setup-countryCd', 'CA');
    type('setup-countryDesc', 'Canada');
    save();

    expect(element.querySelector('[data-error-for="setup-countryCd"]')!.textContent).toContain('A record with this key already exists.');
    expect(api.get).toHaveBeenCalledWith(schema, ['CA'], { handleErrors: true });
    element.querySelector<HTMLButtonElement>('[data-testid="open-inactive"]')!.click();

    expect(close).toHaveBeenCalledWith({ kind: 'open', keyValues: ['CA'] });
  });

  it('puts the API validation messages on the fields', () => {
    render({ schema, mode: 'create' });
    api.create.and.returnValue(error(400, { code: 'validation.failed', errors: { countryDesc: ['The description is too long.'], '': ['Check the code.'] } }));
    type('setup-countryCd', 'CA');
    type('setup-countryDesc', 'Canada');
    save();

    expect(element.querySelector('[data-error-for="setup-countryDesc"]')!.textContent).toContain('The description is too long.');
    expect(element.querySelector('[data-testid="record-error"]')!.textContent).toContain('Check the code.');
    expect(close).not.toHaveBeenCalled();
  });

  it('closes when the record no longer exists', () => {
    api.get.and.returnValue(error(404, { code: 'record.not_found' }));
    render({ schema, mode: 'edit', keyValues: ['ZZ'] });

    expect(close).toHaveBeenCalledWith({ kind: 'missing' });
  });

  it('shows every field as text in view mode', () => {
    render({ schema, mode: 'view', keyValues: ['US'] });

    expect(element.querySelector('[data-testid="record-save"]')).toBeNull();
    expect(element.querySelector('input')).toBeNull();
    expect(element.querySelector('[data-readonly-field="activeInd"]')!.textContent).toContain('Yes');
  });
});
