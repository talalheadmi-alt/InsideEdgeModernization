# Legacy discovery 03: reference, Clients and Sites maintain screens

Read-only. No database was contacted. No code was changed.

Paths are shortened. `L` = `...\Acuative.InsidEdge`. `GMF` = `L\TelSource.InsidEdge.PresentationTier\GenericMaintanceForm.cs`. `GFC` = `L\TelSource.InsidEdge.BusinessTier\GenericFormComponent.cs`. `EV` = `L\analysis\insidedge-business\evidence`.

## 1. Summary

1. **17 of the 19 entities are not forms of their own.** They are rows of one editable-grid form, `GenericMaintanceForm`. `MainForm.ShowMenuForm` lists their menu names in one `case` group and calls `CreateMaintenanceScreen(menuName)` (MainForm.cs:1010-1078). Each entity is a list of `GridColumns` in the `switch` at GMF:5176-6560.
2. **Sites** is a separate form, `SitesMaint` (`PresentationTier\Site\SitesMaint.cs`), opened by `case "Sites"` (MainForm.cs:863).
3. **Client Site Lookups** (menu 204) is a separate form, `ClientSiteInfo` (`Client Profile\ClientSiteInfo.cs`). It has no `case` in MainForm, so `default: openForm("ClientSiteInfo")` loads the class by name (MainForm.cs:1213, 2455).
4. **Behaviour of the 17 grid screens.**
   - Rows are edited in place, with no popup and no Search by.
   - Buttons: New, Save, Print, Reset, Close. There is no Delete.
   - Every row is listed, active or inactive, sorted by code ascending.
   - Duplicate keys are checked only against rows in the grid.
   - Writes are dynamic SQL built in the client and sent to `InsertUpdateRecords` (GFC:1872). No stored procedure is used. The `WHERE` of an update contains `curr_timestamp`.
5. **Defects found in the legacy code**, which affect "identical" testing (section 6):
   - Zone Emp/Site/Orders flags are never loaded, and saving a zone writes NULL over them.
   - Client Billing Type: the default and existing value "BOTH" is not in its dropdown, so a save writes the literal `null`.
   - Country "New" omits the NOT NULL column `phone_len`.
   - Client Site Lookups never receives a permission mode.
6. **Message texts are UNKNOWN.** They live in table `app_error_msg` (loaded to `MainForm.dtAppErrorMsg`, ErrorMessageGenerator.cs:46-75). No seed data is in the repo or the evidence. Only message ids are given below. Texts need a read-only `SELECT error_msg_id, error_msg_desc, header, icon FROM app_error_msg` or a screenshot walk-through.

## 2. Menu, permission and routing

| Menu id | Menu name (operation name) | Parent | Display name | Legacy form | Suggested portal route (setup.routes.ts) |
|---|---|---|---|---|---|
| 7 | Billing Terms | 58 | Billing Terms | GMF | `billing-terms` |
| 74 | Periods | 58 | **"Biling Periods"** (typo in `catalog-menus.csv`) | GMF | `billing-periods` |
| 21 | Client Service Type | 58 | Service Types | GMF | `service-types` |
| 24 | Comment Type | 58 | Comment Types | GMF | `comment-types` |
| 27 | Contact Type Codes | 58 | Contact Types | GMF | `contact-types` |
| 28 | Contract Approval Codes | 30 | same | GMF | `contract-approvals` |
| 29 | Contract Coverage Codes | 30 | same | GMF | `contract-coverages` |
| 32 | Country Codes | 58 | same | GMF | `countries` |
| 88 | Reason Codes | 58 | same | GMF | `reason-codes` |
| 106 | Sites | 58 | Sites | SitesMaint | `sites` |
| 109 | State Codes | 58 | same | GMF | `states` |
| 110 | Status | 58 | Status Codes | GMF | `status-codes` |
| 114 | Telsource Office | 58 | Office Codes | GMF | `offices` |
| 128 | Zone | 58 | Regions | GMF | `zones` |
| 15 | Client Account Type | 154 | Client Account Types | GMF | `client-account-types` |
| 16 | Client Billing Frequency | 154 | same | GMF | `client-billing-frequencies` |
| 17 | Client Billing Type | 154 | Client Billing Types | GMF | `client-billing-types` |
| 18 | Client Bus Type | 154 | Client Business Types | GMF | `client-business-types` |
| 204 | ClientSiteInfo | 154 | Client Site Lookups | ClientSiteInfo | `client-site-lookups` |

- All menus are `display_ind = active_ind = Y` (`EV\catalog-menus.csv`).
- Menus 30 (Contracts) and 154 (Clients) are group nodes. No form class named `Contracts` or `Clients` exists, so clicking the group opens nothing.
- **Permission.** The operation name equals the menu name (`EV\catalog-operations.csv`; e.g. oper 90 "Periods", 170 "Zone").
  - `BaseForm.GetFormPermission(name)` returns `U` if an operation row with the same menu and operation name has `permission_ind = U`. Otherwise it returns `V` if one has `V`, otherwise `N` (BaseForm.cs:2173-2188).
  - `N`: the menu item is disabled (MainForm.cs:690). If a form is opened anyway, a message appears and the form closes (BaseForm.cs:2391-2395; message id `iFORM_NONE_PERMISSION`, text UNKNOWN).
  - Window title: display menu name + " (Update Permission)" or " (View Permission)" (BaseForm.cs:442, 537).
- **GMF in `V` mode.**
  - `ControlsToEnable = { btn_Close, btn_Print }` (GMF:172). `SetFormViewMode` puts every other control in `V`, which disables `TButton`s (CustomControls\Common\TButton.cs:49-58).
  - New, Save and Reset are therefore disabled. The grid becomes read-only and its cells turn the disabled colour (GenericDataGridView.cs:50-70).
  - Print and Close stay enabled.
- **GMF in `U` mode.** The form loads with Save disabled, and Reset enabled only when Save is enabled (GMF:165-250). `FormMode` is set from `GetFormPermission(str_screenName)` (GMF:171), so the operation name is the grid's `str_screenName`.

## 3. Behaviour shared by the 17 grid screens

