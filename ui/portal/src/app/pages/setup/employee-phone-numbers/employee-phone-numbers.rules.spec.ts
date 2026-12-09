import { formatPhone, isNorthAmerican, maskPlaceholder, phoneMatchesMask } from './employee-phone-numbers.rules';

describe('employee phone rules', () => {
  it('fills the mask of the country: 0 is a required digit and 9 an optional digit', () => {
    expect(phoneMatchesMask('(949) 555-1234', '(000) 000-0000')).toBeTrue();
    expect(phoneMatchesMask('9495551234', '(000) 000-0000')).toBeTrue();
    expect(phoneMatchesMask('949555123', '(000) 000-0000')).toBeFalse();
    expect(phoneMatchesMask('94955512345', '(000) 000-0000')).toBeFalse();
    expect(phoneMatchesMask('949555123A', '(000) 000-0000')).toBeFalse();
    expect(phoneMatchesMask('441234', '9999999999999999999')).toBeTrue();
    expect(phoneMatchesMask('', '9999999999999999999')).toBeTrue();
  });

  it('accepts anything without a mask and handles letters', () => {
    expect(phoneMatchesMask('anything', null)).toBeTrue();
    expect(phoneMatchesMask('  ', '  ')).toBeTrue();
    expect(phoneMatchesMask('AB12', 'LL00')).toBeTrue();
    expect(phoneMatchesMask('1B12', 'LL00')).toBeFalse();
  });

  it('knows the countries whose numbers are stored with digits only', () => {
    expect(isNorthAmerican('US ', null)).toBeTrue();
    expect(isNorthAmerican('ca', 'N')).toBeTrue();
    expect(isNorthAmerican('PR', 'Y')).toBeTrue();
    expect(isNorthAmerican('GB', 'N')).toBeFalse();
  });

  it('shows stored digits in the shape of the mask', () => {
    expect(formatPhone('9495551234', '(000) 000-0000')).toBe('(949) 555-1234');
    expect(formatPhone('949555', '(000) 000-0000')).toBe('(949) 555');
    expect(formatPhone('9495551234', null)).toBe('9495551234');
    expect(formatPhone('94955512345678', '(000) 000-0000')).toBe('94955512345678');
    expect(formatPhone(null, '(000) 000-0000')).toBe('');
  });

  it('builds a placeholder from the mask', () => {
    expect(maskPlaceholder('(000) 000-0000')).toBe('(___) ___-____');
    expect(maskPlaceholder(null)).toBe('');
  });
});
