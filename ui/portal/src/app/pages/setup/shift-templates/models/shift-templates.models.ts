/** Contracts of /api/shift-templates (legacy EmpShiftTemplate). rowVersion is a base64 string sent back exactly as read. */

/** Menu name of the screen (permission View for reads, Update for writes). */
export const SHIFT_TEMPLATE_MENU = 'EmpShiftTemplate';

/**
 * What the legacy grid lets change in a template row today: nothing once it ended ("None"), only the end date, hours
 * and costs of the current template ("Limited"), everything otherwise ("All").
 */
export type TemplateEditable = 'None' | 'Limited' | 'All';

/** A technician of the legacy list (TECH employees active with a 360 valid employment type, or with a template). */
export interface ShiftTechnician {
  employeeId: number;
  lastName: string;
  firstName: string;
  /** "Last, First": the legacy "Tech Name" column. */
  fullName: string;
  city?: string | null;
  state?: string | null;
  zip?: string | null;
  country?: string | null;
  activeIndicator: string;
  consultantIndicator: string;
  zone?: number | null;
  titleDescription?: string | null;
}

export interface PagedTechnicians {
  items: ShiftTechnician[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** The Shift Parameter of a technician: the values new template rows copy. Times are "HH:MM". */
export interface ShiftParameter {
  employeeId: number;
  travelFromHours: number;
  travelToHours: number;
  travelMaxHours: number;
  alternateTravelToHours: number;
  startTime: string;
  endTime: string;
  snapTimeHours: number;
  overtimeHours: number;
  costPerKm: number;
  costPerHour: number;
  costOvertime: number;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  lastUpdateName?: string | null;
  rowVersion: string;
}

/** One row of the Shift Template grid: one recurrence (week day) of a technician between two dates. */
export interface ShiftTemplateRow {
  templateId: number;
  employeeId: number;
  startDate: string;
  endDate?: string | null;
  recurrence: string;
  startTime: string;
  endTime: string;
  travelToHours: number;
  travelFromHours: number;
  travelMaxHours: number;
  snapTimeHours: number;
  costPerKm: number;
  costPerHour: number;
  costOvertime: number;
  alternateTravelToHours: number;
  overtimeHours: number;
  lastUpdateUserId: number;
  lastUpdateDate: string;
  rowVersion: string;
  editable: TemplateEditable;
}

/** The screen data of one technician. today is the server date the rules use ("2026-03-10T00:00:00"). */
export interface ShiftTemplateDetails {
  technician: ShiftTechnician;
  /** employee.emp_360_valid_ind: Y or N. */
  arsValidIndicator: string;
  parameter?: ShiftParameter | null;
  templates: ShiftTemplateRow[];
  today: string;
}

/** An active recurrence (MON, TUE, ...). */
export interface RecurrenceLookup {
  code: string;
  description: string;
}

/** A match of the last name search (one per technician). */
export interface TechnicianSearchResult {
  employeeId: number;
  lastName: string;
  firstName: string;
  employeeTypeDescription?: string | null;
  activeIndicator: string;
  regionDescription?: string | null;
}

export interface ShiftParameterRequest {
  travelFromHours: number | null;
  travelToHours: number | null;
  travelMaxHours: number | null;
  alternateTravelToHours: number | null;
  startTime: string;
  endTime: string;
  snapTimeHours: number | null;
  overtimeHours: number | null;
  costPerKm: number | null;
  costPerHour: number | null;
  costOvertime: number | null;
  arsValidIndicator: string;
  /** Required to change an existing parameter. */
  rowVersion?: string;
}

export interface ShiftTemplateRowRequest {
  startDate: string | null;
  endDate: string | null;
  recurrence: string;
  startTime: string;
  endTime: string;
  travelToHours: number | null;
  travelFromHours: number | null;
  travelMaxHours: number | null;
  snapTimeHours: number | null;
  costPerKm: number | null;
  costPerHour: number | null;
  costOvertime: number | null;
  alternateTravelToHours: number | null;
  overtimeHours: number | null;
  /** Required to change an existing row. */
  rowVersion?: string;
}

/** The legacy Add Template ("Enter Template Dates"): one row per chosen recurrence. */
export interface AddTemplateRequest {
  startDate: string | null;
  endDate: string | null;
  recurrences: string[];
}

export interface TechnicianListQuery {
  page: number;
  pageSize: number;
  employeeId?: number;
  sortBy?: string;
  desc?: boolean;
}
