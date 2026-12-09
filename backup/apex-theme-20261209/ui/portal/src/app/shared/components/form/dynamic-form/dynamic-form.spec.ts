import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { DynamicFormComponent } from './dynamic-form.component';
import {
  FormFieldConfig,
  buildFormGroup,
  dateRange,
  decimalPrecision,
  fieldErrorMessage,
  maxTrimmedLength,
  numberRange,
  requiredValue,
  wholeNumber,
} from './dynamic-form.models';

describe('dynamic form validators', () => {
  const control = (value: unknown) => new FormControl(value);

  it('requiredValue rejects blank text', () => {
    expect(requiredValue(control('  '))).toEqual({ required: true });
    expect(requiredValue(control(null))).toEqual({ required: true });
    expect(requiredValue(control(0))).toBeNull();
    expect(requiredValue(control('x'))).toBeNull();
  });

  it('maxTrimmedLength ignores surrounding spaces', () => {
    expect(maxTrimmedLength(3)(control(' abc '))).toBeNull();
    expect(maxTrimmedLength(3)(control('abcd'))).toEqual({ maxlength: { requiredLength: 3, actualLength: 4 } });
  });

  it('numberRange and wholeNumber check numbers', () => {
    expect(numberRange(1, 10)(control(''))).toBeNull();
    expect(numberRange(1, 10)(control('11'))).toEqual({ range: { min: 1, max: 10 } });
    expect(numberRange(null, 10)(control(-5))).toBeNull();
    expect(numberRange(1, 10)(control('abc'))).toEqual({ number: true });
    expect(wholeNumber(control('2.5'))).toEqual({ integer: true });
    expect(wholeNumber(control(3))).toBeNull();
  });

  it('decimalPrecision limits the digits before and after the point', () => {
    const validator = decimalPrecision(5, 2);
    expect(validator(control(123.45))).toBeNull();
    expect(validator(control(1234.5))).toEqual({ precision: { precision: 5, scale: 2 } });
    expect(validator(control(1.234))).toEqual({ precision: { precision: 5, scale: 2 } });
    expect(validator(control('1.20'))).toBeNull();
  });

  it('dateRange compares dates only', () => {
    const validator = dateRange('2024-01-01', '2024-12-31');
    expect(validator(control('2024-06-01T00:00:00'))).toBeNull();
    expect(validator(control('2025-01-01T00:00:00'))).toEqual({ dateRange: { min: '2024-01-01', max: '2024-12-31' } });
    expect(validator(control(null))).toBeNull();
  });
});

describe('buildFormGroup and fieldErrorMessage', () => {
  const fields: FormFieldConfig[] = [
    { name: 'code', label: 'Code', kind: 'text', required: true, maxLength: 3 },
    { name: 'count', label: 'Count', kind: 'integer', min: 0, max: 9 },
    { name: 'id', label: 'Id', kind: 'integer', readOnly: true },
    { name: 'secret', label: 'Secret', kind: 'text', hidden: true },
    { name: 'billable', label: 'Billable', kind: 'checkbox' },
  ];

  it('creates controls for the editable, visible fields only', () => {
    const form = buildFormGroup(fields, { code: 'AB', id: 7 });
    expect(Object.keys(form.controls)).toEqual(['code', 'count', 'billable']);
    expect(form.getRawValue()).toEqual({ code: 'AB', count: null, billable: false });
  });

  it('describes the first error of a touched control', () => {
    const form = buildFormGroup(fields, {});
    const code = form.get('code')!;
    expect(fieldErrorMessage(code, fields[0])).toBeNull();

    code.markAsTouched();
    expect(fieldErrorMessage(code, fields[0])).toBe('Code is required.');
    code.setValue('ABCD');
    expect(fieldErrorMessage(code, fields[0])).toBe('Use at most 3 characters.');
    code.setErrors({ server: 'Already used.' });
    expect(fieldErrorMessage(code, fields[0])).toBe('Already used.');

    const count = form.get('count')!;
    count.setValue(12);
    count.markAsTouched();
    expect(fieldErrorMessage(count, fields[1])).toBe('Enter a value from 0 to 9.');
  });
});

@Component({
  imports: [DynamicFormComponent],
  template: `<app-dynamic-form [form]="form" [fields]="fields" [values]="values" [readOnly]="readOnly()" idPrefix="t" />`,
})
class HostComponent {
  fields: FormFieldConfig[] = [
    { name: 'code', label: 'Code', kind: 'text', readOnly: true },
    { name: 'desc', label: 'Description', kind: 'text', required: true },
    { name: 'activeInd', label: 'Active', kind: 'flag' },
    { name: 'createdDt', label: 'Created', kind: 'date', hidden: true },
  ];
  values: Record<string, unknown> = { code: 'US', desc: 'United States', activeInd: 'Y' };
  form = buildFormGroup(this.fields, this.values);
  readOnly = signal(false);
}

describe('DynamicFormComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  let element: HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
    element = fixture.nativeElement;
    fixture.detectChanges();
  });

  it('shows inputs for editable fields, text for read-only ones and flags under Options', () => {
    expect(element.querySelector('[data-readonly-field="code"]')!.textContent).toContain('US');
    expect(element.querySelector<HTMLInputElement>('#t-desc')!.value).toBe('United States');
    expect(element.querySelector('fieldset')!.textContent).toContain('Active');
    expect(element.textContent).not.toContain('Created');
  });

  it('shows every field as text when the form is read-only', () => {
    fixture.componentInstance.readOnly.set(true);
    fixture.detectChanges();

    expect(element.querySelector('input')).toBeNull();
    expect(element.querySelector('[data-readonly-field="activeInd"]')!.textContent).toContain('Yes');
  });

  it('shows validation messages once a field is touched', () => {
    const input = element.querySelector<HTMLInputElement>('#t-desc')!;
    input.value = ' ';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    expect(element.querySelector('[data-error-for="t-desc"]')!.textContent).toContain('Description is required.');
  });
});
