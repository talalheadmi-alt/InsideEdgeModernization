import { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ToastService } from '../../../core/services/toast.service';
import { makePhone, makeProfile } from '../../../testing/profile-testing';
import { ProfileApiService } from '../profile-api.service';
import { EditPhonesDialogComponent, EditPhonesDialogData, phoneErrorFieldMap } from './edit-phones-dialog.component';

describe('phoneErrorFieldMap', () => {
  it('maps request indexes to form rows', () => {
    const map = phoneErrorFieldMap(
      { status: 400, errors: { 'phones[0].Number': ['x'], 'Phones[1].extension': ['y'], 'phones[5].Number': ['z'], '': ['w'] } },
      [2, 4],
    );
    expect(map).toEqual({ 'phones[0].Number': 'phones.2.number', 'Phones[1].extension': 'phones.4.extension' });
  });
});

describe('EditPhonesDialogComponent', () => {
  let fixture: ComponentFixture<EditPhonesDialogComponent>;
  let element: HTMLElement;
  let updatePhones: jasmine.Spy;
  let get: jasmine.Spy;
  let close: jasmine.Spy;
  let reloaded: jasmine.Spy;
  let success: jasmine.Spy;

  function type(id: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
    input.dispatchEvent(new Event('blur'));
    fixture.detectChanges();
  }

  function save(): void {
    element.querySelector<HTMLButtonElement>('[data-testid="phones-save"]')!.click();
    fixture.detectChanges();
  }

  beforeEach(() => {
    const profile = makeProfile();
    updatePhones = jasmine.createSpy('updatePhones').and.returnValue(of(profile));
    get = jasmine.createSpy('get').and.returnValue(of(profile));
    close = jasmine.createSpy('close');
    reloaded = jasmine.createSpy('reloaded');
    const data: EditPhonesDialogData = { phones: profile.phones, reloaded };

    TestBed.configureTestingModule({
      imports: [EditPhonesDialogComponent],
      providers: [
        { provide: DIALOG_DATA, useValue: data },
        { provide: DialogRef, useValue: { close } },
        { provide: ProfileApiService, useValue: { updatePhones, get } },
      ],
    });
    success = spyOn(TestBed.inject(ToastService), 'success').and.returnValue(1);
    fixture = TestBed.createComponent(EditPhonesDialogComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('shows one row per phone with its current values', () => {
    expect(element.querySelector<HTMLInputElement>('#phone-0-number')!.value).toBe('555-0100');
    expect(element.querySelector<HTMLInputElement>('#phone-1-number')!.value).toBe('555-0199');
    expect(element.querySelector<HTMLInputElement>('#phone-1-extension')!.value).toBe('12');
    expect(element.textContent).toContain('Mobile');
  });

  it('sends only the phones that changed and closes with the saved profile', () => {
    type('phone-1-number', ' 555-0200 ');
    save();

    expect(updatePhones).toHaveBeenCalledOnceWith({
      phones: [{ phoneId: 2, number: '555-0200', extension: '12', rowVersion: 'AAAAAAAAB9I=' }],
    });
    expect(success).toHaveBeenCalledWith('Your phone numbers were saved.');
    expect(close).toHaveBeenCalledWith(jasmine.objectContaining({ employeeId: 12345 }));
  });

  it('sends a blank extension as null', () => {
    type('phone-1-extension', '   ');
    save();

    expect(updatePhones).toHaveBeenCalledOnceWith({
      phones: [{ phoneId: 2, number: '555-0199', extension: null, rowVersion: 'AAAAAAAAB9I=' }],
    });
  });

  it('closes without a request when nothing changed', () => {
    save();

    expect(updatePhones).not.toHaveBeenCalled();
    expect(close).toHaveBeenCalledWith();
  });

  it('requires a number', () => {
    type('phone-0-number', '  ');
    save();

    expect(updatePhones).not.toHaveBeenCalled();
    expect(element.querySelector('[data-error-for="phone-0-number"]')!.textContent).toContain('Enter the phone number.');
  });

  it('shows API validation errors on the row they belong to', () => {
    updatePhones.and.returnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { code: 'validation.failed', errors: { 'phones[0].Number': ['Use at most 20 characters.'] } },
          }),
      ),
    );
    type('phone-1-number', '555-0300');
    save();

    expect(element.querySelector('[data-error-for="phone-1-number"]')!.textContent).toContain('Use at most 20 characters.');
    expect(element.querySelector('[data-error-for="phone-0-number"]')).toBeNull();
    expect(close).not.toHaveBeenCalled();
  });

  it('offers a reload after a conflict and shows the current values', () => {
    updatePhones.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'record.concurrency_conflict' } })),
    );
    const latest = makeProfile({ phones: [makePhone({ number: '555-0101', rowVersion: 'AAAAAAAAB+A=' })] });
    get.and.returnValue(of(latest));
    type('phone-0-number', '555-0300');
    save();

    expect(element.querySelector('[data-testid="phones-conflict"]')).not.toBeNull();
    element.querySelector<HTMLButtonElement>('[data-testid="phones-reload"]')!.click();
    fixture.detectChanges();

    expect(get).toHaveBeenCalled();
    expect(reloaded).toHaveBeenCalledWith(latest);
    expect(element.querySelector('[data-testid="phones-conflict"]')).toBeNull();
    expect(element.querySelector<HTMLInputElement>('#phone-0-number')!.value).toBe('555-0101');
    expect(element.querySelector('#phone-1-number')).toBeNull();
  });

  it('treats a removed phone like a conflict', () => {
    updatePhones.and.returnValue(
      throwError(
        () => new HttpErrorResponse({ status: 404, error: { code: 'record.not_found', detail: 'A phone number was not found on your employee record.' } }),
      ),
    );
    type('phone-0-number', '555-0300');
    save();

    expect(element.querySelector('[data-testid="phones-conflict"]')!.textContent).toContain('A phone number was not found on your employee record.');
  });

  it('shows other errors with the reference', () => {
    updatePhones.and.returnValue(
      throwError(() => new HttpErrorResponse({ status: 500, error: { title: 'Server error', traceId: 'abc-123' } })),
    );
    type('phone-0-number', '555-0300');
    save();

    expect(element.querySelector('[data-testid="phones-error"]')!.textContent).toContain('Reference: abc-123');
  });
});
