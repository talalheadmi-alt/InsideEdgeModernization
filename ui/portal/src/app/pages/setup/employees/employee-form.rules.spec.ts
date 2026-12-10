import { FormControl } from '@angular/forms';
import {
  changesNeedingReason,
  cleanPayrollId,
  dateRangeValidator,
  employeeLabel,
  employmentTypeChoices,
  employmentTypeFits,
  formatShortDate,
  isLanId,
  noAngleBracketsValidator,
  sameDay,
  todayValue,
} from './employee-form.rules';
import { EmployeeDto, EmploymentTypeLookup } from './employees.models';

const TYPES: EmploymentTypeLookup[] = [
  { code: 'CFT', description: 'CONSULTANT FULL-TIME', consultantIndicator: 'Y', employmentTypeIndicator: 'OFFICE', payrollEmailIndicator: 'N' },
  { code: 'DT', description: 'DEDICATED TECH', consultantIndicator: 'N', employmentTypeIndicator: 'TECH  ', payrollEmailIndicator: 'N' },
  { code: 'FD', description: 'FIELD DEPOT', consultantIndicator: 'Y', employmentTypeIndicator: 'TECH  ', payrollEmailIndicator: 'N' },
  { code: 'ALL', description: 'ANY', consultantIndicator: 'N', employmentTypeIndicator: 'ALL', payrollEmailIndicator: 'N' },
  { code: 'RFT', description: 'REGULAR FULL-TIME', consultantIndicator: 'N', employmentTypeIndicator: 'OFFICE', payrollEmailIndicator: 'N' },
];

const STORED = {
  employeeId: 7,
  lastName: 'DOE',
  firstName: 'JOHN',
  employeeTypeCode: 'TECH',
  employmentTypeCode: 'DT',
  hireDate: '2020-01-15T00:00:00',
  termDate: null,
  activeIndicator: 'Y',
  consultantIndicator: 'N',
  shipToHoldIndicator: 'N',
  lastUpdateUserId: 1,
  lastUpdateDate: '2026-01-01T00:00:00',
  rowVersion: 'rv',
} as EmployeeDto;

describe('employee form rules', () => {
  it('filters the employment types like the legacy drpConsultantType', () => {
    expect(employmentTypeChoices(TYPES, 'TECH', 'N').map((t) => t.code)).toEqual(['DT', 'ALL']);
    expect(employmentTypeChoices(TYPES, 'TECH', 'Y').map((t) => t.code)).toEqual(['FD']);
    expect(employmentTypeChoices(TYPES, 'ACC', 'N').map((t) => t.code)).toEqual(['ALL', 'RFT']);
    expect(employmentTypeChoices(TYPES, 'ACC', 'Y').map((t) => t.code)).toEqual(['CFT']);
    expect(employmentTypeFits(TYPES[0], '', 'Y')).toBeFalse();
  });

  it('lists the tracked changes that need a reason code, comparing dates by day', () => {
    const same = { employeeTypeCode: 'tech ', employmentTypeCode: 'DT', hireDate: '2020-01-15T08:30:00', termDate: null, consultantIndicator: 'N', activeIndicator: 'Y' };
    expect(changesNeedingReason(STORED, same)).toEqual([]);
    expect(changesNeedingReason(STORED, { ...same, employeeTypeCode: 'ACC', employmentTypeCode: 'RFT', activeIndicator: 'N', termDate: '2026-12-09T00:00:00', consultantIndicator: 'Y', hireDate: '2021-01-01T00:00:00' })).toEqual([
      'Employee Type',
      'Hire Date',
      'Term Date',
      'Consultant',
      'Active',
      'Employment Type',
    ]);
    expect(sameDay(null, undefined)).toBeTrue();
  });

  it('checks the legacy text boxes', () => {
    expect(isLanId('J.DOE_2-X')).toBeTrue();
    expect(isLanId('ACUATIVE\\JDOE')).toBeFalse();
    expect(isLanId('a@b')).toBeFalse();
    expect(cleanPayrollId('AB-12 #3')).toBe('AB12 3');
    expect(noAngleBracketsValidator()(new FormControl('<B>'))).toEqual({ angleBrackets: true });
    expect(noAngleBracketsValidator()(new FormControl('B'))).toBeNull();
  });

  it('keeps dates inside the smalldatetime range', () => {
    const validate = dateRangeValidator();
    expect(validate(new FormControl('2079-06-06T00:00:00'))).toBeNull();
    expect(validate(new FormControl('2079-06-07T00:00:00'))).toEqual({ dateRange: true });
    expect(validate(new FormControl('1899-12-31T00:00:00'))).toEqual({ dateRange: true });
    expect(validate(new FormControl(null))).toBeNull();
  });

  it('formats dates and names like the legacy form', () => {
    expect(formatShortDate('2026-12-09T15:30:00')).toBe('12/09/2026');
    expect(formatShortDate(null)).toBe('');
    expect(todayValue(new Date(2026, 11, 9, 15, 30))).toBe('2026-12-09T00:00:00');
    expect(employeeLabel({ employeeId: 7, lastName: ' DOE ', firstName: 'JOHN' })).toBe('7 - DOE, JOHN');
    expect(employeeLabel({ employeeId: 7 })).toBe('7');
  });
});
