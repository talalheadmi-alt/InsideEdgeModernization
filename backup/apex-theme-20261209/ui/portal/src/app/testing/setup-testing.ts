import { SetupField, SetupTableSchema } from '../core/setup/setup.models';

/** Test-only builders for setup table schemas. */

export function makeField(overrides: Partial<SetupField> & { name: string }): SetupField {
  return {
    label: overrides.name,
    type: 'string',
    maxLength: 50,
    required: false,
    isKey: false,
    keyOrder: null,
    isGenerated: false,
    editableOnCreate: true,
    editableOnUpdate: true,
    readOnly: false,
    isAudit: false,
    showInList: true,
    sortable: true,
    multiline: false,
    min: null,
    max: null,
    minDate: null,
    maxDate: null,
    precision: null,
    scale: null,
    defaultValue: null,
    lookup: null,
    ...overrides,
  };
}

/** A "countries" table: key countryCd, description, Y/N active flag and two audit columns. */
export function makeSchema(overrides: Partial<SetupTableSchema> = {}): SetupTableSchema {
  return {
    route: 'countries',
    title: 'Countries',
    permission: 'Update',
    canCreate: true,
    canEdit: true,
    canDelete: true,
    deleteMode: 'Soft',
    hasActiveFlag: true,
    keys: ['countryCd'],
    defaultSort: 'countryCd',
    fields: [
      makeField({ name: 'countryCd', label: 'Country code', isKey: true, keyOrder: 1, required: true, maxLength: 3, editableOnUpdate: false }),
      makeField({ name: 'countryDesc', label: 'Description', required: true, maxLength: 40 }),
      makeField({ name: 'activeInd', label: 'Active', type: 'flag', maxLength: 1, defaultValue: 'Y' }),
      makeField({ name: 'lastUpdateUserId', label: 'Last updated by', type: 'integer', isAudit: true, editableOnCreate: false, editableOnUpdate: false, readOnly: true, showInList: false }),
      makeField({ name: 'lastUpdateDt', label: 'Last updated', type: 'dateTime', isAudit: true, editableOnCreate: false, editableOnUpdate: false, readOnly: true, showInList: false }),
    ],
    ...overrides,
  };
}
