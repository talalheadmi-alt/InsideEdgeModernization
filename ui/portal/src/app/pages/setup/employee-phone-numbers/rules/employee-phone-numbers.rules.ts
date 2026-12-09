import { formatToMask, matchesMask, maskPlaceholder as sharedMaskPlaceholder } from '../../../../shared/utils/input-mask';

/** Phone rules of the legacy employee screens, mirrored from the API (PhoneNumberRules). */

/** Legacy message 8018. */
export const DUPLICATE_PHONE_TYPE_MESSAGE = 'More than one record cannot be saved with the same Phone Type.';
/** Legacy message 6. */
export const PRIORITY_MESSAGE = 'Enter a priority between 0 and 255.';
/** Legacy message 111153. */
export const CONFIRM_DELETE_MESSAGE = 'Are you sure you want to delete this record.';
/** Legacy message 528. */
export const ENTER_EMPLOYEE_ID_MESSAGE = 'Please Enter Employee ID.';
/** Legacy message 821. */
export const VALID_LAST_NAME_MESSAGE = 'Please enter a valid Employee Last Name.';

export const NUMBER_MAX_LENGTH = 20;
export const EXTENSION_MAX_LENGTH = 10;

/** True when the number fills the country phone mask (see matchesMask). A blank mask accepts any number. */
export function phoneMatchesMask(value: string, mask: string | null | undefined): boolean {
  return matchesMask(value, mask);
}

/** "US", "CA" or a US territory: the number is stored with digits only. */
export function isNorthAmerican(country: string | null | undefined, usTerritoryIndicator: string | null | undefined): boolean {
  const code = (country ?? '').trim().toUpperCase();
  return code === 'US' || code === 'CA' || (usTerritoryIndicator ?? '').trim().toUpperCase() === 'Y';
}

/** Shows stored digits in the shape of the mask ("9495551234" with "(000) 000-0000" gives "(949) 555-1234"). */
export function formatPhone(value: string | null | undefined, mask: string | null | undefined): string {
  return formatToMask(value, mask);
}

/** The mask of a country with its placeholders replaced by "_" for a placeholder text ("(___) ___-____"). */
export function maskPlaceholder(mask: string | null | undefined): string {
  return sharedMaskPlaceholder(mask);
}
