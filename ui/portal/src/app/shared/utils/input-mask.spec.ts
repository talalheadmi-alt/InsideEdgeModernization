import { formatToMask, maskLiterals, maskPlaceholder, matchesMask, removeMaskLiterals } from './input-mask';

describe('legacy input masks', () => {
  it('needs every required position and allows the optional ones to stay empty', () => {
    expect(matchesMask('(949) 555-1234', '(000) 000-0000')).toBeTrue();
    expect(matchesMask('9495551234', '(000) 000-0000')).toBeTrue();
    expect(matchesMask('949555123', '(000) 000-0000')).toBeFalse();
    expect(matchesMask('94955512345', '(000) 000-0000')).toBeFalse();
    expect(matchesMask('92618', '00000-9999')).toBeTrue();
    expect(matchesMask('92618-1234', '00000-9999')).toBeTrue();
    expect(matchesMask('9261', '00000-9999')).toBeFalse();
  });

  it('treats 9 as an optional digit (the phone mask of most countries)', () => {
    expect(matchesMask('442079460958', '9999999999999999999')).toBeTrue();
    expect(matchesMask('12345678901234567890', '9999999999999999999')).toBeFalse();
    expect(matchesMask('44A', '9999999999999999999')).toBeFalse();
  });

  it('checks letters and any-character positions', () => {
    expect(matchesMask('K1A 0B1', 'L0L 0L0')).toBeTrue();
    expect(matchesMask('11A 0B1', 'L0L 0L0')).toBeFalse();
    expect(matchesMask('SW1A 1AA', 'CCCCCCCCC')).toBeTrue();
  });

  it('accepts a blank value or a blank mask', () => {
    expect(matchesMask('', '(000) 000-0000')).toBeTrue();
    expect(matchesMask('anything', null)).toBeTrue();
  });

  it('removes the literals the masked text boxes do not store', () => {
    expect(maskLiterals('(000) 000-0000')).toBe('() -');
    expect(removeMaskLiterals('92618-1234', '00000-9999')).toBe('926181234');
    expect(removeMaskLiterals('12-3456789', '##-#######')).toBe('123456789');
    expect(removeMaskLiterals('SW1A 1AA', 'CCCCCCCCC')).toBe('SW1A 1AA');
  });

  it('formats stored values and builds placeholders', () => {
    expect(formatToMask('9495551234', '(000) 000-0000')).toBe('(949) 555-1234');
    expect(formatToMask('926181234', '00000-9999')).toBe('92618-1234');
    expect(formatToMask('94955512345678', '(000) 000-0000')).toBe('94955512345678');
    expect(maskPlaceholder('(000) 000-0000')).toBe('(___) ___-____');
  });
});
