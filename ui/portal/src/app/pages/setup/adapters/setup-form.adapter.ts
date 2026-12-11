import { Observable, map, of } from 'rxjs';
import { SetupField, SetupRecord, SetupTableSchema } from '../../../core/setup/setup.models';
import { FormFieldConfig, FormFieldKind } from '../../../shared/components/form/dynamic-form/dynamic-form.models';
import { LookupOption, LookupSource } from '../../../shared/components/form/lookup-select/lookup-select.component';

export type RecordDialogMode = 'view' | 'create' | 'edit';

/** Searches a lookup table; provided by the page (wraps SetupApiService.lookups). */
export type LookupSearch = (route: string, query: { search?: string; value?: string | number }) => Observable<LookupOption[]>;

function kindFor(field: SetupField): FormFieldKind {
  if (field.lookup) return 'lookup';
  switch (field.type) {
    case 'flag':
      return 'flag';
    case 'boolean':
      return 'checkbox';
    case 'integer':
      return 'integer';
    case 'decimal':
      return 'decimal';
    case 'date':
      return 'date';
    case 'dateTime':
      return 'dateTime';
    default:
      return field.multiline ? 'textarea' : 'text';
  }
}

export function lookupSource(route: string, search: LookupSearch): LookupSource {
  return {
    search: (term) => search(route, { search: term }),
    resolve: (value) => search(route, { value }).pipe(map((items) => items[0] ?? null)),
  };
}

/** Form fields for a dialog mode. Audit columns are shown in the dialog footer instead. */
export function toFormFields(schema: SetupTableSchema, mode: RecordDialogMode, search?: LookupSearch): FormFieldConfig[] {
  return schema.fields
    .filter((field) => !field.isAudit)
    .map((field) => {
      const editable = mode === 'create' ? field.editableOnCreate : mode === 'edit' ? field.editableOnUpdate : false;
      const hidden = !!field.hidden || (mode === 'create' && !field.editableOnCreate);
      const kind = kindFor(field);
      return {
        name: field.name,
        label: field.label,
        kind: kind === 'lookup' && (!search || !editable) ? 'text' : kind,
        required: field.required,
        readOnly: !editable,
        hidden,
        maxLength: field.maxLength,
        min: field.min,
        max: field.max,
        precision: field.precision,
        scale: field.scale,
        minDate: field.minDate,
        maxDate: field.maxDate,
        wide: field.multiline,
        lookup: field.lookup && search ? lookupSource(field.lookup.route, search) : null,
      } satisfies FormFieldConfig;
    });
}

/** Initial values of a new record: the column defaults (for example activeInd 'Y'). */
export function defaultValues(schema: SetupTableSchema): SetupRecord {
  const values: SetupRecord = {};
  for (const field of schema.fields) {
    if (field.defaultValue !== null && field.defaultValue !== undefined) {
      values[field.name] = field.defaultValue;
    } else if (field.type === 'boolean' && field.editableOnCreate) {
      values[field.name] = false;
    }
  }
  return values;
}

function normalize(field: SetupField, value: unknown): unknown {
  if (value === undefined) return null;
  if (typeof value === 'string') {
    const trimmed = value.trim();
    if (trimmed === '') return null;
    if (field.type === 'integer' || field.type === 'decimal') {
      const number = Number(trimmed);
      return Number.isFinite(number) ? number : trimmed;
    }
    return trimmed;
  }
  return value;
}

/**
 * Request body: POST sends the fields editable on create; PUT sends every field editable on update plus
 * rowVersion (a missing non-nullable value would otherwise be kept, a missing nullable one cleared).
 */
export function buildPayload(
  schema: SetupTableSchema,
  mode: 'create' | 'edit',
  formValue: Record<string, unknown>,
  record: SetupRecord = {},
): Record<string, unknown> {
  const body: Record<string, unknown> = {};
  for (const field of schema.fields) {
    const editable = mode === 'create' ? field.editableOnCreate : field.editableOnUpdate;
    if (!editable) continue;
    const value = field.name in formValue ? formValue[field.name] : record[field.name];
    body[field.name] = normalize(field, value);
  }
  if (mode === 'edit') {
    body['rowVersion'] = record.rowVersion ?? null;
  }
  return body;
}

/** Key values of the record being created (for the duplicate check). */
export function keyValuesFromForm(schema: SetupTableSchema, formValue: Record<string, unknown>): unknown[] | null {
  const values = schema.keys.map((key) => {
    const field = schema.fields.find((f) => f.name === key);
    return field ? normalize(field, formValue[key]) : null;
  });
  return values.every((value) => value !== null && value !== undefined) ? values : null;
}

/** A lookup search that always returns nothing (used where lookups are not wired). */
export const noLookups: LookupSearch = () => of([]);