### 3.1 Layout and buttons
- A group box titled with the screen name (`grpContainer.Text = str_screenName`, GMF:245) holds the grid. `AllowUserToAddRows = false`, `AllowUserToDeleteRows = false`, `MultiSelect = false` (GenericMaintanceForm.designer.cs:226-255).
- Buttons (designer.cs:73-152): `&New`, `&Save` (`Enabled=false`), `&Print`, `&Reset`, `&Close`. The Delete, Comments, Recipient Email and BCC buttons are hidden unless the table is a `cc_rpt_*` report table (GMF:196-215). None applies to this batch.
- There is no "Search by" box and no paging. The whole table is loaded.
- Grid columns, in order: the entity columns, then three fixed ones (GMF:1445-1451).
  - "Last Updated By", from the SQL alias `last_update_user_id` = `emp_id + ' - ' + last, first`. Read-only.
  - "Last Update Dt ", read-only, format `MM/dd/yyyy hh:mm tt` (GMF:1590).
  - `curr_timestamp`, hidden. It carries the row version as a hex string (`ToHexString`).
- Read-only columns get the disabled colour. Required columns (`flag = true`) get the mandatory colour (`Constants.MandatoryColor`).
- Default sort is the SQL `ORDER BY` below. Columns are click-sortable (`SortMode = Automatic` for combo, checkbox and mask columns; text columns use the default) and use `CommonUtility.SortCompare` (GMF:6924).

### 3.2 Column constructor decoding (GMF:6994-7522)
- Key column `("fld","generic_code", true, "Caption", true, N, align)`: `flag = true` means required, `isReadOnly = true` means locked on existing rows, and `N` is the max length. The key is editable only on a new row (`item.Cells[0].ReadOnly = false`, GMF:4006).
- Other text column `("fld","Caption", flag, "generic_desc", N, align)`.
- `ActiveInactive` is a checkbox with `TrueValue = "Y"` and `FalseValue = "N"`. `YesNo` is the same but gets no New default.

### 3.3 Text editing rules (GMF:525-760, 986-1110; CommonUtility.cs:2700-2830)
- Every ordinary text cell is forced to **UPPER case** (GMF:709). The "Last Updated" cells are lower-cased (GMF:685).
- Max length is enforced on key down: typing is suppressed once the text length reaches `N` (GMF:387-425). A paste longer than `N` shows message **5034** and restores the old value (GMF:3060-3075).
- Characters removed as typed (`dgtxt_TextChanged`, GMF:~840-960). Only the sets used by this batch are listed.

| Column kind | Removed |
|---|---|
| Code columns (`generic_code`, `terms_cd`, `status_cd`, `office_cd`, `acct_type_cd`, `bus_type_cd`, `contract_cover_cd`, `reason_cd`, ...) | `! " # $ % & ' ( ) * + , / : ; < = > ? @ [ \ ] ^ ` { \| } ~` (OtherIdCd) |
| Numeric (`zone`, `office_location`, `gl_dept_cd`, `gl_acct_type_cd`, `billing_mo`, `zone_gt_lat_long_line_num`, `zone_le_lat_long_line_num`) | everything except 0-9 |
| Decimal (`lat_long_line_num`, `st_360_*`) | letters and symbols; negatives (`-`) removed; empty becomes "0" |
| `zip_mask`, `phone_mask`, any `*_desc` name longer than 5 characters | `<` and `>` |
| `generic_desc` columns, on key press (GMF:~994-1005) | `<` (60), `>` (62), `'` (39) |
| Anything else | `~ ! @ # $ % ^ & * ( ) - _ + = { [ } ] \ \| : ; ' " , < . > / ?` (Alphanumeric) |

- UNKNOWN: whether a trailing space in a code is trimmed. The `WHERE` value is `.Trim()`-ed (GMF:2184); the `INSERT` value is not.

### 3.4 New (btn_Add_Click, GMF:3838-4020)
- Enables Reset. Reads the server time (`GetServerDateTime`).
- Appends a blank row at the bottom of the grid. It does not insert at the top and does not sort.
- Last Updated By is set to `UserID + " - " + UserName`, upper-cased. Last Update Dt is set to server time. Both are read-only.
- Every `ActiveInactive` column defaults to checked ("Y"), **except** columns whose caption is one of: Closed Ind, Employee Order Ind, Vendor Order Ind, Client Order Ind, Comments Required Ind, Common Ind, Reportable Ind, Maint Ind, Auto RMA Ind, Staging Ind, Emp Ind, Site Ind, Orders Ind, Maint Response Ind, Eng Ind, Region Required Ind, Dispatch Zone Required Ind (GMF:3905-3930). Those stay unchecked.
- `YesNo` columns are not defaulted (unchecked).
- `client_billing_type`: `billing_type_ind` is prefilled with "BOTH" (GMF:4080).
- `period`: `period_yr` is set to DBNull; `period_mo` is read-only until a year is chosen (GMF:4040-4050).
- New and Save are then both **disabled** (GMF:4090-4091). Save is re-enabled by the first cell change (`CellValueChanged` -> `EnableDisableControl(btn_Save, true)`, GMF:4625-4660).
- Only one new row at a time. New stays disabled until a save succeeds or Reset is used.

### 3.5 Validation on Save (btnSave_Click_1, GMF:4192-4390; `validations`, GMF:2783-2975)
Checked for each changed row. Message ids are shown; texts are UNKNOWN. Order of checks:
1. **Mandatory (5000, INVALID_BLANK).** Any column with the mandatory colour whose edited value is empty and that is not an `ActiveInactive` column. Message arguments: {column caption, current row no., row no. of the offending row, "Mandatory Field", table name}. The cursor goes to that cell.
2. **client_acct_type.gl_acct_type_cd.** If the mask value has fewer than 4 characters, message **5026 (INVALID_GL)** (GMF:2830). An empty or null value is ignored because the null exception is swallowed.
3. **Duplicate (5005, DUPLICATE).** After the per-column checks, for each row in the grid, the key is compared by case-sensitive ordinal string equality:
   - Single key (cell 0): all single-key tables.
   - Cell 0 and 1 together: `period`, `reason_cd`, `status`.
   - `zone`: `Int16.Parse` equality.
   - Duplicate if the count reaches 2. It is a client-side check against the grid only.
4. **Count of 0 rows changed.** Save does nothing (`alChangedRows == null || Count == 0` returns, GMF:4252).

