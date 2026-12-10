import { FormControl } from '@angular/forms';
import { of, throwError } from 'rxjs';
import { LookupOption } from '../../../shared/components/form/lookup-select/lookup-select.component';
import {
  amountValidator,
  digitsOnly,
  digitsRangeValidator,
  employeeLabel,
  employeeLookupSource,
  formatLegacyDate,
  latestYear,
  notAfterTodayValidator,
  numberOrNull,
  registrationDateValidator,
  toLegacyText,
  yearValidator,
} from './truck-form.rules';
import { TruckEmployeeOption } from './trucks.models';

describe('truck form rules', () => {
  const today = (): Date => new Date(2026, 11, 9);

  it('upper-cases the legacy text boxes and strips < and >', () => {
    expect(toLegacyText('1gc<wg>afp')).toBe('1GCWGAFP');
    expect(toLegacyText('a <b>', false)).toBe('a b');
    expect(digitsOnly('12a-3')).toBe('123');
  });

  it('treats blank and 0 as empty numbers (the legacy procedure stores NULL)', () => {
    expect(numberOrNull('')).toBeNull();
    expect(numberOrNull('0')).toBeNull();
    expect(numberOrNull(' 12 ')).toBe(12);
  });

  it('checks the truck number, cap number and mileage ranges', () => {
    const truck = digitsRangeValidator(1, 32767, 'truckRange');
    expect(truck(new FormControl('32767'))).toBeNull();
    expect(truck(new FormControl('32768'))).toEqual({ truckRange: true });
    expect(truck(new FormControl('0'))).toEqual({ truckRange: true });
    expect(truck(new FormControl(''))).toBeNull();
  });

  it('accepts a year up to two years after the current year', () => {
    const validate = yearValidator(today);
    expect(latestYear(today())).toBe(2028);
    expect(validate(new FormControl('2028'))).toBeNull();
    expect(validate(new FormControl('1998'))).toBeNull();
    expect(validate(new FormControl('0'))).toBeNull();
    expect(validate(new FormControl('2029'))).toEqual({ yearRange: 2028 });
  });

  it('keeps the registration date in the range of the legacy picker', () => {
    const validate = registrationDateValidator();
    expect(validate(new FormControl('2079-06-06T00:00:00'))).toBeNull();
    expect(validate(new FormControl(null))).toBeNull();
    expect(validate(new FormControl('2079-06-07T00:00:00'))).toEqual({ registrationRange: true });
    expect(validate(new FormControl('1899-12-31T00:00:00'))).toEqual({ registrationRange: true });
  });

  it('accepts a maintenance amount of 6 whole digits and 2 decimals', () => {
    const validate = amountValidator();
    expect(validate(new FormControl('999999.99'))).toBeNull();
    expect(validate(new FormControl(''))).toBeNull();
    expect(validate(new FormControl('1000000'))).toEqual({ amountRange: true });
    expect(validate(new FormControl('12.345'))).toEqual({ amountRange: true });
  });

  it('refuses a maintenance date later than today', () => {
    const validate = notAfterTodayValidator(today);
    expect(validate(new FormControl('2026-12-09T00:00:00'))).toBeNull();
    expect(validate(new FormControl('2026-12-10T00:00:00'))).toEqual({ futureDate: true });
  });

  it('formats dates like the legacy grid', () => {
    expect(formatLegacyDate('2026-12-01T15:30:00.997')).toBe('12/01/2026');
    expect(formatLegacyDate(null)).toBe('');
  });

  it('labels an employee with type, state, truck and the inactive mark', () => {
    const employee: TruckEmployeeOption = { employeeId: 7, lastName: 'DOE', firstName: 'JANE', employeeTypeCode: 'TECH', state: 'NJ', activeIndicator: 'Y', assignedTruckNumber: 640 };
    expect(employeeLabel(employee)).toBe('DOE, JANE (TECH, NJ) - Truck 640');
    expect(employeeLabel({ employeeId: 8, lastName: 'LEE', activeIndicator: 'N' })).toBe('LEE - inactive');
  });

  it('searches employees on the server and remembers the rows it showed', () => {
    const known = new Map<number, TruckEmployeeOption>();
    const find = jasmine.createSpy('find').and.returnValue(of({ employeeId: 9, lastName: 'OLD', activeIndicator: 'N' }));
    const source = employeeLookupSource(() => of([{ employeeId: 7, lastName: 'DOE', firstName: 'JANE', activeIndicator: 'Y' }]), find, known);
    let options: LookupOption[] = [];
    source.search('do').subscribe((result) => (options = result));
    expect(options).toEqual([{ value: 7, label: 'DOE, JANE' }]);
    expect(known.has(7)).toBeTrue();

    let resolved: LookupOption | null = null;
    source.resolve(7).subscribe((option) => (resolved = option));
    expect(find).not.toHaveBeenCalled();
    source.resolve(9).subscribe((option) => (resolved = option));
    expect(resolved!).toEqual({ value: 9, label: 'OLD - inactive' });

    const failing = employeeLookupSource(() => of([]), () => throwError(() => new Error('gone')), new Map());
    failing.resolve(5).subscribe((option) => (resolved = option));
    expect(resolved!).toEqual({ value: 5, label: '5' });
  });
});
