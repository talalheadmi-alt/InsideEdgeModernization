# Legacy discovery: Employees group (menu 43) and Labor group (menu 52)

Read-only investigation of `C:\Users\talhadmi\source\repos\insidedge-wcf-develop_new\insidedge-wcf-develop_new\Acuative.InsidEdge`.
No code, file or database was changed or contacted. Paths below are relative to that root.

Abbreviations: **GMF** = `TelSource.InsidEdge.PresentationTier\GenericMaintanceForm.cs`, **GFC** =
`TelSource.InsidEdge.BusinessTier\GenericFormComponent.cs`, **EC** = `TelSource.InsidEdge.BusinessTier\EmployeeComponent.cs`,
**BF** = `TelSource.InsidEdge.PresentationTier\BaseForm.cs`, **CU** = `TelSource.InsidEdge.PresentationTier\Utilities\CommonUtility.cs`,
**MF** = `TelSource.InsidEdge.PresentationTier\MainForm.cs`.

## 1. Summary

All 15 menu items are visible (`display_ind = Y`, `active_ind = Y` in `analysis\insidedge-business\evidence\catalog-menus.csv`).
They split into two kinds of screens:

| Menu id | Caption (display name) | menu_name (permission key) | Legacy form | Table | New route |
|---|---|---|---|---|---|
| 34 | Department Codes | `Department Codes` | GMF | `department` | `departments` |
| 37 | Employees | `Employee` | `Employee\EmployeeProfile.cs` | `employee` (+ tabs) | `employees` |
| 38 | Employee Phone Types | `Employee Phone Type` | GMF | `emp_phone_type` | `employee-phone-types` |
| 40 | Employee Skill Codes | `Employee Skill Codes` | GMF | `emp_skill_set` | `employee-skills` |
| 41 | Employee Title Codes | `Employee Title Codes` | GMF | `emp_title` | `employee-titles` |
| 42 | Employee Types | `Employee Type Codes` | GMF | `emp_type` | `employee-types` |
| 44 | Employee Sales Quota | `EmpSalesCommission` | `Employee\EmpSalesCommission.cs` | `employee`, `emp_quota_setup`, `emp_quota_percentages` | `employee-sales-quota` |
| 171 | Assign Skill Codes | `Employee Skill Assignment` | `Employee\EmployeeSkillAssignment.cs` | `emp_emp_skill_set` | `employee-skill-assignment` |
| 175 | Employee Phone Numbers | `EmpPhone` | `Employee\EmpPhone.cs` | `emp_phone_num` | `employee-phone-numbers` |
| 26 | Appointment Types | `Confirmed Appointment` | GMF | `confirmed_apptmt` | `appointment-types` |
| 53 | Labor Class Codes | `Labor Class` | GMF | `labor_class` | `labor-classes` |
| 54 | Labor Codes | `Labor Codes` | `Labor\LaborCodesandRates.cs` | `labor` | `labor-codes` |
| 55 | Labor Code Types | `Labor Type` | GMF | `labor_type` | `labor-types` |
| 70 | Labor Ticket Types | `Order Labor Types` | GMF | `order_labor_type` | `labor-ticket-types` |
| 172 | Severity Levels | `SeverityLevels` | GMF | `severity_level` | `severity-levels` |

Routing evidence: MF:851-882 (Employee, Employee Skill Assignment, Labor Codes, EmpSalesCommission), MF:1009-1083 (the GMF list,
which contains all nine GMF screens above), MF:1213-1217 (`default: openForm(strFormName)`, used by `EmpPhone`, which is not in
the switch; MF:2455-2470 creates the class `TelSource.InsidEdge.PresentationTier.EmpPhone` by reflection).

Key findings:

- **Nine screens are grid screens of GenericMaintanceForm.** They share one editable grid with buttons Reset, New, Print, Save,
  Close. None of them has Delete, Comments or any popup. All entry is forced to UPPER case. Save writes plain SQL INSERT/UPDATE
  with `last_update_userid`, `last_update_dt` and a `curr_timestamp` concurrency check. The only per-table differences are the
  columns, the read query and a few column rules (Appointment due time, Severity integer columns, Employee Type indicators).
- **Six screens are dedicated forms** with their own search, validation, procedures and messages: Employees, Employee Sales
  Quota, Assign Skill Codes, Employee Phone Numbers, Labor Codes (and its Labor Class popup).
- **No screen in this batch deletes a master row.** Child-row deletes exist only in Employee Phone Numbers (phones), Assign
  Skill Codes (skill assignments), Employee Sales Quota (unsaved quota rows only) and the Employee tabs.
- **No in-use checks** exist anywhere in this batch. Duplicate keys are caught only on the client (grid compare or a
  `COUNT(*)` query for Labor Codes); a primary-key violation that slips through shows the general error 119.
- Several legacy defects affect parity testing (section 18). The most visible: Labor Codes saves the **Labor Type text as the tax
  code** when no tax row is selected; Sales Quota's duplicate-percentage message 1038 can never fire; the GMF date and
  mask checks are not applied to these tables.

## 2. Shared behaviour of the nine GenericMaintanceForm screens

This section applies to Department Codes, Employee Phone Types, Employee Skill Codes, Employee Title Codes, Employee Types,
Appointment Types, Labor Class Codes, Labor Code Types, Labor Ticket Types and Severity Levels. Each entity section only lists
what differs.

### 2.1 Opening, title and permission

- MF:1076-1082 creates `GenericMaintanceForm`, sets `MenuName` and calls `CreateMaintenanceScreen(menuName, null)`
  (GMF:5176). `str_screenName` = menu_name (only Warehouse Bin is renamed, GMF:5187-5189).
- `GMF_Load` (GMF:168-260): `FormMode = GetFormPermission(str_screenName)`; `ControlsToEnable = { Close, Print }`;
  Delete, Comments, Rec/Bcc Email and the picture are hidden for these tables (GMF:213-227); Reset follows Save's enabled state.
- `GetFormPermission` (BF:2173-2189): **U** if the user has an operation named like the menu with `Perm Ind = 'U'`, else **V** if
  one has `'V'`, else **N**.
- Title: `BaseForm_Shown` (BF:2361-2396) calls `SetFormUpdateMode` / `SetFormViewMode`, which replace the title with the menu's
  `display_menu_name` plus **" (Update Permission)"** or **" (View Permission)"** (BF:513-540, 415-447). Example:
  "Severity Levels (Update Permission)".
- **V mode**: every control gets `ControlPermissinMode = "V"`; `TButton` disables itself (`TelSource.CustomControls\Common\TButton.cs:49-58`)
  and the grid becomes read-only with grey cells (`TelSource.CustomControls\Custom\GenericDataGridView.cs:52-71, 203-213`). Only
  Close and Print are re-enabled. Result: New, Save and Reset are disabled and no cell can be edited. Whether `TResetButton` honours
  the V mode is UNKNOWN (its class was not read); it is not in `ControlsToEnable`.