Per-edit validations in `CellEndEdit` (GMF:3030-3800):
- `period`: start/end dates auto-filled when year and month are chosen (see 4.2). End < Start gives **5017 (INVALIDDATE)**. A date before 1/1/1900 or after 6/6/2079 gives **5033 (DATEEXCEED)**.
- `zone`, `state`, `office` numeric columns: over 32767 gives **5030 (INVALID_INTEGER)** and the old value is restored (NumericValidations, GMF:6652).
- `office.parent_whse_id` over 2147483647 gives 5030.
- `state.country` must be in the active country list (`SELECT country FROM country WHERE active_ind='Y'`, GFC:1017). Otherwise **5032 (INVALID_COUNTRY)** and the old value is restored.
- `client_billing_freq.billing_mo`: on leaving the cell, a value below 0 or above 32767 gives 5030 (GMF:762-786).

### 3.6 Writes (UpdateRowToDatabase GMF:1863-2610; InsertUpdateRecords GFC:1872-2085)
- `lstUpdateDate = GetServerDateTime()`.
- **Update** (row whose cell 0 is non-empty and read-only or `newRow == false`):
  `UPDATE <table> SET <col> = NULLIF('<value>','') ... , last_update_userid = <userid>, last_update_dt = <server dt> WHERE <key col> = '<key>' AND curr_timestamp = <hex>`.
  - Quotes are doubled.
  - For `period`, `reason_cd` and `status` the key is two columns. For `period` the SET also lists the key columns.
  - The key column is skipped in the SET list (loop starts at column 1), except for `period`, whose SET includes `period_yr` and `period_mo`.
  - Boolean `active_ind` cells are converted to "Y"/"N".
- **Insert**: `INSERT INTO <table>(<cols>, last_update_userid, last_update_dt) VALUES (...)`. Empty values are written as `null`. Checkbox columns write "Y"/"N" from the formatted value. `curr_timestamp` is not written.
- Lookup columns written as codes through `BusinessData.xml` (`GetLookupValue`):

| Table | Column | Lookup group |
|---|---|---|
| client_billing_freq | billing_type_ind | BILLINGFREQIND |
| client_billing_type | billing_type_ind | BILLINGIND |
| comment_type | program_ind | PROGRAM |
| reason_cd | reason_cd_category | CDCATGRY |
| contract_coverage | prod_ind | PRODIND |

  A display value not found in the lookup yields the string `"null"` (GMF:4165). `reason_cd` insert converts `"null"` to an empty string; every other table writes `'null'` as text.
- **Concurrency (GFC:1990-2040).** Before the batch runs, for every update row, `SELECT COUNT(*) FROM <table> WHERE curr_timestamp = <hex>`. If the count is even (0, 2, ...), the save returns **-2** and the UI shows **20001 (CONCURRENCY_ERROR)** with {screen name}. A batch with only inserts skips this check. The UPDATE statement is also filtered by `curr_timestamp`, so a stale row also updates 0 rows.
- The batch runs in one transaction. `iRecords > 0` commits, otherwise rollback.
- Result handling (GMF:2535-2596):
  - `-1` -> **5006 (INVALID_RECORD)**.
  - `-2` -> **20001**.
  - Anything else, **including 0 rows affected**, -> **5004 (VALID_RECORD)** with {screen name}. Then the screen reloads, New is enabled, and Delete (hidden) is enabled.
  - Any SQL exception (for example a primary-key violation that the grid check missed) -> `ShowMessage(119, ex)`, the general error with the exception text.
- Audit columns written: `last_update_userid`, `last_update_dt` only. `curr_timestamp` is maintained by SQL Server (rowversion). `active_ind` is an ordinary checkbox, with no special in-use handling.

### 3.7 Reset, Close, Print
- **Reset** (GMF:4500-4590). If Save is enabled, a Yes/No/Cancel prompt **10003 (FROM_RESET)** with {screen name} appears.
  - Yes: runs Save (with `newRow = true`, which suppresses the not-new branch) and then continues.
  - No: reloads the grid, enables New, and clears the pending-change state.
  - Cancel: nothing.
  - If Save is disabled, Reset reloads the grid. Focus returns to the first cell.
- **Close** calls `Close()`. If Save is enabled, FormClosing asks **10001 (FORM_CLOSE)** with {screen name} (Yes/No/Cancel). Yes saves and cancels the close if the save failed (`chck_save`); No closes without saving; Cancel keeps the form open (GMF:2978-3015).
- **Print**: `CommonUtility.PrintScreen(this)` (screen capture print). Not in the new design. Confirm with the user.
- There are no extra popups for these 17 screens (the `CellDoubleClick` handler acts only on `carrier`, `payroll_schedule` and report tables).

### 3.8 Lookups used in combos (BusinessData.xml, `RemotingServer\BusinessData.xml`; deployed copy UNKNOWN)
- YEAR: blank, then 1995 to 2027 (lines 476-659).
- MONTH: 1 to 12 (404-470).
- PROGRAM (comment type): CLIENT PROFILE=CP, MAINTAIN SITE=MS, ORDER ENTRY=OE, PRODUCT=P, PURCHASE ORDER=PO (664-690).
- PRODIND: C(Client Spares), M(Client Spares Managed by Telsource), N(None), T(Telsource Spares) (694-712).
- LABORPROVIDED: Acuative, Customer, Manufacturer, None (724-742).
- SPAREIND: Telsource Spares, Customer Spares, Customer Spares Managed by TLS, Equipment not Spared, Spares Managed by Manufacturer (344-368).
- BILLINGIND: PACKAGE=P, MAINTENANCE=M, ORDERS=O (748-760). No "BOTH".
- BILLINGFREQIND: BOTH=B, MAINTENANCE=M, ORDERS=O (766-778).
- TKTIND: L, P, R, M (784-802).
- CDCATGRY: ALL=A, L(Labor), P(Product), R(RMA), M(Maintenance) (1018-1042).
- Dropdown source of RESPONSETIME for Coverage is **not** the XML but table `response_time` where `active_ind='Y'` (GFC:1045).

## 4. Entity sections (grid screens)

For each: GMF case line, SQL const (GFC line), table, columns in order. Captions are the exact header text. "Req" = required. Lengths are `maxLength` from the column constructor; the DB length is in brackets.

### 4.1 Billing Terms (menu 7) - GMF:6168, table `terms_of_billing`, SQL `SQL_ALL_BILLING_TERMS` (GFC:224, view `v_terms_of_billing`, ORDER BY terms_cd)
| Caption | Field | Control | Req | Max (DB) | Notes |
|---|---|---|---|---|---|
| Terms Cd | terms_cd | text, key, read-only after save | Y | 10 (char 10) | |
| Terms Cd Desc | terms_cd_desc | text | Y | 35 (varchar 35) | |
| Active Ind | active_ind | checkbox | | - | New default Y |
- PK `PK_terms_of_billing(terms_cd)`. Referenced by `client_contract.terms_cd`, `purchase_order.terms_cd`.
- Two `SQL_ALL_TERMS_OF_BILLING` (GFC:968) and `SQL_ALL_BILLING_TERMS` exist; the screen uses `GetAllBillingTerms` -> `SQL_ALL_BILLING_TERMS`.

