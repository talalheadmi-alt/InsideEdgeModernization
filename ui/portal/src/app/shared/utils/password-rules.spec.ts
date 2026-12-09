import { FormControl, FormGroup } from '@angular/forms';
import { evaluatePassword, matchingFieldsValidator, passwordRulesValidator } from './password-rules';

describe('password rules', () => {
  it('requires 8 to 30 characters and three character kinds', () => {
    expect(evaluatePassword('Abcdefg1').satisfied).toBeTrue();
    expect(evaluatePassword('abcdefg1!').satisfied).toBeTrue();
    expect(evaluatePassword('ABCDEFG!1').satisfied).toBeTrue();
    expect(evaluatePassword('abcdefgh').satisfied).toBeFalse();
    expect(evaluatePassword('abcdefg1').satisfied).toBeFalse();
    expect(evaluatePassword('Ab1!').satisfied).toBeFalse();
    expect(evaluatePassword('Ab1!'.repeat(8)).satisfied).toBeFalse();
  });

  it('trims like the API', () => {
    expect(evaluatePassword('  Abcdefg1  ').lengthOk).toBeTrue();
  });

  it('validates a control', () => {
    const control = new FormControl('weak', { validators: passwordRulesValidator() });
    expect(control.hasError('passwordRules')).toBeTrue();
    control.setValue('Str0ngPass');
    expect(control.valid).toBeTrue();
  });

  it('flags different confirmation values', () => {
    const group = new FormGroup(
      { a: new FormControl('one'), b: new FormControl('two') },
      { validators: matchingFieldsValidator('a', 'b') },
    );
    expect(group.hasError('mismatch')).toBeTrue();
    group.controls.b.setValue('one');
    expect(group.hasError('mismatch')).toBeFalse();
  });
});