- **N mode**: message `iFORM_NONE_PERMISSION` and the form closes (BF:2391-2395). The id value of `iFORM_NONE_PERMISSION` is UNKNOWN.

### 2.2 Grid layout

- Columns come from the `GridColumns` list of the screen. `BindGrid` (GMF:1440-1810) appends three columns to every screen
  (GMF:1446-1452): **"Last Updated By"** (read-only, value "id - Last, First"), **"Last Update Dt "** (caption has a trailing
  space; read-only; format `MM/dd/yyyy hh:mm tt`, GMF:1625-1628) and `curr_timestamp` (hidden, hex string).
- A column created with `flag = true` is **mandatory** (yellow, `Constants.MandatoryColor`, GMF:1484-1487). A column with
  `isReadOnly = true` is read-only and grey **on rows loaded from the database** (GMF:1792-1796). On a new row the first cell
  (the key) is editable (GMF:4006-4008), so the key can be typed only before the first save.
- Check-box columns (`ActiveInactive`) store `Y`/`N` (GMF:1499-1518). They are never mandatory in this batch.
- Initial order = the read query's `ORDER BY` (per entity). Columns are sortable by clicking the header.
- `AllowUserToAddRows = false`, `AllowUserToDeleteRows = false`, `EditMode = EditOnKeystroke` (GenericMaintanceForm.Designer.cs:226-253).
- In U mode the current cell starts on row 0, column 1 (GMF:1799-1803).

### 2.3 Text entry rules (all grid screens)

- Every ordinary text cell is forced to **UPPER case** (GMF:697-713). The Last Updated cells are lower case (GMF:681-688, read-only anyway).
- Characters filtered while typing (`dgtxt_TextChanged`, GMF:843-985):
  - Columns whose internal name is `generic_code` (all the key columns below except Appointment Types) or one of the listed
    `*_cd` names: `CommonUtility.ECharType.OtherIdCd` (GMF:854-883).
  - Columns whose internal name contains `_desc` (for example `generic_desc`, `severity_level_desc`): `ECharType.StandardFields`
    (GMF:950-955).
  - Everything else: `ECharType.Alphanumeric` (GMF:957).
  - The exact character sets of these `ECharType` values were not re-read here (see CU `RemoveSpecialChar`). UNKNOWN in detail.
- `generic_desc` cells additionally reject the keys `<`, `>` and `'` (GMF:1000-1010).
- Max length: after a cell edit, a value longer than the column's `maxLength` shows **5034** "This value is exceeding maximum limit
  of the field,Please Enter less Characters." and restores the old value (GMF:3083-3097). `EditingControl_KeyDown` (GMF:387) also
  limits typing; its body was not re-read (UNKNOWN in detail).

### 2.4 Buttons

Designer captions and order (GenericMaintanceForm.Designer.cs:70-153): **&Reset**, **&New**, **&Print**, **&Save**, **&Close**.
Save starts disabled (line 92).

- **New** (`btn_Add_Click`, GMF:3838-4035):
  - adds one row at the **bottom** of the grid;
  - mandatory cells are yellow;
  - every `ActiveInactive` column defaults to **checked (Y)** unless its caption is in the exclusion list (GMF:3905-3940; in this
    batch the excluded captions are "Region Required Ind" and "Dispatch Zone Required Ind");
  - an Appointment "Due Time" cell defaults to `00:00:00` (GMF:3862-3863);
  - "Last Updated By" = `"<userId> - <user name>"` in upper case and "Last Update Dt" = server time (GMF:3895-3901);
  - focus goes to the key cell;
  - New is then **disabled** until Save succeeds or Reset (GMF:4024). Save is disabled too (GMF:4025) and is re-enabled on the
    first cell change (GMF:4625-4669).
- **Save** (`btnSave_Click_1`, GMF:4192-4393): does nothing if no row changed. Otherwise it runs `validations()` (2.5) and then
  `UpdateRowToDatabase()` (2.6).
- **Reset** (GMF:4500-4590):
  - with pending changes: prompt **10003** (Yes/No/Cancel, argument = screen name). Yes saves; No reloads the grid; Cancel does nothing;
  - with no changes: reloads the grid;
  - in both cases New is enabled again.
- **Close** (GMF:4593) closes the form. `FormClosing` (GMF:2978-3015): with pending changes it shows prompt **10001**
  (Yes/No/Cancel, screen name). Yes saves, and the form stays open if that save failed. No closes. Cancel keeps the form open.
- **Print**: `CommonUtility.PrintScreen(this)` (GMF:4425-4430), a screen capture.
- **Delete / Comments / sub-record popups: none** (hidden, GMF:213-227). `CellDoubleClick` acts only on carrier, payroll and
  report tables (GMF:5029-5110).

### 2.5 Save validation (`validations`, GMF:2783-2970) — first failure stops

1. **Mandatory**: a yellow, non-checkbox cell with an empty edited value fails with **5000** "All Yellow Columns MUST be Valued.
   Please,Check row: #3, Field : #1." The arguments are {column caption, current row, failing row, "Mandatory Field", table}. The
   cursor moves to that cell (GMF:4268-4285).
2. **Duplicate key**: for every changed row, cell 0 is compared as an exact string with cell 0 of every grid row. Two or more
   matches fail with **5005** "This Record Already Exists." (GMF:2851-2868, 2944-2950). This is a client-side check only: the
   database is not queried.
3. Success → `UpdateRowToDatabase()`.

### 2.6 Write (`UpdateRowToDatabase`, GMF:1863-2600; `GFC.InsertUpdateRecords`, GFC:1872-2086)

- Rows whose key cell is read-only (loaded rows) → **UPDATE**. Rows typed after New → **INSERT** (GMF:1886-1887).
- UPDATE:
  - `SET <every column except the key> = NULLIF('<value>', '')`. An empty value is stored as NULL. A `'` in a value is doubled;
    check boxes become `Y`/`N` (GMF:2163-2212).
  - The SET also writes `last_update_userid = <user id>` and `last_update_dt = <server time>` (GMF:2215-2221).
  - `WHERE <key> = '<key trimmed>' AND curr_timestamp = 0x...` (GMF:2257-2275).
- INSERT:
  - `INSERT INTO <table>(<all grid columns>, last_update_userid, last_update_dt) VALUES (...)`. An empty value is written as
    `null` and check boxes as `Y`/`N` (GMF:2421-2510).
  - `active_ind` is an ordinary checked/unchecked value; nothing else is added.
- Concurrency: before the batch, `SELECT COUNT(*) FROM <table> WHERE curr_timestamp = 0x...` runs per updated row. Any even
  count (normally 0, a stale row) returns -2 → **20001** "The data has been updated by other user.Please reload the data." with
  {screen name}. Nothing is written (GFC:1990-2016, GMF:2540-2545).