### 4.2 Billing Periods (menu 74, operation "Periods") - GMF:5802, table `period`, SQL `SQL_ALL_PERIOD` (GFC:524, view `v_period`, ORDER BY period_yr, period_mo)
| Caption | Field | Control | Req | Notes |
|---|---|---|---|---|
| Period Yr | period_yr | combo (YEAR, Int32) | Y (key) | read-only after save |
| Period Mo | period_mo | combo (MONTH, Int32) | Y (key) | read-only after save. On a new row it is read-only until Period Yr has a value |
| Start Date | start_dt | calendar, `MM/dd/yyyy` | **No** | smalldatetime, nullable |
| End Date | end_dt | calendar, `MM/dd/yyyy` | **No** | smalldatetime, nullable |
| Closed Ind | closed_ind | checkbox | | New default unchecked |
- Selecting year and month fills Start Date = first day of the month and End Date = last day (`DateTime.DaysInMonth`, GMF:3178-3190).
- Checking Closed Ind asks **5014 (CLOSE_IND)** Yes/No with {screen name}; No reverts the check (GMF:4671-4712).
- On save, rows with Closed Ind = Y produce a list that only runs a `SELECT closed_ind FROM period` in `InsertUpdateRecords`. The sales-commission call is commented out (Task 3518, GFC:~2010). So **no side effects**.
- PK `(period_mo, period_yr)`. Referenced by `cc_sales_credit`, `emp_quota_comp`, `invoice_seg`. Table check constraints: none (`EV\check-constraints.csv`).
- Duplicate: cells 0 and 1 compared as strings.
- Note: the DB column is `decimal(2,0)` / `decimal(4,0)`; values are written as decimals.

### 4.3 Service Types (menu 21, operation "Client Service Type") - GMF:6061, table `service_type`, SQL `Get_ServiceTypes.sql` (resource, not the const; ORDER BY service_type_cd; LEFT JOIN employee for the user name)
| Caption | Field | Control | Req | Max / default |
|---|---|---|---|---|
| Service Type Cd | service_type_cd | text key | Y | 3 |
| Service Type Desc | service_type_desc | text | Y | 50 |
| Active Ind | active_ind | checkbox | | Y |
| Common Ind | common_ind | checkbox | | N (excluded from default) |
| Reportable Ind | reportable_ind | checkbox | | N |
| Maint Ind | maint_ind | checkbox | | N |
| GL Service Cd | gl_service_cd | text | N | 3 |
| Tkt Type Ind | tkt_type_ind | combo (TKTIND L,P,R,M) | **Y** | |
| Auto RMA Ind | auto_rma_ind | checkbox | | N |
| Staging Ind | staging_ind | checkbox | | N |
| Maint Response Ind | maint_response_ind | checkbox | | N |
| Employee Order Ind | emp_order_ind | checkbox | | N |
| Vendor Order Ind | vndr_order_ind | checkbox | | N |
| Client Order Ind | client_order_ind | checkbox | | N |
| Billable Ind | billable_ind | checkbox | | **Y** |
| Eng Ind | engineering_ind | checkbox | | N |
| ARS Valid Ind | st_360_valid_ind | checkbox | | **Y** |
| ARS Base Value | st_360_base_value | number | N | 5 |
| ARS Max Value | st_360_max_value | number | N | 5 |
| ARS Aging Factor | st_360_aging_factor | number | N | 5 |
| Internal Task | internal_tkt_ind | checkbox | | **Y** |
| Coord Ind | coord_ind | checkbox | | **Y** |
| Impl Ind | impl_ind | checkbox | | **Y** |
| Remote Impl Ind | remote_impl_ind | checkbox | | **Y** |
| Allow Dispatch Ind | allow_dispatch_ind | checkbox | | **Y** |
| Allow Remote Ind | allow_remote_ind | checkbox | | **Y** |
| Default Order Labor Type Cd | def_order_labor_type_cd | combo: blank, LAB, REM | N | |
- The "Y by default on New" flags follow the exclusion list in 3.4 (only the captions in that list stay unchecked). The DB defaults differ for some columns (for example `internal_tkt_ind`, `coord_ind`, `impl_ind` default N in the table), so the legacy grid default Y is what to copy.
- The ARS fields are `int NOT NULL` (`columns.csv`) and blank on New. An insert that never touches them sends `null` and is likely to fail with a NOT NULL error shown through message 119. Not proven at runtime; mark UNKNOWN until tested.
- Not editable here but present in the table: `tax_cd_type`, `client_portal_update_tkt`, `comment_type_prefix`, `service_type_name`.
- Trigger `tr_u_service_type` (AFTER UPDATE): when `st_360_valid_ind` changes, it recalculates `order_labor_360.valid_ind` for tickets in status U, A, S, H, O and stamps the user and date.
- Referenced by 7 tables (`cc_billing_service`, `cc_sched_alert`, `provider_service_type`, `tkt_360_value_exc`, `work_type_order_labor`, `work_type_order_prod`, `workflow_template_product`). No in-use check exists in the screen; the key cannot be changed.

### 4.4 Comment Types (menu 24) - GMF:6151, table `comment_type`, SQL GFC:236 (view `v_comment_type`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Comment Type Cd | comment_type_cd | text key | Y | 16 |
| Comment Type Desc | comment_type_desc | text | Y | 35 |
| Active Ind | active_ind | checkbox | | Y |
| Program Ind | program_ind | combo (PROGRAM) | **Y** | |
- Display text of program_ind comes from a CASE in SQL (MAINTAIN SITE, ORDER ENTRY, PRODUCT, PURCHASE ORDER, CLIENT PROFILE). It is saved as the code (MS, OE, P, PO, CP).
- Referenced by 6 comment tables.

### 4.5 Contact Types (menu 27, "Contact Type Codes") - GMF:6139, table `contact_type`, SQL GFC:254
Contact Type Code (contact_type_cd, req, 3), Contact Type Description (req, 35), Active Ind (Y). Referenced by `contact`, `order_contact`.

