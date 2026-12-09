import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { invalidEmailIn } from '../../../../shared/utils/legacy-email';

/**
 * Helpers the Client Inventory and Client Receiving report screens share (legacy MaintainUnified grid rules).
 * Each screen keeps its own components, models and API service.
 */

/** A dropdown value and its text from the API (frequencies, formats). */
export interface ReportCodeOption {
  value: string;
  label: string;
}

/** An app_lookup value (report type, shortages). */
export interface ReportLookupOption {
  value: number;
  label: string;
}

export interface ReportClientOption {
  clientId: number;
  clientName: string;
  activeInd: string;
}

export interface ReportContractOption {
  clientId: number;
  contractCd: string;
  contractName?: string | null;
  endDt: string;
}

export interface SerialAttributeOption {
  /** "templateId-attributeId" */
  id: string;
  /** "Template - Attribute" */
  label: string;
}

/** allowMultipleContracts: Update on the legacy sub-form permission (several contracts, contract optional). */
export interface ReportOptions {
  allowMultipleContracts: boolean;
}

/** Most serial attributes the legacy picker allows. */
export const MAX_SERIAL_ATTRIBUTES = 3;

/** The first address of a ';' separated list that is not an e-mail address, or null. */
export function invalidEmail(value: string | null | undefined): string | null {
  return invalidEmailIn(value, ';');
}

/** Validator: every non-blank address of the ';' separated list is an e-mail address ("Invalid Email Address"). */
export function emailListValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const bad = invalidEmail(control.value as string);
    return bad ? { email: bad } : null;
  };
}

/** "A, B,,A" -> ["A", "B"] (the columns store the items separated by ','). */
export function splitList(value: string | null | undefined): string[] {
  const items = (value ?? '')
    .split(',')
    .map((item) => item.trim())
    .filter((item) => item.length > 0);
  return Array.from(new Set(items));
}

/** ["A", "B"] -> "A,B"; nothing -> null. */
export function joinList(items: readonly string[]): string | null {
  const list = splitList(items.join(','));
  return list.length ? list.join(',') : null;
}

/** Toggles an item of a picked list; with a limit the item is not added once the limit is reached. */
export function toggleItem(items: readonly string[], item: string, checked: boolean, limit?: number): string[] {
  const without = items.filter((i) => i !== item);
  if (!checked) return without;
  if (limit !== undefined && limit > 0 && without.length >= limit) return [...items];
  return [...without, item];
}

/** The text of a value from a list, or the value itself. */
export function labelOf<T extends { label: string }>(options: readonly T[], match: (option: T) => boolean, fallback: string): string {
  return options.find(match)?.label ?? fallback;
}
