import { of } from 'rxjs';
import { makeField, makeSchema } from '../../testing/setup-testing';
import { LookupSearch, buildPayload, defaultValues, keyValuesFromForm, lookupSource, toFormFields } from './setup-form.adapter';
import { deleteActionLabel, isInactive, toColumns } from './setup-schema.adapter';

describe('setup schema adapter', () => {
  it('lists the columns shown in the list', () => {
    expect(toColumns(makeSchema()).map((column) => [column.key, column.kind])).toEqual([
      ['countryCd', 'text'],
      ['countryDesc', 'text'],
      ['activeInd', 'flag'],
    ]);
  });

  it('recognizes inactive rows', () => {
    expect(isInactive(makeSchema(), { activeInd: 'n' })).toBeTrue();
    expect(isInactive(makeSchema(), { activeInd: 'Y' })).toBeFalse();
    expect(isInactive(makeSchema({ hasActiveFlag: false }), { activeInd: 'N' })).toBeFalse();
  });

  it('names the delete action after the delete mode', () => {
    expect(deleteActionLabel(makeSchema())).toBe('Deactivate');
    expect(deleteActionLabel(makeSchema({ deleteMode: 'Hard' }))).toBe('Delete');
    expect(deleteActionLabel(makeSchema({ deleteMode: 'None' }))).toBeNull();
    expect(deleteActionLabel(makeSchema({ canDelete: false }))).toBeNull();
  });
});

describe('setup form adapter', () => {
  const schema = makeSchema({
    route: 'states',
    keys: ['stateCd'],
    fields: [
      makeField({ name: 'stateId', type: 'integer', isGenerated: true, editableOnCreate: false, editableOnUpdate: false, readOnly: true }),
      makeField({ name: 'stateCd', isKey: true, keyOrder: 1, required: true, editableOnUpdate: false }),
      makeField({ name: 'countryCd', lookup: { route: 'countries' } }),
      makeField({ name: 'notes', multiline: true }),
      makeField({ name: 'rate', type: 'decimal', precision: 5, scale: 2 }),
      makeField({ name: 'activeInd', type: 'flag', defaultValue: 'Y' }),
      makeField({ name: 'billable', type: 'boolean' }),
      makeField({ name: 'lastUpdateDt', type: 'dateTime', isAudit: true, editableOnCreate: false, editableOnUpdate: false, readOnly: true }),
    ],
  });
  const search: LookupSearch = () => of([]);

  it('hides generated columns on create, locks keys on edit and leaves audit columns out', () => {
    const create = toFormFields(schema, 'create', search);
    expect(create.map((field) => field.name)).not.toContain('lastUpdateDt');
    expect(create.find((field) => field.name === 'stateId')!.hidden).toBeTrue();
    expect(create.find((field) => field.name === 'stateCd')!.readOnly).toBeFalse();

    const edit = toFormFields(schema, 'edit', search);
    expect(edit.find((field) => field.name === 'stateCd')!.readOnly).toBeTrue();
    expect(edit.find((field) => field.name === 'stateId')!.hidden).toBeFalse();

    expect(toFormFields(schema, 'view', search).every((field) => field.readOnly)).toBeTrue();
  });

  it('maps field types to form controls', () => {
    const kinds = Object.fromEntries(toFormFields(schema, 'edit', search).map((field) => [field.name, field.kind]));
    expect(kinds).toEqual({
      stateId: 'integer',
      stateCd: 'text',
      countryCd: 'lookup',
      notes: 'textarea',
      rate: 'decimal',
      activeInd: 'flag',
      billable: 'checkbox',
    });
    // Without a lookup search, or when read-only, a lookup field is plain text.
    expect(toFormFields(schema, 'edit').find((field) => field.name === 'countryCd')!.kind).toBe('text');
    expect(toFormFields(schema, 'view', search).find((field) => field.name === 'countryCd')!.kind).toBe('text');
  });

  it('resolves lookup labels through the search function', () => {
    const calls: unknown[] = [];
    const source = lookupSource('countries', (route, query) => {
      calls.push([route, query]);
      return of([{ value: 'US', label: 'United States' }]);
    });
    let label: string | undefined;
    source.resolve('US').subscribe((option) => (label = option?.label));

    expect(label).toBe('United States');
    expect(calls).toEqual([['countries', { value: 'US' }]]);
  });

  it('starts new records with the column defaults', () => {
    expect(defaultValues(schema)).toEqual({ activeInd: 'Y', billable: false });
  });

  it('builds the create body from the fields editable on create', () => {
    const form = { stateCd: ' NY ', countryCd: 'US', notes: '  ', rate: '12.5', activeInd: 'Y', billable: true };
    expect(buildPayload(schema, 'create', form)).toEqual({
      stateCd: 'NY',
      countryCd: 'US',
      notes: null,
      rate: 12.5,
      activeInd: 'Y',
      billable: true,
    });
  });

  it('builds the update body with every editable field and the row version', () => {
    const record = { stateId: 7, stateCd: 'NY', countryCd: 'US', notes: 'old', rate: 1, activeInd: 'Y', billable: false, rowVersion: 'AAA=' };
    expect(buildPayload(schema, 'edit', { notes: 'new' }, record)).toEqual({
      countryCd: 'US',
      notes: 'new',
      rate: 1,
      activeInd: 'Y',
      billable: false,
      rowVersion: 'AAA=',
    });
  });

  it('reads the key of a new record from the form', () => {
    expect(keyValuesFromForm(schema, { stateCd: ' NY ' })).toEqual(['NY']);
    expect(keyValuesFromForm(schema, { stateCd: ' ' })).toBeNull();
  });
});
