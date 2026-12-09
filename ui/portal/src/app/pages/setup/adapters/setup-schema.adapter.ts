import { SetupField, SetupRecord, SetupTableSchema } from '../../../core/setup/setup.models';
import { DataTableCellKind, DataTableColumn } from '../../../shared/components/ui/data-table/data-table.component';

/** Maps setup schemas to the generic shared components (which know nothing about setup tables). */

const CELL_KINDS: Record<SetupField['type'], DataTableCellKind> = {
  string: 'text',
  integer: 'integer',
  decimal: 'decimal',
  boolean: 'boolean',
  flag: 'flag',
  date: 'date',
  dateTime: 'dateTime',
};

export function toColumns(schema: SetupTableSchema): DataTableColumn[] {
  return schema.fields
    .filter((field) => field.showInList)
    .map((field) => ({
      key: field.name,
      label: field.label,
      kind: CELL_KINDS[field.type] ?? 'text',
      sortable: field.sortable,
      scale: field.scale,
    }));
}

/** True for soft-deleted rows (active flag 'N'). */
export function isInactive(schema: SetupTableSchema, record: SetupRecord): boolean {
  return schema.hasActiveFlag && String(record['activeInd'] ?? '').toUpperCase() === 'N';
}

/** Label for the delete action of a table, or null when rows cannot be removed. */
export function deleteActionLabel(schema: SetupTableSchema): 'Deactivate' | 'Delete' | null {
  if (!schema.canDelete) return null;
  return schema.deleteMode === 'Soft' ? 'Deactivate' : schema.deleteMode === 'Hard' ? 'Delete' : null;
}
