import { FormControl, FormGroup } from '@angular/forms';
import { applyProblemToForm, serverError } from './form-errors';

describe('applyProblemToForm', () => {
  it('puts API messages on the matching controls and returns the rest', () => {
    const form = new FormGroup({ picCd: new FormControl('ABCDEFGH'), picCdDesc: new FormControl('x') });

    const unmatched = applyProblemToForm(form, {
      status: 400,
      errors: { picCd: ['The field PicCd must be a string with a maximum length of 7.'], '': ['Form level.'], other: ['Unknown field.'] },
    });

    expect(serverError(form.controls.picCd)).toBe('The field PicCd must be a string with a maximum length of 7.');
    expect(form.controls.picCd.touched).toBeTrue();
    expect(serverError(form.controls.picCdDesc)).toBeNull();
    expect(unmatched).toEqual(['Form level.', 'Unknown field.']);
  });

  it('clears the API message on the next edit', () => {
    const form = new FormGroup({ name: new FormControl('a') });
    applyProblemToForm(form, { status: 400, errors: { name: ['Bad.'] } });
    form.controls.name.setValue('b');
    expect(serverError(form.controls.name)).toBeNull();
  });

  it('maps API field names to control names', () => {
    const form = new FormGroup({ phone: new FormControl('') });
    applyProblemToForm(form, { status: 400, errors: { 'phones[0].number': ['Too long.'] } }, { 'phones[0].number': 'phone' });
    expect(serverError(form.controls.phone)).toBe('Too long.');
  });
});
