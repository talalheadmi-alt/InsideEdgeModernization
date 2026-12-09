/** Contracts of /api/operations (legacy Operations Master, dbo.operation). rowVersion is base64, sent back as read. */
export type Flag = 'Y' | 'N';

export interface OperationDto {
  operId: number;
  menuId: number;
  menuName: string;
  operName: string;
  activeInd: Flag;
  lastUpdateUserId: number;
  lastUpdateDt: string;
  lastUpdateUserName?: string | null;
  rowVersion: string;
  /** The operation named like its menu: the menu's own permission; only Active can change here. */
  isMenuOperation: boolean;
}

export interface OperationCreateRequest {
  menuId: number;
  operName: string;
  activeInd: Flag;
}

export interface OperationUpdateRequest extends OperationCreateRequest {
  rowVersion: string;
}

/** A menu of the Menu Name list (legacy GetMenuList: every menu ordered by name). */
export interface OperationMenuOption {
  menuId: number;
  menuName: string;
}

/** Legacy menu name of the screen (View for reads, Update for writes). */
export const OPERATIONS_MASTER_MENU = 'Operations Master';

export const OPERATION_NAME_MAX = 50;
