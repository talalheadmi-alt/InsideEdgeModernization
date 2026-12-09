import { AuthenticationMode } from '../../../core/auth/auth.models';

/** Contracts of GET/PUT /api/me/profile. */

export interface ProfileAddress {
  line1: string | null;
  line2: string | null;
  city: string | null;
  state: string | null;
  zip: string | null;
  country: string | null;
}

export interface ProfilePhone {
  phoneId: number;
  typeCode: string | null;
  typeName: string | null;
  number: string;
  extension: string | null;
  /** base64 */
  rowVersion: string;
}

export interface Profile {
  employeeId: number;
  firstName: string;
  lastName: string;
  fullName: string;
  displayName: string;
  lanId: string | null;
  email: string | null;
  titleCode: string | null;
  titleName: string | null;
  departmentCode: string | null;
  departmentName: string | null;
  address: ProfileAddress;
  phones: ProfilePhone[];
  authenticationMode: AuthenticationMode;
  previousLoginAt: string | null;
  previousLoginIpAddress: string | null;
}

export interface UpdatePhoneRequest {
  phoneId: number;
  number: string;
  extension: string | null;
  rowVersion: string;
}

export interface UpdateProfileRequest {
  phones: UpdatePhoneRequest[];
}

/** "CODE - Name", or whichever part exists. */
export function codeAndName(code: string | null, name: string | null): string {
  if (code && name && code !== name) return `${code} - ${name}`;
  return name || code || '';
}
