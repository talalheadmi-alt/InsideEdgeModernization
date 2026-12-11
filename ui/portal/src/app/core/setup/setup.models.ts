import { PermissionLevel } from '../auth/auth.models';

/** Contracts of /api/setup/tables, /api/setup/lookups and the per-table endpoints under /api/{route}. */

export type SetupFieldType = 'string' | 'integer' | 'decimal' | 'boolean' | 'flag' | 'date' | 'dateTime';
export type SetupDeleteMode = 'None' | 'Soft' | 'Hard';

export interface SetupLookup {
  route: string;
}

export interface SetupField {
  name: string;
  label: string;
  type: SetupFieldType;
  maxLength: number | null;
  required: boolean;
  isKey: boolean;
  keyOrder: number | null;
  /** Created by the database; hidden on create. */
  isGenerated: boolean;
  editableOnCreate: boolean;
  editableOnUpdate: boolean;
  readOnly: boolean;
  isAudit: boolean;
  showInList: boolean;
  sortable: boolean;
  multiline: boolean;
  min: number | null;
  max: number | null;
  minDate: string | null;
  maxDate: string | null;
  precision: number | null;
  scale: number | null;
  defaultValue: string | null;
  lookup: SetupLookup | null;
  /** Not shown by the legacy screen: hidden in the form, but its value is sent back unchanged. */
  hidden?: boolean;
}

export interface SetupTableSchema {
  route: string;
  title: string;
  permission: PermissionLevel;
  canCreate: boolean;
  canEdit: boolean;
  canDelete: boolean;
  deleteMode: SetupDeleteMode;
  hasActiveFlag: boolean;
  keys: string[];
  defaultSort: string;
  fields: SetupField[];
}

/** A row of a setup table. Every row carries its base64 rowVersion. */
export type SetupRecord = Record<string, unknown> & { rowVersion?: string };

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** The only query parameters the list endpoints accept (any other one is read as a field filter). */
export interface SetupListQuery {
  page: number;
  pageSize: number;
  search?: string;
  sortBy?: string;
  desc?: boolean;
  activeOnly?: boolean;
}

export interface LookupItem {
  value: string | number;
  label: string;
}

export interface LookupQuery {
  search?: string;
  /** Resolve one value (returned even when inactive). */
  value?: string | number;
  take?: number;
}
