/** Contracts of /api/business-data (legacy XmlMaintenance over BusinessData.xml). */
export interface BusinessDataRoot {
  name: string;
  rowCount: number;
}

/** One row; all four legacy columns are free text and may be empty. */
export interface BusinessDataRow {
  seqNum: string;
  displayMember: string;
  valueMember: string;
  comment: string;
}

export interface BusinessDataRootDetail {
  name: string;
  rows: BusinessDataRow[];
}

export interface SaveBusinessDataRootRequest {
  rows: BusinessDataRow[];
}

export const BUSINESS_DATA_MENU = 'BusinessData Maintenance';

/** Legacy texts of XmlMaintenance. */
export const CONFIRM_SAVE_TITLE = 'Confirm Save';
export const CONFIRM_SAVE_TEXT = 'You are about to change the sensitive Business data required for the program\n Are really sure you want to save the change?';
export const SAVED_TEXT = 'Business Data Saved';
export const ENTER_NODE_NAME = 'Enter Node Name.';