### 4.6 Contract Approval Codes (menu 28) - GMF:6126, table `contract_approval`, SQL GFC:266
Contract Approval Code (contract_approval_cd, req, 3), Contract Approval Description (req, 35), Active Ind (Y). No referencing foreign keys found in `foreign-keys.csv`.

### 4.7 Contract Coverage Codes (menu 29) - GMF:6411, table `contract_coverage`, SQL `SQL_ALL_COVERAGE_CODE` (GFC:35, view `v_contract_coverage`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Contract Cover Cd | contract_cover_cd | text key | Y | 3 |
| CC Description | contract_coverage_desc | text | Y | 50 |
| Response Time | response_time_desc | combo from `response_time` where `active_ind='Y'` | N | list items |
| Spare Ind | spare_desc | combo (SPAREIND) | N | |
| Labor Provided | labor_provided | combo (LABORPROVIDED) | N | |
| Monitoring Ind | monitoring_ind | checkbox | | Y (New) |
| Depot Ind | depot_ind | checkbox | | Y (New) |
| Product Ind | prod_ind | combo (PRODIND) | **Y** | stored as code C/M/N/T |
| Active Ind | active_ind | checkbox | | Y |
- Response Time, Spare Ind and Labor Provided are written as the **display text**, not a code (no lookup conversion).
- Referenced by 6 tables (`cc_prod_rental`, `cc_site_maint`, `contract_maint_type`, `oms_prod`, `order_prod_seg`, `workflow_template_maint_coverage`).
- Other columns of the table (response_time_cd, coverage_hrs, ...) are not on the screen.

### 4.8 Country Codes (menu 32) - GMF:6459, table `country`, SQL `SQL_ALL_COUNTRY` (GFC:59, view `v_country`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Country Cd | country | text key | Y | 3 |
| Country Name | country_name | text | Y | 35 |
| Active Ind | active_ind | checkbox | | Y |
| Zip Mask | zip_mask | text | N | 20 |
| Phone Mask | phone_mask | text | N | 20 |
| US Territory Ind | us_territory_ind | checkbox | | Y (New) |
- **Likely failure on New.** `country.phone_len` is `bigint NOT NULL` with no default, and the INSERT never includes it (`columns.csv`, GMF:2283). Adding a country is therefore expected to raise a SQL error (shown as message 119). UNKNOWN until confirmed in a test. Editing existing rows works.
- `state_req_ind` has a default; `phone_code`, `region_cd` are not on the screen.
- Referenced by ~35 tables, including `state.country`, `site.site_country`, `client.client_country`.

### 4.9 Reason Codes (menu 88) - GMF:5690, table `reason_cd`, SQL GFC:594 (view `v_reason_cd`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Reason Cd | reason_cd | text key part 1 | Y | 8 |
| Reason Cd Type | reason_cd_type | text key part 2 | Y | 3 |
| Reason Description | reason_desc | text | Y | 35 |
| Comments Required Ind | comments_req_ind | checkbox | | N (excluded from Y default) |
| Ticket Type | reason_cd_category | combo (CDCATGRY) | N | |
| Active Ind | active_ind | checkbox | | Y |
- PK `PK_reason_code(reason_cd, reason_cd_type)`. Duplicate check uses cells 0 and 1.
- **Defect.** On update, an empty Ticket Type goes through `GetLookupValue` -> `"null"` -> `reason_cd_category = 'null'` for a `char(3)` column. Expect a truncation error; on insert the code converts `"null"` to empty (GMF:2237). Treat "update a reason code that has no ticket type" as UNKNOWN/error.
- Referenced by ~17 `*_chg` tables and `work_activities`.
- Columns of the table not on the screen: `reason_cd_subcategory`, `client_id`, `contract_cd`, `client_uid`, `sort_order`.

### 4.10 States (menu 109, "State Codes") - GMF:5580, table `state`, SQL GFC:640 (view `v_state`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| State | state | text key | Y | 2 |
| State Name | state_name | text | Y | 35 |
| Country | country | text, validated against active countries | Y | 3 |
| Active Ind | active_ind | checkbox | | Y |
| Zone | zone | number | **Y** | 5 (smallint, 5030 above 32767) |
| Lat Long Ind | lat_long_ind | checkbox | | Y (New) |
| Lat.Long Line Number | lat_long_line_num | decimal, format `N4` | N | 4.4 (decimal 8,4) |
| Zone gt Lat Long Line Number | zone_gt_lat_long_line_num | number | N | 5 |
| Zone le Lat Long Line Number | zone_le_lat_long_line_num | number | N | 5 |
| Taxable Service Ind | taxable_service_ind | checkbox (YesNo) | | unchecked -> N |
| Taxable Prod Ind | taxable_prod_ind | checkbox (YesNo) | | unchecked -> N |
| Taxable Maint Ind | taxable_maint_ind | checkbox (YesNo) | | unchecked -> N |
| Taxable Freight Ind | taxable_freight_ind | checkbox (YesNo) | | unchecked -> N |
- On load, a stored 0 in the three line-number columns is shown as empty (GMF:5602-5620).
- Referenced by no table via a foreign key found in `foreign-keys.csv` (only `state.country -> country`).

### 4.11 Status Codes (menu 110, "Status") - GMF:5831, table `status`, SQL GFC:475 (view `v_status`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Status Cd | status_cd | text key part 1 | Y | 3 |
| Status Type Ind | status_type_ind | text key part 2 | Y | 5 |
| Status Desc | status_desc | text | Y | 35 |
| Active Ind | active_ind | checkbox | | Y |
| Table Name | table_name | text | Y | 30 (NOT NULL) |
- PK `(status_cd, status_type_ind)`; duplicate check uses cells 0 and 1. Referenced by ~60 foreign keys (orders, invoices, sites ...).
- `sort_order` (nullable) is not on the screen.

### 4.12 Office Codes (menu 114, "Telsource Office") - GMF:5370, table `office`, SQL GFC:749 (table `office`, no view)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Office Cd | office_cd | text key | Y | 3 |
| Office Location | office_location | number | Y | 5 (smallint, 5030 above 32767) |
| Office Description | office_desc | text | Y | 35 |
| GL Office Cd | gl_dept_cd | number text | N | 3 |
| Active Ind | active_ind | checkbox | | Y |
| Parent Warehouse Id | parent_whse_id | multi-column combo from `GetActiveWarehouses` (Warehouse Name, Address, City, State, Zip Code, Warehouse Id) | N | int |
- A stored parent warehouse 0 is shown as empty (GMF:5389-5402).
- Referenced by `employee.office_cd`, `orders.office_cd`, `vndr_po.office_cd`. `default_currency` is selected but not shown.

