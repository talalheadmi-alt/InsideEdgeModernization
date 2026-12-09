import { Component } from '@angular/core';
import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Observable, of, throwError } from 'rxjs';
import { DateInputComponent } from './date-input/date-input.component';
import { FlagSwitchComponent } from './flag-switch/flag-switch.component';
import { LookupOption, LookupSelectComponent, LookupSource } from './lookup-select/lookup-select.component';

@Component({
  imports: [ReactiveFormsModule, FlagSwitchComponent],
  template: `<app-flag-switch [formControl]="control" label="Active" />`,
})
class FlagHostComponent {
  control = new FormControl<string | null>('Y');
}

describe('FlagSwitchComponent', () => {
  let fixture: ComponentFixture<FlagHostComponent>;
  let element: HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(FlagHostComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('shows Y as on and writes N when switched off', () => {
    expect(element.querySelector('brn-switch')!.getAttribute('data-state')).toBe('checked');

    element.querySelector<HTMLElement>('[role="switch"]')!.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.control.value).toBe('N');
    expect(element.querySelector('brn-switch')!.getAttribute('data-state')).toBe('unchecked');
  });

  it('keeps an unusual stored value until the switch is used', () => {
    fixture.componentInstance.control.setValue('X');
    fixture.detectChanges();
    expect(element.textContent).toContain('(stored: X)');

    fixture.componentInstance.control.setValue(null);
    fixture.detectChanges();
    expect(element.textContent).toContain('(stored: blank)');
    expect(fixture.componentInstance.control.value).toBeNull();
  });
});

@Component({
  imports: [ReactiveFormsModule, DateInputComponent],
  template: `<app-date-input inputId="since" [formControl]="control" />`,
})
class DateHostComponent {
  control = new FormControl<string | null>('2024-12-25T00:00:00');
}

interface FlatpickrInput extends HTMLInputElement {
  _flatpickr: { setDate(date: string, triggerChange: boolean): void; clear(): void };
}

describe('DateInputComponent', () => {
  let fixture: ComponentFixture<DateHostComponent>;
  let input: FlatpickrInput;

  beforeEach(() => {
    fixture = TestBed.createComponent(DateHostComponent);
    fixture.detectChanges();
    input = fixture.nativeElement.querySelector('#since') as FlatpickrInput;
  });

  afterEach(() => fixture.destroy());

  it('shows the date part of the API value', () => {
    expect(input.value).toBe('2024-12-25');
  });

  it('writes picked dates as server-local midnight and clears to null', () => {
    input._flatpickr.setDate('2025-01-31', true);
    expect(fixture.componentInstance.control.value).toBe('2025-01-31T00:00:00');

    input._flatpickr.clear();
    expect(fixture.componentInstance.control.value).toBeNull();
  });

  it('follows values set by the form', () => {
    fixture.componentInstance.control.setValue('2023-07-04T00:00:00');
    expect(input.value).toBe('2023-07-04');
  });
});

const COUNTRIES: LookupOption[] = [
  { value: 'CA', label: 'Canada' },
  { value: 'US', label: 'United States' },
];

@Component({
  imports: [ReactiveFormsModule, LookupSelectComponent],
  template: `<app-lookup-select inputId="country" [formControl]="control" [source]="source" />`,
})
class LookupHostComponent {
  control = new FormControl<string | number | null>('US');
  search = jasmine
    .createSpy('search')
    .and.callFake((term: string): Observable<LookupOption[]> =>
      of(COUNTRIES.filter((option) => option.label.toLowerCase().includes(term.toLowerCase()))),
    );
  source: LookupSource = {
    search: this.search,
    resolve: (value) => of(COUNTRIES.find((option) => option.value === value) ?? null),
  };
}

describe('LookupSelectComponent', () => {
  let fixture: ComponentFixture<LookupHostComponent>;
  let element: HTMLElement;
  let input: HTMLInputElement;

  function options(): string[] {
    return Array.from(element.querySelectorAll('[role="option"]')).map((option) => option.textContent!.replace(/\s+/g, ' ').trim());
  }

  beforeEach(() => {
    fixture = TestBed.createComponent(LookupHostComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
    input = element.querySelector<HTMLInputElement>('#country')!;
  });

  it('shows the label of the stored value', () => {
    expect(input.value).toBe('US - United States');
  });

  it('searches as the user types and stores the chosen value', fakeAsync(() => {
    input.dispatchEvent(new Event('focus'));
    input.value = 'can';
    input.dispatchEvent(new Event('input'));
    tick(250);
    fixture.detectChanges();

    expect(fixture.componentInstance.search).toHaveBeenCalledWith('can');
    expect(options()).toEqual(['CA - Canada']);

    element.querySelector<HTMLElement>('[role="option"]')!.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.control.value).toBe('CA');
    expect(input.value).toBe('CA - Canada');
    expect(element.querySelector('[role="listbox"]')).toBeNull();
  }));

  it('selects with the keyboard', fakeAsync(() => {
    input.dispatchEvent(new Event('focus'));
    tick(250);
    fixture.detectChanges();
    expect(options().length).toBe(2);

    // The stored value (US) is highlighted first; ArrowUp moves to Canada.
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowUp' }));
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    fixture.detectChanges();

    expect(fixture.componentInstance.control.value).toBe('CA');
  }));

  it('clears the value', () => {
    element.querySelector<HTMLButtonElement>('[data-testid="lookup-clear"]')!.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.control.value).toBeNull();
    expect(input.value).toBe('');
  });

  it('shows no matches when the search fails', fakeAsync(() => {
    fixture.componentInstance.search.and.returnValue(throwError(() => new Error('down')));
    input.dispatchEvent(new Event('focus'));
    tick(250);
    fixture.detectChanges();

    expect(element.querySelector('[role="listbox"]')!.textContent).toContain('No matches');
  }));
});