- All statements run in one transaction. The batch commits when at least one row was affected and rolls back otherwise (GFC:2017-2031).
- Results (GMF:2535-2560):
  - -1 → **5006** "#1 Record Not Saved.";
  - -2 → **20001**;
  - anything else (including 0 rows) → **5004** "#1 Record Saved Successfully." (#1 = screen name). The grid then reloads and
    New is enabled.
  - An SQL exception (for example a PK violation) shows **119** with the exception (GMF:2586-2589).
- `last_update_dt` = `GetServerDateTime` (GMF:1866). `last_update_userid` = logged-in employee id. `curr_timestamp` is a SQL
  rowversion maintained by the server.

## 3. Department Codes (menu 34, menu_name `Department Codes`)

- Form: GMF, case "Department Codes" (GMF:6008-6017). Table `department`; PK `dept_id` (`primary-keys.csv`, PK_department).
- Read: `SQL_ALL_DEPARTMENT` (GFC:351-362):
  - columns `dept_id`, `dept_desc`, `curr_timestamp`, `last_update_user_id` (from `dbo.employee`), `last_update_dt`, `active_ind`;
  - reads `FROM dbo.department ORDER BY dept_id ASC`;
  - **no active filter**: inactive rows are listed.

| # | Caption | DB column | Type | Required | Max | Editable | Default on New |
|---|---|---|---|---|---|---|---|
| 1 | Dept Id | dept_id | text, OtherIdCd filter | yes | 6 | new row only | empty |
| 2 | Department Description | dept_desc | text, StandardFields, no `< > '` | yes | 50 | yes | empty |
| 3 | Active Ind | active_ind | check box Y/N | no | - | yes | checked (Y) |

Plus Last Updated By / Last Update Dt (read-only). Buttons and messages per section 2.

## 4. Employee Phone Types (menu 38, menu_name `Employee Phone Type`)

- Form: GMF, case "Employee Phone Type" (GMF:5544-5556). Table `emp_phone_type`; PK `emp_phone_type_cd`.
- Read: `SQL_ALL_EMP_PHONE_TYPE` (GFC:702-713):
  - reads from the view `dbo.v_emp_phone_type`;
  - `ORDER BY emp_phone_type_cd ASC`;
  - no active filter.

| # | Caption | DB column | Required | Max | Editable | Default |
|---|---|---|---|---|---|---|
| 1 | Employee Phone Type Cd | emp_phone_type_cd | yes | 3 | new row only | empty |
| 2 | Employee Phone Type Desc | emp_phone_type_desc | yes | 20 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | Y |

Consumers: the phone type drop-downs of Employee Phone Numbers and of the Employee phone tab use only active types (EC:196-199).

## 5. Employee Skill Codes (menu 40, menu_name `Employee Skill Codes`)

- Form: GMF (GMF:5997-6006). Table `emp_skill_set`; PK `emp_skill_cd`.
- Read: `SQL_ALL_EMP_SKILL_SET` (GFC:364-378):
  - reads `FROM emp_skill_set`;
  - `ORDER BY emp_skill_cd ASC`;
  - no active filter.

| # | Caption | DB column | Required | Max | Editable | Default |
|---|---|---|---|---|---|---|
| 1 | Employee Skill Code | emp_skill_cd | yes | 3 | new row only | empty |
| 2 | Employee Skill Description | emp_skill_desc | yes | 35 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | Y |

## 6. Employee Title Codes (menu 41, menu_name `Employee Title Codes`)

- Form: GMF (GMF:5986-5995). Table `emp_title`; PK `emp_title_cd`.
- Read: `SQL_ALL_EMP_TITLE` (GFC:380-385):
  - reads `FROM dbo.emp_title`;
  - `ORDER BY emp_title_cd ASC`;
  - no active filter.

| # | Caption | DB column | Required | Max | Editable | Default |
|---|---|---|---|---|---|---|
| 1 | Employee Title Cd | emp_title_cd | yes | 5 | new row only | empty |
| 2 | Employee Title Description | emp_title_desc | yes | 50 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | Y |

## 7. Employee Types (menu 42, menu_name `Employee Type Codes`)

- Form: GMF (GMF:5970-5984). Table `emp_type`; PK `emp_type_cd`.
- Read: `SQL_ALL_EMP_TYPE` (GFC:386-398):
  - reads `FROM dbo.emp_type`;
  - `ORDER BY emp_type_cd ASC`;
  - no active filter.

| # | Caption | DB column | Required | Max | Editable | Default on New |
|---|---|---|---|---|---|---|
| 1 | Employee Type Cd | emp_type_cd | yes | 4 | new row only | empty |
| 2 | Employee Type Description | emp_type_desc | yes | 35 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | **Y** |
| 4 | Region Required Ind | zone_req_ind | no | - | yes | **unchecked (N)** (excluded, GMF:3934) |
| 5 | Dispatch Zone Required Ind | dispatch_zone_req_ind | no | - | yes | **unchecked (N)** (GMF:3935) |

Effect elsewhere: on the Employees screen these two flags make Region and Dispatch Zone required for that type (section 9).
Only active types are offered there (EC:113-118).

## 8. Appointment Types (menu 26, menu_name `Confirmed Appointment`)

- Form: GMF (GMF:6032-6043). Table `confirmed_apptmt`; PK `confirmed_apptmt_ind` (PK_confirmed_appmt).
- Read: `SQL_ALL_CONFIRMED_APPTMT` (GFC:323-335):
  - reads from the view `dbo.v_confirmed_apptmt`;
  - `ORDER BY confirmed_apptmt_ind ASC`;
  - no active filter.

| # | Caption | DB column | Type | Required | Max | Editable | Default |
|---|---|---|---|---|---|---|---|
| 1 | Confirmed Apptmt Ind | confirmed_apptmt_ind | text, Alphanumeric filter | yes | 1 | new row only | empty |
| 2 | Confirmed Apptmt Desc | confirmed_apptmt_desc | text | yes | 35 | yes | empty |
| 3 | Due Time | due_time | masked text `##:##:##` | **no** | - | yes | `00:00:00` |
| 4 | Active Ind | active_ind | check box | no | - | yes | Y |

- Due Time validation (GMF:3424-3434): after editing the cell, if the value does not parse as a time, the form shows **5020**
  "Please Enter Valid Time." and restores the old value. The value is written as the masked string (for example `08:30:00`).
- Because the mask column is not mandatory, a blank due time is written as NULL (UPDATE) or `null` (INSERT).

## 9. Employees (menu 37, menu_name `Employee`)

- Form: `Employee\EmployeeProfile.cs` (4070 lines, UTF-16) plus `.Designer.cs`. Opened by MF:851-852 → `OpenEmployeeProfile`
  (MF:1754-1759).
- Permission: `FormMode = GetFormPermission("Employee")` (EmployeeProfile.cs:158). V mode enables only the search control,
  Close and Reset (`ControlsToEnable`, line 161). The GPS tab follows the same mode (line 159).
- Designer title "EmployeeProfile". The runtime title is "Employees (Update/View Permission)" (BF:513-540).

### 9.1 Search

- Search by (EmployeeProfile.Designer.cs:823-826):
  - "Employee ID" (default), with numeric right-aligned text, max 10, space suppressed (EmployeeProfile.cs:184-185, 200-216);
  - "Employee First Name";
  - "Employee Last Name";
  - "Employee LAN ID".
- Last name lookup uses `EMP_SEARCH` = `STR_EMPLASTNAMESEARCH_SQL` (EC:219-241): `employee.emp_last_name LIKE #1`, ordered by last
  name, first name. An empty search shows **821** (VALID_EMP_NAME); an invalid id shows **814** (VALID_EMP_ID); no match shows the
  literal text "No employees found matching search." (Information).
- Details: `STR_EMP_DETAIL_SQL` (EC:250-302).

### 9.2 Fields (main area; Designer lines)

| Caption | Control | Required | Max | Notes |
|---|---|---|---|---|
| Last Name: | txtLastName | yes | 30 | |
| First Name: | txtFirstName | yes | 30 | |
| Hire Date: | dtTxtHireDate | no | - | |
| Term Date: | dtTermDate | no | - | Active checked → cleared and disabled; unchecked → set to server date, editable (EmployeeProfile.cs:3373-3399) |
| Active? | chkActive | - | - | |
| Office: | drdOffice | yes | - | active offices (EC:126-129) |
| Employee Type: | cmbEmpType | yes | - | active types ordered by code (EC:113-118) |
| Employment Type: | drpConsultantType | yes | - | active `emp_employment_type` (EC:50-60), filtered by Consultant? and by TECH vs OFFICE (EmployeeProfile.cs:3276-3282, 3482-3488) |
| Consultant? | chkConsultant | - | - | |
| Title: | cmbTitle | no | - | active titles (EC:120-123) |
| Department: | cmbDepartment | no | - | active departments (EC:124-127) |
| Reports To: | cmbReportsTo | no | - | active employees (`STR_EMP_SQL`, EC:61-108) |
| Region: | drdZone | if the type's `zone_req_ind = Y` | - | active zones by description (EC:130) |
| Dispatch Zone: | drpDispatchZone | if the type's `dispatch_zone_req_ind = Y` | - | active dispatch zones (EC:131) (EmployeeProfile.cs:3311-3330) |
| Company Name: | txtCompany | no | 35 | |
| Address 1: / Address 2: | txtAddr1/2 | no | 100 | |
| City, State, Zip: | address control | city required when a multi-city zip shows " --SELECT CITY-- " (828) | - | zip mask check 8032 |
| Email Address: | txtEmail | no | 50 | comma list, each must be an e-mail (825) |
| Payroll Email: | txtPayrollEmail | no | 50 | validated only when visible |
| Payroll ID: | txtPaycor | no | 35 | |
| LAN ID: | txtLanId | no | 50 | must not belong to another employee (10008) |
| Ship to Hold? | chkShipToHoldLOC | - | - | |
| ARS Valid? | (emp_360_valid_ind) | - | - | |
| Comments: | txtComment | no | 255 | |
| Reason Code: | cmbReasonCode | required when Type, Consultant?, Hire Date, Term Date, Active? or Employment Type changed on an existing employee | - | `reason_cd` with type EMP, active (EC:206-214) |
| Reason Comments: | txtReasonComments | required when the reason has `comments_req_ind = Y` | 255 | 8020 |
| Last Update: / Last Updated By: | read-only | - | - | |
| GPS Source:, Assigned Truck:, Truck Active?, Truck GPS Active? | GPS tab | - | - | active GPS sources (EC:47) |

Tabs: **Phone Numbers** (grid Phone Number, Extension (max 10), Type, Carrier, Priority), **Skill Codes** (Skill Code, Skill
Description, Proficiency) and Credit Cards. The **Credit Cards tab is removed at load** (EmployeeProfile.cs:199). Each tab has
Add/Delete buttons.

### 9.3 Buttons and validation order

- Buttons: &New, &Save, &Reset, &Close, &View History, Comment, Help picture.
- New with pending changes → prompt **10004** (ADDCLICK).
- Reset → prompt **10003**; Close → prompt **10001** (Yes/No/Cancel).
- `ValidateEmployee` (EmployeeProfile.cs:1606-1760) checks, in order:
  1. required fields of the top group (CU `CheckRequiredFields`: message **10** with the control's Tag as #1; text UNKNOWN);
  2. on New only, an existing employee with the same first and last name → **10006** (Yes/No/Cancel). Yes opens `SelectEmployee`,
     then **10007** asks whether to load the selected employee; No continues;
  3. LAN ID used by another employee → **10008** {LAN id, "id - name"};
  4. Email, then Payroll Email → **825**;
  5. city not chosen → **828**;
  6. Term Date < Hire Date → **844** {"Term Date", "Hire Date"};
  7. incomplete zip mask → **8032** {mask}.
- `SaveAll` (EmployeeProfile.cs:1452-1600), existing employee:
  - Reason Comments required but empty → **8020**;
  - otherwise it validates and collects the tabs (SavePhone, SaveSkills, SaveCredit; messages **811** DUPLICATE_RECORD {"Skills"},
    **8018** {"Phone Type"}, **827** invalid phone, **6** invalid priority);
  - then `EC.SaveAll(emp, skills, phones, credits)` (EC:1351-1460) runs, in one transaction, `usp_employee_i_u_emp_skills`,
    `usp_employee_i_u_emp_phone` and `usp_employee_i_u_emp_credit` through `usp_ExecuteBatch`, then
    `usp_employee_i_u_employee_profile` (skipped when nothing in the employee row changed);
  - results: 1 → **818** saved; 0 or -1 → **819**; -2 or "ConcurrencyError" → **20001**.
- New employee: `SaveEmployeeDetails`, which shows the returned text, then `CreatePasswordAndEmail` (EmployeeProfile.cs:2006-2020).
  **1111731** is shown when the employee has no e-mail for the credentials.
- Delete employee: **none**.
- The detail of the tab validation (`ValidatePhoneDetails` 3230, `ValidateCreditDetails` 3200, `SaveSkills` 2041,
  `SavePhone` 2148) was not read line by line. Treat it as UNKNOWN beyond the message ids above.

## 10. Employee Sales Quota (menu 44, menu_name `EmpSalesCommission`)

- Form: `Employee\EmpSalesCommission.cs` (MF:879-883, constructor gets the menu name).
- Designer title "Employee Sales Commission Setup". The runtime title is the display name plus the permission suffix.
- Permission: `GetFormPermission("EmpSalesCommission")` (line 103). V mode enables the search, Print, Close and Reset (line 97).

### 10.1 Search and header

- Search by "Employee ID" (TextBox, numeric only, max 9, right aligned) or "Employee Last Name" (drop-down with columns Last
  Name, First Name, ID, Type) (lines 105-126).
- Unknown id → **230** (iVALID_EMPID). No last-name match → **232**.
- Employee read: `GetEmployeeById` (`EMPDETAILSBYID`).
- Read-only header: Last Name:, First Name:, Employee Type:, Active, Last Updated By:, Last Updated Date: (lines 270-278, 132-133).

### 10.2 Commission indicator (radio group "Sales Commission Payable:")

| Caption | Value written to `employee.comm_payable_ind` |
|---|---|
| Comm on Account | A |
| Comm on Total Account | T |
| Comm not Paid | N (NULL in the DB is shown as N, line 287-290) |

- Inactive employee: both grids are read-only and grey; the radios stay enabled (lines 337-372).
- Comm not Paid: the grids are disabled and Add is off. Switching to it after edits asks **1036** (Yes/No); No restores the
  previous radio (lines 642-708).

### 10.3 Quota grid (`emp_quota_setup`, PK effective_dt + emp_id)

- Columns: **Effective Date** (calendar), **Quota Amount**.
- Read: `STR_GETQUOTAAMT_SQL` (EC:568-571), no ORDER BY (grid order UNKNOWN).
- **Add** (lines 777-829): new row with Effective Date = first day of the current server month. If that date exists it uses
  the first day of the month after the latest date.
- **Delete** (lines 834-859): removes only rows not yet saved; enabled only on such rows.
- Cell rules (lines 932-1055):
  - an unparseable date → **1037**;
  - a date equal to another row's → **1034**;
  - a day other than 01 → **1029**;
  - a non-numeric amount, more than 11 whole digits or more than 2 decimals → **1033**;
  - a parse failure → **1026**.

### 10.4 Percentage grid (`emp_quota_percentages`, PK min_pct_value + max_pct_value + dollar_per_percentage_point + emp_id)

- Columns: **Min Percentage Value**, **Max Percentage Value**, **$ Per % Point**, **Effective Date**.
- Read: `STR_GETQUOTAPERCENTAGE_SQL` (EC:573-581).
- **Add** (lines 862-880): enabled only when the employee has no rows. It copies the template rows of **emp_id 0** with Effective
  Date = first of the current month (lines 1397-1470).
- Cell rules:
  - more than 8 whole digits or more than 2 decimals → **1030** / **1031** / **1032** (per column);
  - editing one Effective Date copies it to every row (lines 1062-1150).

### 10.5 Save (lines 1620-1760)

- Quota grid mandatory → **1027** plus text "`<row>` field: 'Quota Amount'". Empty date → **1026**. Unset date → **90** {row, "Effective Date"}.
- Percentage grid mandatory → **1027** with 'Min Percentage Value', 'Max Percentage Value' or '$ Per % Point'. Empty date → **1026**.
- `EC.UpdateEmployeeSalesCommissionSetup` (EC:1486-1555) runs one transaction:
  - `usp_Update_EmpSalesCommissionPayable @emp_id, @comm_payable_ind, @curr_timestamp, @last_update_userid`, only when the
    indicator changed;
  - `usp_UpdateEmpSalesComm` (new and old min/max/dollar/effective, emp, user) for each added or changed percentage row;
  - `usp_UpdateEmpQuotaAmt @quota_amt, @effective_dt, @old_effective_dt (null for new), @emp_id, @last_update_userid` for each
    added, changed or deleted quota row.
- Results:
  - success → **1035**, then the screen reloads;
  - an exception containing "XPK_emp_quota_percentages" → **1038**;
  - "ConcurrencyError" → **20001**;
  - otherwise **119**.
- Reset → **10003** and Close → **10001**, both with {"Employee Sales Commission"} (constructor argument `str`, line 42; handlers
  at lines 1535 and 1927 not re-read).
- Buttons: &Save, &Print, &Close, &Reset, Add/Delete (quota), Add (percentage). **No delete of the employee or of saved rows.**

## 11. Assign Skill Codes (menu 171, menu_name `Employee Skill Assignment`)

- Form: `Employee\EmployeeSkillAssignment.cs` (MF:854-859). Designer title "Employee Skill Assignment".
- Permission: `GetFormPermission("Employee Skill Assignment")` (line 74). V mode enables Retrieve, Close, Reset and both search
  controls (line 75).

### 11.1 Search ("Assign Skill By:")

- Search by "Employee Id" (numeric keys only, max 9), "Employee Last Name" (columns ID, Last Name, First Name, Type) or "All
  Employees" (Designer 236-238).
- Filters (`SearchEmpSkillAssignment.cs`):

  | Filter | Source | Default | Enabled when | Value sent when blank or `<ALL>` |
  |---|---|---|---|---|
  | Emp Type: | active types (EC:113-118) | **TECH** (lines 214-238) | always; the employee's type is copied in after an id lookup | TECH |
  | Zone: | active dispatch zones, `<ALL>` first | - | All Employees only | 99999 |
  | Region: | active zones, `<ALL>` first | - | All Employees only | 99999 |
  | Emp Skill: | **all skills, active and inactive**, columns Skill Cd, Skill Desc, Active ? (EC:165-169) | `<ALL>` | always | '' |

- Retrieve: `SQL_GET_EMP_SKILLS` (EC:733-777).
  - Filters: active employees with the type; the optional employee, dispatch zone, region and skill.
  - Ordered by skill code, then emp id.
  - Id or last-name search with no employee chosen → **528**. No rows → **3055**.

### 11.2 Grid (lines 595-625, 643-655)

- Columns: Select To Delete, Emp Id, Employee Name, Region, Employee Title, Employee Type, Employee City, State, Zip, Cons?, Phone
  (formatted by the country phone mask), Employee Skill, Emp Skill Desc, Code Active? (Yes/No), Emp Skill Proficiency, Dispatch
  Zone, Start Date, End Date. Total Rows: count.
- Editable: Select To Delete, Emp Skill Proficiency (combo from business XML `EMP_SKILL_PROFICIENCY`, lines 780-793), Start Date,
  End Date (calendar; the Delete key clears them, lines 825-835). All other columns are read-only and grey.
- Added or changed rows are shown in red.

### 11.3 Buttons

- Captions: Retri&eve, Select All / UnSelect All, Add, Delete, &Save, &Reset, &Close.
- After Retrieve, Select All, Add and Delete are enabled and Save is disabled (lines 396-406).
- **Add** opens popup **"Add Employee Skills"** (`EmpSkillAssignmentPopUp.cs`):
  - Employee Skills: (active skills only, yellow);
  - Skill Proficiency: default "1.0";
  - grid of active employees **without** that skill (`SQL_GET_EMP_WO_SKILL`, EC:779-818) with Select, Start Date, End Date;
  - buttons Select All, OK, Cancel;
  - OK checks Start > End → **844** {"End Date","Start Date"}. No row selected → **20000** {"add"}. A selected employee who
    already has the skill in the main grid → **11030**: the duplicates are shown in red and the popup stays open. Otherwise the
    rows are merged with isAdd = A.
- **Delete**: needs at least one Select To Delete row, otherwise **20000** {"delete"}. Confirm **5029** "Selected Record will be
  Mark for the Deletion.Please Click on Save Button to Delete." The rows are removed on Save.
- **Save** (lines 664-760):
  - Start > End on any row → **844**;
  - then `usp_EmpSkillAssign_Save @XMLString` with `<EmpSkillAssign>` and one `Employee.ToXML()` per deleted (D), added (A) or
    updated (U) row, in one transaction (EC:1921-1945). The XML fields are emp_id, emp_skill_cd, isAdd, proficiency, user,
    start/end, curr_timestamp; the exact tag names are UNKNOWN (`Employee.ToXML` not read);
  - success → **822**, then re-retrieve; exception → **146**;
  - **238** (concurrency) is declared but never shown.
- **Reset** clears the grid and filters without a prompt (lines 796-814). **Close** with Save enabled → **10001** {""}; Yes validates dates and saves.

## 12. Employee Phone Numbers (menu 175, menu_name `EmpPhone`)

- Form: `Employee\EmpPhone.cs` plus `searchEmpPhone.cs`. Designer title "Employee Phone".
- Permission: the form **never calls `GetFormPermission`** and never sets `FormMode`. View-mode behaviour therefore depends on
  `MainForm.ActivateShowForm`, which was not located. **UNKNOWN**: confirm whether a V user can edit here.

### 12.1 Search ("Employee:")

- Search by "Employee Id" (max 9), "Employee Last Name" (columns ID, Last Name, First Name, Type) or "All Employees" (Designer
  450-452).
- Filters: Emp Type: (active types plus `<ALL>`), Zone: (active zones plus `<ALL>`) and the "Only Active" check box. They are
  enabled, and Only Active is set to checked, only for All Employees (EmpPhone.cs:376-400).
- **Retrieve** runs `SQL_GET_ALL_EMP_BY_TYPE_ZONE` (EC:822-852): type, zone (9999 = all), emp id (0 = all), active ('0' = all),
  ordered by last name, first name. Id or last-name search without an employee → **528**.
- Employee grid (read-only): Emp Id, Last Name, First Name, City, State, Zip, Country, Office, Zone, Consultant, Type, Active.

### 12.2 Phone grid ("Phone:") for the selected employee

- Read: `STR_EMPPHONE_SQL` (EC:174-195), ordered by `ISNULL(priority,255)`, then type description.

| Caption | Column | Required | Rule |
|---|---|---|---|
| Phone Type desc | emp_phone_type_desc / cd | yes | combo of active phone types (columns Type, Code); typing blocked |
| Phone# | emp_phone_num | yes | masked by the employee country's `phone_mask`; incomplete → **827** {mask}, the cell cannot be left |
| Phone Ext | emp_phone_ext | no | max 10 |
| Priority | priority | no | max 3 characters; < 0 or > 255 → **6** |
| Carrier | carrier_name / carrier_id | no | combo Id, Carrier Name, Text Msg Addr (`GenericFormComponent.GetCarriers`; SQL UNKNOWN) |
| Emp Id | emp_id | - | read-only |

- Row validation runs on every row change (EmpPhone.cs:337-371):
  - type empty → **55**;
  - same type twice for the employee → **8018** {"Phone Type"};
  - number empty → **55**.
  Errors are shown as row error icons.

### 12.3 Buttons

- Captions: Retrieve, Add, Delete, &Save, Reset, &Close.
- **Add** appends a row for the current employee.
- **Delete** confirms with **111153** and removes the current phone.
- **Save** (EmpPhone.cs:224-312):
  - with row errors: literal message "Please fix the errors before Save" (error icon), and the form moves to the bad row;
  - otherwise the numbers of US, Canada and US-territory employees are normalized to digits only (`NormalizePhoneNumber`,
    lines 297-305). The code comment is dated "10/08/2026"; this is a recent change;
  - then `EC.SaveAll(null, [], phones, [])` → `usp_employee_i_u_emp_phone` per row (@emp_id, @emp_phone_num_id, @emp_phone_num,
    @emp_phone_type_cd, @emp_phone_ext, @last_update_userid, @isAdd '' or 'D', @carrier_id, @priority, @curr_timestamp) via
    `usp_ExecuteBatch`, in one transaction (EC:1375-1398);
  - success → **7003**; error → **119**.
- **Reset** clears everything without a prompt. **Close** with Save enabled → **10001** {""}.

## 13. Labor Class Codes (menu 53, menu_name `Labor Class`)

- Form: GMF (GMF:5921-5932). Table `labor_class`; PK `labor_class_cd`.
- Read: `SQL_ALL_LABOR_RATES` (GFC:420-431):
  - reads from the view `dbo.v_labor_class`;
  - `ORDER BY labor_class_cd ASC`;
  - no active filter.

| # | Caption | DB column | Required | Max | Editable | Default |
|---|---|---|---|---|---|---|
| 1 | Labor Class Cd | labor_class_cd | yes | 3 | new row only | empty |
| 2 | Labor Class Desc | labor_class_desc | yes | 35 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | Y |

Only active classes are offered by Labor Codes (LaborComponent.cs:63-66).

## 14. Labor Codes (menu 54, menu_name `Labor Codes`)

- Form: `Labor\LaborCodesandRates.cs` (MF:870-871, 1536-1542) plus the popup `Labor\LaborClassWindow.cs`. Designer title
  "Labor Codes ".
- Business: `TelSource.InsidEdge.BusinessTier\LaborComponent.cs` (**LC**).
- Permission: `GetFormPermission("Labor Codes")` (line 475).
  - V mode enables Reset, Close, Print, the search control, Comments and the help picture (line 473).
  - Always disabled: Last Updated By, Last Updated Dt and the Comments text box (line 474).

### 14.1 Search (SearchControl `serLaborCodes`, Designer 532-560)

| Search by | Behaviour |
|---|---|
| Labor CD (default) | drop-down appears after 1 letter: `labor_cd LIKE` value, ordered by code (LC:29-33); max 24 |
| Labor Desc | after 3 letters: `labor_desc LIKE`, ordered by description (LC:35-39); max 80 |
| Labor Class Code | drop-down of active classes (Labor Class Cd, Labor Class Desc; max 3); choosing one opens **LaborClassWindow** |

- The search is **not filtered by active**. The exact LIKE wildcard added by `PrepareSearchSQL` is UNKNOWN (not read).
- Leaving or pressing Enter verifies the value (lines 85-121, LC:227-270). A code or description that does not exist shows
  **1098** with " Labor Code" or " Labor Description", and the screen resets.
- **LaborClassWindow**:
  - title "Labor Class CD"; no control box;
  - read-only grid Labor Cd, Labor Desc, Active of all labor codes (active and inactive) of the class (LC:277-306);
  - OK or a double-click loads the code; Cancel closes; OK is disabled when the grid is empty.
- Load: `GetLaborCodeRates` = `strGetLaborDetailsByCd` (LC:68-85).

### 14.2 Fields (Designer)

| Caption | Control | Required | Max / format | Default on New | Notes |
|---|---|---|---|---|---|
| Labor CD: | txtLaborCode | yes | 24, UPPER, special characters removed (OtherIdCd + InvalidChars list) | empty | visible only after New; the search control is hidden then |
| Labor Description: | txtLaborDesc | yes | 80, UPPER, multiline, no `<` `>` | empty | |
| List Price: | ctxtListPrice (currency) | no | 13 characters, 7 whole digits, min 0 | empty (saved as 0) | invalid on leave → previous value; invalid on save → 1098 " List Price" |
| Labor Type Code: | mlbrTypeCode | yes | display Labor Type Desc | empty | active types `v_labor_type` (LC:46-49); typing blocked |
| ETC: | ctxtETC (numeric) | no | 8 characters, 3 whole, 2 decimals | empty (saved as 0) | "." becomes 0; invalid → 1098 " ETC" |
| Labor Class Code: | mlbrClsCode | yes | display Labor Class Desc | empty | active `v_labor_class` (LC:63-66); typing blocked |
| Tax Code: | mlbrTaxTypeCode | yes | display Tax Code | empty | active `tax_code` joined `tax_code_type` (LC:52-60), columns Tax Code, Accounting Code, Tax Code Desc |
| Active: | chkAct | - | - | **checked** | |
| Common Labor Code: | chkCommLabor | - | - | unchecked | |
| Restricted Indicator: | chkRestrictedInd | - | - | unchecked | |
| Number of Trips: | ntxtNoofTrips | no | 2 digits, 0-127 | empty (saved as 0) | negative → 1098 " Number Of Trips" |
| Comments: | txtComments | - | 245 (proc parameter is 255) | empty | read-only; edited through the **Comments** button (`PopupComments`, mode S in U, V otherwise) |
| Last Updated By: / Last Updated Dt: | read-only | - | `MM/dd/yyyy hh:mm tt` | - | |

### 14.3 Buttons

- Captions (Designer): &Reset, &New, &Print, &Close, &Save, Comments, and the help picture
  (`GetInstructions("LABORCODE","NOTE")`).
- On show: Save, Print and Comments are disabled, the groups are disabled and Reset is disabled (lines 600-604).
- New is enabled only in U mode, after the search-by drop-down changes (lines 784-787). Its enabled state at first show is UNKNOWN
  (designer default enabled; `ResetScreen` enables it).
- After a code loads: the edit group, Reset and Print are enabled, and Save follows dirty monitoring (lines 199-212).
- **New** (lines 830-861): clears the fields, shows Labor CD and disables Save, Print and New until a change.
- **Save** (lines 879-891, 338-428):
  1. required fields (CU `CheckRequiredFields`, message **10** with the Tag: "Labor Code", "Labor Description", "Labor Type
     Code", "Labor Class Code", "Tax Code");
  2. number checks (1098);
  3. on insert, `select count(labor_cd) from v_labor where labor_cd = '...'` > 0 → **301** (LC:398-414);
  4. `usp_labor_Insert` (LC:431-490) with @labor_cd, @labor_type_cd, @labor_desc, @list_price, @active_ind, @num_of_trips, @etc,
     @comments, @common_ind, @labor_class_cd, @restricted_ind, @last_update_userid, @last_update_dt (server time),
     @curr_timestamp, @SavInd ('I' or 'U'), output @sp_Message, @tax_cd_type;
  5. result: output "UPDATED BY ANOTHER USER" → **1077** {"Labor "}; otherwise **150** {"Labor "} and the record reloads.
- **Reset**: in U mode with Save enabled → **10003** (Yes/No/Cancel, no arguments). Yes checks required fields, saves and
  resets. No and the no-change case reset.
- **Close**: in U mode with Save enabled → **10001** {""}. Yes checks required fields and saves; a missing field cancels the close.
- **Print**: screen capture. **Delete: none.**

## 15. Labor Code Types (menu 55, menu_name `Labor Type`)

- Form: GMF (GMF:5908-5919). Table `labor_type`; PK `labor_type_cd`.
- Read: `SQL_ALL_LABOR_TYPES` (GFC:433-444):
  - reads from the view `dbo.v_labor_type`;
  - `ORDER BY labor_type_cd ASC`;
  - no active filter.

| # | Caption | DB column | Required | Max | Editable | Default |
|---|---|---|---|---|---|---|
| 1 | Labor Type Cd | labor_type_cd | yes | 3 | new row only | empty |
| 2 | Labor Type Desc | labor_type_desc | yes | 30 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | Y |

## 16. Labor Ticket Types (menu 70, menu_name `Order Labor Types`)

- Form: GMF (GMF:5846-5857). Table `order_labor_type`; PK `order_labor_type_cd`.
- Read: `SQL_ALL_ORDER_LABOR_TYPE` (GFC:459-472):
  - reads from the view `dbo.v_order_labor_type`;
  - `ORDER BY order_labor_type_cd ASC`;
  - no active filter.

| # | Caption | DB column | Required | Max | Editable | Default |
|---|---|---|---|---|---|---|
| 1 | Order Labor Type Code | order_labor_type_cd | yes | 3 | new row only | empty |
| 2 | Order Labor Type Description | order_labor_type_desc | yes | 35 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | Y |

## 17. Severity Levels (menu 172, menu_name `SeverityLevels`)

- Form: GMF (GMF:5870-5887). Table `severity_level`; PK `severity_level_id`.
- Read: `Get_SeverityLevels.sql` (`TelSource.InsidEdge.BusinessTier\GenericFormSql\Get_SeverityLevels.sql`, through the resource
  `GenericFormSql.resx`; GFC:1368-1376, 3501-3504):
  - reads `severity_level LEFT JOIN employee`;
  - **no ORDER BY**, so the initial row order is not defined (UNKNOWN, in practice clustered-PK order);
  - "Last Updated By" uses `dbo.F_concat(id,' - ',last + ', ' + first)`.

| # | Caption | DB column | Required | Max | Editable | Default on New |
|---|---|---|---|---|---|---|
| 1 | Level Id | severity_level_id | yes | 4 | new row only | empty |
| 2 | Response Minutes | response_minutes | yes | 8 | yes | empty |
| 3 | Active Ind | active_ind | no | - | yes | Y |
| 4 | Severity Level Desc | severity_level_desc | yes | 35 | yes | empty |
| 5 | Resolve Minutes | resolve_minutes | yes | 8 | yes | empty |
| 6 | Send Response Alert | send_response_alert | no | - | yes | **Y** |
| 7 | Send Resolve Alert | send_resolve_alert | no | - | yes | **Y** |

- Integer rule (GMF:3774-3812): after editing Level Id, Response Minutes or Resolve Minutes, a value that parses as an int is
  re-written in canonical form (for example "007" → "7"). Anything else is **silently blanked**, so the mandatory check (5000)
  fires on Save. There is no message at edit time.
- Note the unusual column order: the Active check box sits between Response Minutes and the description.

## 18. Legacy defects and quirks that affect parity tests

1. **Labor Codes tax code fallback** (LaborCodesandRates.cs:378-384): when no tax row is selected, `tax_cd_type` is set from
   `mlbrTypeCode.Text`, the **labor type** text. Since Tax Code is required, this happens only when the text was typed but not
   matched. Recommendation: do not copy it; flag it to the user.
2. **Labor Codes insert ignores the result** (LaborCodesandRates.cs:408-413): message 150 shows even if `UpdateLaborCodeRates`
   returned -1. LC logs and rethrows the exception (`LogExceptionAndPropogate`), so in practice the form shows 119.
3. **Sales Quota message 1038 is unreachable**: the code looks for "XPK_emp_quota_percentages" (EmpSalesCommission.cs:1730), but the
   key is named `PK_emp_quota_percentages` (`primary-keys.csv`). A duplicate percentage row shows 119.
4. **Sales Quota date range check** (lines 966-972, 1123-1128) uses `>1900 AND >2079`, so it only flags dates after 06/06/2079.
5. **GMF max-length test** compares the formatted text. For Severity integer columns the 8-character limit applies to the typed text.
6. **Severity Levels has no ORDER BY**. Parity tests must sort by Level Id before comparing.
7. **Comments max**: the Labor Codes text box allows 245 characters, the procedure 255.
8. **Employee Phone Numbers has no permission check** in the form (section 12). It needs confirmation.
9. **Employee Phone Numbers delete path**: `LoadEntity` is called on rows in `Deleted` state (EmpPhone.cs:262-271). Whether that
   reads the original values or throws is UNKNOWN (`CommonUtility.LoadEntity` not read). Test a phone delete on legacy before
   relying on it.
10. **Assign Skill Codes** declares 238 (concurrency) but never shows it; a stale row surfaces as 146 with the exception, if the
    procedure raises at all.
11. GMF UPDATE uses `NULLIF('value','')`. Blanking a non-mandatory text column (for example Due Time) stores NULL.

## 19. Cross-entity common behaviour

- **Upper case** for all codes and descriptions (GMF grids, Labor Codes text boxes). Employee names are not forced upper (no
  CharacterCasing found in the grep; UNKNOWN).
- **Audit**: every write sets `last_update_userid` = logged-in employee id and `last_update_dt` = server time. The procedure screens
  pass the same values as parameters. Concurrency uses `curr_timestamp` everywhere:
  - GMF: count query plus WHERE (message 20001);
  - Labor Codes: procedure output (message 1077);
  - Employees and Sales Quota: procedure raising "ConcurrencyError" (message 20001).
- **Active flag**: a plain Y/N check box; new rows default to Y (Labor Codes too). Inactive rows stay listed on every maintenance
  screen. Drop-downs on dependent screens show only active values, with one exception: Assign Skill Codes' "Emp Skill" filter
  shows all skills.
- **Deletes**: none for master data in this batch. There are no in-use checks.
- **Prompts**: 10001 (close) and 10003 (reset) "Do you want to save your changes?." (Yes/No/Cancel). Dedicated forms pass {""}
  or a screen name.
- **Required-field look**: yellow background. Dedicated forms use CU `CheckRequiredFields` with message 10 and the control Tag.

## 20. Message ids used in this batch

Texts are known (from `docs/legacy-specs/_generic-maintenance-form.md`, read earlier from `dbo.app_error_msg`) for 5000, 5004,
5005, 5006, 5020, 5029, 5034, 10001, 10003, 20001 and 119.

**Texts UNKNOWN** (they need the read-only `dbo.app_error_msg` extract): 6, 10, 55, 90, 146, 150, 230, 232, 238, 301, 528, 811, 814,
818, 819, 821, 822, 825, 827, 828, 844, 1026, 1027, 1029-1038, 1077, 1098, 3055, 7003, 8018, 8020, 8032, 10004, 10006, 10007,
10008, 11030, 20000, 111153, 1111731, and the value of `iFORM_NONE_PERMISSION`.

## 21. Open questions

1. Does `MainForm.ActivateShowForm` set `FormMode`? This decides V-mode behaviour of Employee Phone Numbers (section 12).
2. What are the message texts listed in section 20? The user asked not to connect to the database, so they must come from an
   existing extract.
3. Exact `ECharType` character sets and the `EditingControl_KeyDown` length rule (GMF:387), if character-level parity is required.
4. `PrepareSearchSQL` wildcard (prefix `x%` or contains `%x%`) for the Labor Codes and Employee last-name searches.
5. `GenericFormComponent.GetCarriers` SQL (carrier list of Employee Phone Numbers: active filter, order).
6. `Employee.ToXML()` field names sent to `usp_EmpSkillAssign_Save`.
7. Employees tab validation detail (`SavePhone`, `SaveSkills`, `ValidatePhoneDetails`) was not read line by line.
8. Should the new screens reproduce the defects in section 18 (items 1, 3, 4)? A decision is needed before parity tests.

## 22. Recommendations (nothing implemented)

- Build the nine GMF entities as dedicated list and form-dialog components (per the workspace rule). Each should keep the column
  captions, max lengths, mandatory flags, default check-box values, UPPER-case entry, no Delete, the key editable only on create,
  and the 5000 / 5005 / 5004 / 20001 messages. The parity suite should compare saved rows including `last_update_userid` and NULL
  handling of blank optional columns.
- For Severity Levels, accept only integers in Level Id and both minute columns. Sort by Level Id in tests.
- For Appointment Types, validate Due Time as `HH:mm:ss` with message 5020, default `00:00:00`.
- For Labor Codes, keep `usp_labor_Insert` as the write path, the `v_labor` duplicate check (301) and the three search modes plus
  the class popup. Do not copy defect 1 without the user's approval.
- For Employees, Sales Quota, Assign Skill Codes and Employee Phone Numbers, keep the legacy procedures (`usp_employee_i_u_*`,
  `usp_Update_EmpSalesCommissionPayable`, `usp_UpdateEmpSalesComm`, `usp_UpdateEmpQuotaAmt`, `usp_EmpSkillAssign_Save`), since
  no database change is allowed.
- Before writing parity tests, resolve open questions 1, 2 and 8.