### 4.13 Regions (menu 128, "Zone") - GMF:5347, table `zone`, SQL `SQL_ALL_ZONE` (GFC:728, view `v_zone`, **`WHERE zone <> 11`**)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Zone | zone | number key | Y | 5 |
| Zone Desc | zone_desc | text | Y | 50 |
| Active Ind | active_ind | checkbox | | Y |
| Emp Ind | emp_ind | checkbox | | unchecked |
| Site Ind | site_ind | checkbox | | unchecked |
| Orders Ind | orders_ind | checkbox | | unchecked |
- Zone 11 is never listed.
- **Defect.** `SQL_ALL_ZONE` does not select `emp_ind`, `site_ind` or `orders_ind`, so they always show unchecked. Saving a changed zone sends `NULLIF('',...)` = NULL for any untouched one, or "Y" for a ticked one. The three columns have default 'N' and are nullable.
- Duplicate check: `Int16.Parse` equality on cell 0.
- Referenced by `field_market.zone`.

### 4.14 Client Account Types (menu 15) - GMF:5514, table `client_acct_type`, SQL GFC:676 (table, not the view)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Acct Type Cd | acct_type_cd | text key | Y | 3 |
| Acct Type Desc | acct_type_desc | text | Y | 50 |
| Active Ind | active_ind | checkbox | | Y |
| GL Acct Type Cd | gl_acct_type_cd | masked `0000`, left aligned | N | 4 |
- If a non-empty value has fewer than 4 characters, save shows 5026 (INVALID_GL) and moves the cursor to the cell.
- Referenced by `client.acct_type_cd`.

### 4.15 Client Billing Frequency (menu 16) - GMF:6201, table `client_billing_freq`, SQL GFC:188 (view `v_client_billing_freq`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Billing Freq | billing_freq | text key | Y | 2 |
| Billing Freq Desc | billing_freq_desc | text | Y | 50 |
| Active Ind | active_ind | checkbox | | Y |
| Billing Type Ind | billing_type_ind | combo (BILLINGFREQIND: BOTH, MAINTENANCE, ORDERS) | **Y** | stored B/M/O |
| Billing Months | billing_mo | number | Y | 5 (smallint, 0-32767) |
- Code at GMF:6204 reads `ClientBillingFreqList[1].curr_timestamp` into a static field. With fewer than 2 rows this throws and the screen fails to open (message 119).
- Referenced by `cc_billing_opt.billing_freq`.

### 4.16 Client Billing Types (menu 17) - GMF:6183, table `client_billing_type`, SQL `SQL_ALL_CLNT_BILLING_TYPE` (GFC:206, view `v_client_billing_type`)
| Caption | Field | Control | Req | Max |
|---|---|---|---|---|
| Billing Type Cd | billing_type_cd | text key | Y | 3 |
| Billing Desc | billing_desc | text | Y | 80 |
| Active Ind | active_ind | checkbox | | Y |
| Billing Type Ind | billing_type_ind | combo (BILLINGIND: PACKAGE, MAINTENANCE, ORDERS) | N | stored P/M/O; DB `char(1) NOT NULL` |
- SQL shows B, M, O and P as BOTH, MAINTENANCE, ORDERS and PACKAGE. New rows default to **"BOTH"**, but BOTH is not a combo item and `GetLookupValue("BILLINGIND","BOTH")` returns `"null"`. Saving writes the text `null` into a `char(1)` column, which is expected to fail. Existing rows stored as B hit the same path on update. Behaviour depends on the deployed `BusinessData.xml`: UNKNOWN. Verify with a test before copying.
- Referenced by `cc_billing_opt.billing_type_cd`, `invoice.billing_type_cd`.

### 4.17 Client Business Types (menu 18, "Client Bus Type") - GMF:5531, table `client_bus_type`, SQL GFC:689 (view `v_client_bus_type`)
Bus Type Cd (bus_type_cd, req, 5), Bus Type Desc (req, 50), Active Ind (Y). Referenced by `client.bus_type_cd`.

## 5. Sites (menu 106)

### 5.1 Form and permission
- Class `SitesMaint(string menuName)`, `Site\SitesMaint.cs` (2321 lines) and `.designer.cs`. Opened as an MDI child with `St.MenuName = "Sites"` (MainForm.cs:863-868). Title: "Sites" + " (Update/View Permission)". The designer title "Sites Maintenance" and the load-time `Text = "Site Table "` are overwritten by `SetFormDisplayMenuName` (SitesMaint.cs:1019).
- `FormMode = GetFormPermission("Sites")` (SitesMaint.cs:1021).
- Sub-permissions, each an operation under menu 106 (`catalog-operations.csv`): `MergeSite` (173), `ChangeOrdersSiteInfo` (313), `SiteEquipment` (331), `SiteAccessHrs` (547), `Edit Locked Sites` (562). Each is read with `GetSubFormPermission("Sites", name, userId)`. `N` shows message **8016 (DONT_HAVE_PERMISSION)**.
- View-mode controls enabled: Close, Reset, Search control, Contacts, Comments, Merge, Site Equipment, Site History, Sync Orders (`ControlsToEnable`, SitesMaint.cs:1011). In V mode the address control and status dropdown are read-only (SitesMaint.cs:998-1003). Always read-only: Last Updated By, Last Updated, Entered By, Zone, Dispatch Zone, Client Code, Cherwell Approved, Entered Date, Latitude, Longitude.
- A locked site (`site_locked_ind = Y`) behaves as view mode for the form and disables the whole group box except Close, Reset, Search, Contacts, Comments, Merge, Equipment, History, Sync Orders, Circuits, Access Hours, Order History (SitesMaint.cs:~530). `chkLockSite` and `txtCaLocation` can be changed only with `Edit Locked Sites` = U.

