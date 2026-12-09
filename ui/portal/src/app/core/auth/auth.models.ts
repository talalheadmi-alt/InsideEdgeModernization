/** Contracts of /api/auth and /api/me. Enum values are serialized as strings by the API. */

export type AuthenticationMode = 'InsidEdge' | 'Windows';
export type PasswordState = 'Ok' | 'ExpiringSoon' | 'ChangeRequired' | 'Expired' | 'ResetRequired';
export type PasswordKind = 'Regular' | 'Temporary';
export type PermissionLevel = 'None' | 'View' | 'Update';

export interface LoginRequest {
  mode: AuthenticationMode;
  userName: string;
  password: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
}

export interface AuthenticatedUser {
  employeeId: number;
  fullName: string;
  displayName: string;
  email: string | null;
  departmentId: string | null;
  authenticationMode: AuthenticationMode;
  passwordChangeRequired: boolean;
}

export interface PasswordInfo {
  state: PasswordState;
  kind: PasswordKind;
  expiresAt: string | null;
  daysUntilExpiry: number;
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
  user: AuthenticatedUser;
  password: PasswordInfo | null;
}

export interface MenuPermission {
  menuId: number;
  parentMenuId: number;
  menuName: string;
  displayName: string;
  level: PermissionLevel;
}

export interface OperationPermission {
  operationId: number;
  menuId: number;
  menuName: string;
  operationName: string;
  level: PermissionLevel;
}

export interface CurrentUserResponse {
  user: AuthenticatedUser;
  previousLoginAt: string | null;
  previousLoginIpAddress: string | null;
  menus: MenuPermission[];
  operations: OperationPermission[];
}

/** Where the session stands. `passwordChangeRequired` sessions may only call change-password. */
export type AuthStatus = 'unknown' | 'signedOut' | 'signedIn' | 'passwordChangeRequired';

/** Why a sign-in page was opened without the user asking for it. */
export type SignInReason = 'session-ended' | 'signed-out-elsewhere';