### 5.2 Search (SearchControl, designer lines 1052-1062)
"Search By:" items, in order: Site ID, Assigned Client (dropdown), Location Code, Site Code, Site Country (dropdown), Site Name, Site Phone #, Site Zip Code, Store Number. Default: Site ID. The search text box max length is 10 (Site ID), 50 (Site Name, Location Code), 15 (Store Number), 20 (Site Code).
- Site ID: numeric only (non-numeric characters stripped, SitesMaint.cs:1308-1320). Not found -> **1006 (iINVALID_SITE)** with {"Site Id"}. Non-integer or too large -> **1012 (INT_RANGE_OVERFLOW)**.
- Name, Site Code, Location Code, Zip, Country, Assigned Client: at least 2 characters. Store Number and Phone: at least 1. Otherwise 1006 with {search type}.
- One match loads directly. Several matches open the `SearchPopUp` (columns per search type, SitesMaint.cs:707-935). OK loads the chosen site; Cancel clears the search.
- Searches are `LIKE` searches from `SiteComponent` SQL constants (`SQL_SearchBySiteName` line 135, etc.). Wildcard handling is in `PrepareSearchSQL` (UNKNOWN: whether it appends `%` as a prefix or a suffix).
- Loading is by `SQL_GetSiteDet` (SiteComponent.cs:29-72): `site` LEFT JOIN `v_site_comments`, `site_client`, INNER JOIN `v_country`, LEFT JOIN `zone` and `chw_approved_clients`.

### 5.3 Fields (designer)
| Caption | Control | Req | Max | Notes |
|---|---|---|---|---|
| Site Name: | alphanumeric text | **Y** (tag "Site Name") | 50 | trimmed on validate |
| Address 1: | alphanumeric text | **Y** ("Address Line 1") | 100 | |
| Address 2: | alphanumeric text | N | 100 | |
| City,State,Zip,Country: | AddressControl | Zip required (`CheckZipCode`) and country flagged required | - | new site default country "US" (`clearAddress`). City "--SELECT CITY--" -> **828 (CITY_REQUIRED)** |
| Client Banner: | dropdown (`usp_get_client_site_businesses`, active only) plus a "..." button (`ClientSiteBusiness` editor) | N | - | enabled only while an Assigned Client is selected |
| Client Site Name: | alphanumeric text (`nickname`) | N | 50 | |
| Phone: | masked text; mask from country's `phone_mask`, else `####################` | N | - | if non-empty the mask must be complete, else **827 (INVALID_PHONE)** with {mask}; incomplete zip mask -> **8032 (INVALID_ZIP)** |
| Store #: | alphanumeric text (`store_num`) | N | 15 | |
| Site Code: | alphanumeric text (`cust_site_cd`) | N | 20 | |
| Site Status: | dropdown | **Y** | - | from `usp_get_client_site_status` (the client's statuses with default, else all active SITE statuses); fallback value "N" |
| Site Type: | dropdown (with blank row) | **Y** | - | from `usp_get_client_site_type`; default the client's default else "STE" |
| Active | checkbox | - | - | checked on New |
| Locked | checkbox | - | - | disabled unless `Edit Locked Sites` = U |
| Assigned Client: | multi-column combo (Client ID, Client Name, Client Code, Client Prefix); blank row first | N | - | `chw_approved_clients` where `active_ind='Y'`, sorted by name |
| Client Code: | read-only text | - | - | |
| Location Code: | alphanumeric text, upper case, spaces blocked | N | - | enabled only with an Assigned Client and `Edit Locked Sites` = U |
| Incident Emails: | auto-complete box (comma delimiter, no spaces), 200 | N | 200 | enabled only with an Assigned Client |
| Region: | read-only text (zone description) | - | - | computed |
| Zone (dispatch): | read-only | - | - | computed |
| Latitude, Longitude, Entered Date, Entered By, Last Updated, Last Updated By | read-only | - | - | |
- Zone and Dispatch Zone are recomputed from zip and country when the zip field is left (US uses the first 5 characters; only US and CA are looked up) (SitesMaint.cs:1538-1590), and again by `usp_site` via `f_get_region` and `f_get_dispatch_zone`.
- Assigned Client change reloads status, type and banner lists and enables the Save button (SitesMaint.cs:2247-2265).

### 5.4 Buttons
`&New`, `&Reset`, `&Save`, `&Close`, and: Contacts, Comments, Merge to this Site, Site History, Sync Orders, Site Equipment, Access Hours (bold red when the site has exceptions, tooltip "This site has Access Hours outside of the default hours."), Circuits, Order History. There is no Delete.
- **New**: clears the form, switches Search By to Site ID, disables the search, enables the group box, sets Active, reloads dropdowns, disables New (SitesMaint.cs:1741-1780).
- **Save**: enabled only after a change (dirty button). Order in `ValidateSite`: trim name; required fields (message **10 (REQUIRED_FIELD)** with the tag text); zip and city; phone mask; duplicate Location Code.
  - Duplicate Location Code (`SELECT site_id FROM site_client WHERE ca_location_cd = @loc AND site_id <> @id`) -> **1016 (DUPLICATE_LOCATION_CODE)** with {code, other site id, other site name}.
  - Success: **1108 (SAVE_COMPLETE)** with {"Site "}, then the site is reloaded.
  - Concurrency: **1077 (ALREADY_UPDATED)** with {"Site "}.
  - Any other failure: **1010 (COULDNT_SAVE)**.
- **Reset**: if Save is enabled, Yes/No/Cancel **10003**; Yes validates and saves, then clears; No clears; otherwise clears.
- **Close**: if Save is enabled, **10001** Yes/No/Cancel; Yes validates and saves, and cancels the close if that fails.
- Contacts, Comments, Merge, History, Equipment, Order History require a loaded site id (`searchSite.Value.Length > 0`). Sync Orders is refused with **1015 (SITE_SAVE)** while Save is enabled.

### 5.5 Save procedure (`usp_site`, `EV\modules.json`; SiteComponent.SaveSiteDetails line 995)
- Parameters: site_id (0 = insert), site_name, site_addr_1/2, site_city, site_state, site_zip (char 9, spaces removed), site_phone_num, site_country, store_num, zone, entered_by, status_cd, status_type_ind ("SITE"), last_update_userid, last_update_dt, curr_timestamp, active_ind, dispatch_zone, site_business_id (0 -> NULL), ca_location_cd, site_type_cd, site_locked_ind, client_uid, nickname, cust_site_cd, incident_emails; outputs `@sql_message`, `@final_site_id`.
- Insert: `entered_by` set; zone and dispatch zone from `f_get_region` / `f_get_dispatch_zone`. Update: matches `curr_timestamp`; **writes a `site_chg` history row first**, then updates `site`. `last_update_dt` is overwritten with `GETDATE()`.
- `site_client`: row deleted when `client_uid` is empty; inserted (with `chw_sync = 1`, `noi_enabled` from `chw_approved_clients.noi_enabled_default`) or updated otherwise.
- Concurrency in the proc is `RAISERROR(50010,...)` caught by `usp_handle_exception`. The client returns -2 only for a `@sql_message` of "UPDATED BY ANOTHER USER", which this proc no longer sets. So a stale save most likely surfaces as **1010**, not 1077. UNKNOWN until tested.
- Trigger `tr_u_site_history` on `site` is **disabled** (`trigger-metadata.csv`).
- Dialogs not documented in depth (UNKNOWN): Contacts (`ContactScreen`), Merge (`Site_Merge`), Site Equipment (`Inventory_AdjustInvQty`), Access Hours (`SiteAccessHrs`), Circuits (`CircuitsList`), Order History (`ViewSiteHistory`), Client Banner editor (`ClientSiteBusiness`).
  - Documented: Site Comments (`Site_Comments`: Site ID, Comments up to 3000 characters, required, Last Updated By/Date, buttons New, Print, Save, Delete, Close; messages 1007, 1108 with {"Site Comment "}, 1077, 10001; saved by `usp_site_comments`).
  - Documented: Site History (`SiteHistory`, read-only grid "Site History Details", Close only).
  - Documented: Orders Site Info / "Sync Orders" (grid with Select All, Save, Close; permission `ChangeOrdersSiteInfo`; messages "Orders Site Info" saved or failed).

## 6. Client Site Lookups (menu 204)

- Class `ClientSiteInfo`, `Client Profile\ClientSiteInfo.cs` (435 lines). Title "Client Site Lookups". The menu name is `ClientSiteInfo`, operation 618.
- **Permission gap.** The form never calls `GetFormPermission` and `openForm` does not set `FormMode` (MainForm.cs:2455-2470), so `BaseForm_Shown` applies no mode. A user with View permission can edit and save. Menu `N` still disables the item. Decide with the user whether to copy this or enforce V.
- Controls: group "Client" with an Assigned-client multi-column combo (Client ID, Client Name, Client Unique ID, CA Location Prefix; source `chw_approved_clients where active_ind='Y'`, blank row first), read-only "Client ID:" and "Client UID:" text boxes.
- Two dual-list panels: "Client Site Status" and "Client Site Type". Each has an unused list and a used list with `<<`, `<`, `>`, `>>` buttons; double-click moves an item. The used list has a single "Default" check box per item: only one item can be checked (`EnforceSingleCheck`).
- Both panels are disabled until a client is chosen.
- Sources:
  - Unused lists: `SQL_GET_SITE_STATUS` (statuses where `status_type_ind='SITE'` and `active_ind='Y'`) and `SQL_GET_SITE_TYPE` (`site_type` where `active_ind='Y'`).
  - Used lists: `usp_get_client_site_status_exclusive` and `usp_get_client_site_type_exclusive`.
- Buttons: `&Reset` (reloads from the database), `&Save` (disabled until a change), `&Close`.
- Changing the client with unsaved changes asks **1112200 (UNSAVED_CHANGES)** Yes/No; No reverts the combo. Closing with Save enabled asks the same message.
- Save: if the used status list is not empty and has no default -> **1111660 (DEFAULT_REQUIRED)** with {"Site Status"}; same for {"Site Type"}. Then calls `usp_i_d_client_site_status` / `usp_i_d_client_site_type` with (client_id, client_uid, comma list of codes, default code or NULL, emp_id) only for the panel that changed. Success: **1076 (SAVED_SUCCESSFULLY)** with {"Client Site Lookups"}, then reload. Exception: 119.
- The procs delete removed codes, insert added codes (`active_ind='Y'`, `last_update_userid`, `last_update_dt`), and update `default_ind` only when a default is given and differs from the current one. An empty used list removes all rows for the client (and then no default is needed).
- Tables written: `client_site_status` (also `status_type_ind='SITE'`) and `client_site_type`. No `curr_timestamp` check, so last save wins.
- Sites uses these lists: see 5.3 (status and type dropdowns).

## 7. Cross-entity behaviour

- Same button set, validation order, message ids and write mechanics for all 17 grid screens (section 3).
- Message ids used by the grid screens: 5000, 5004, 5005, 5006, 5014, 5017, 5026, 5030, 5032, 5033, 5034, 10001, 10003, 20001, 119. The ids 5036, 5001, 5009, 5011, 5013 are defined but not reachable for these tables.
- Delete exists nowhere in this batch. There are no in-use checks; the only protection against changes is that key columns become read-only after the first save. So reference tables referenced by foreign keys cannot be orphaned through this UI.
- Active flag is a plain checkbox. Inactive rows stay in the list and in grid sort order.
- All timestamps and users: `last_update_userid` = signed-in user, `last_update_dt` = server time at save.

## 8. Recommendations for the new screens

1. Keep one dedicated list page plus dialog per entity (portal rule), but reproduce legacy results: required flags, max lengths, upper-casing of codes and descriptions, default flags on New (3.4), code read-only after first save, and the 4 Sites popups.
2. Implement an explicit 2-column duplicate check for Periods, Reason Codes and Status. Make it case-insensitive only if the database collation is (UNKNOWN; check `columns.csv` `collation_name`). Legacy compares case-sensitively in the grid and relies on SQL for the rest.
3. Decide, entity by entity, whether to copy or fix: Zone flags, Client Billing Type "BOTH", Country `phone_len`, Reason Code empty category on update, Client Site Lookups View mode, update of 0 rows reported as success. Test comparisons should record the legacy result first.
4. Ask the user for `app_error_msg` text, or accept new wording with the same ids.
5. Compare "legacy vs new" with equal data: the legacy screens show every row and load no search. Use list filters only as additions.

## 9. Open questions / UNKNOWN

1. Exact message texts and icons for every id in section 7 and the Sites ids (10, 827, 828, 1006, 1010, 1012, 1015, 1016, 1076, 1077, 1108, 1111660, 1112200, 8016, 8032).
2. Deployed `BusinessData.xml` (the repo copy is used above); it decides Client Billing Type "BOTH" and year range.
3. Database collation, to decide the case-sensitivity of duplicates.
4. Whether `usp_handle_exception` re-raises (Sites concurrency message).
5. Runtime outcome of: new Country, new Service Type without ARS values, Reason Code update with empty category, Client Billing Type with BOTH.
6. Contents of the Sites sub-dialogs listed as UNKNOWN in 5.5, and `PrepareSearchSQL` wildcard rules.
7. View `v_*` definitions (they may filter rows); only the table definitions are in the evidence.
8. Whether Print should be kept.
