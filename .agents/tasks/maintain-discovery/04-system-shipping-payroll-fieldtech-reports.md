# Maintain discovery 04: Circuits, Shipping, Payroll, Field Technicians, Automated Reports, System

Read-only investigation of the legacy InsidEdge WinForms client. No code or database was changed or contacted.

Paths below are relative to `C:\Users\talhadmi\source\repos\insidedge-wcf-develop_new\insidedge-wcf-develop_new\Acuative.InsidEdge`.
Short names: **GMF** = `TelSource.InsidEdge.PresentationTier\GenericMaintanceForm.cs`, **GFC** = `TelSource.InsidEdge.BusinessTier\GenericFormComponent.cs`, **MF** = `TelSource.InsidEdge.PresentationTier\MainForm.cs`, **ev** = `analysis\insidedge-business\evidence\`.

## 1. Summary

- 38 visible menu items are in this batch. All have `display_ind = Y` and `active_ind = Y` in `ev\catalog-menus.csv`. The hidden parent "Carriers" (11, N/N) is out of scope. Its visible child "Carrier" (9, under Circuits 148) is in scope.
- **25 of the 38 screens are the generic grid editor `GenericMaintanceForm`.** MF:1009-1084 routes them into `CreateMaintenanceScreen(menuName)` (GMF:5176). They share one behaviour set (section 3) and differ only in the per-table column list in that `switch`.
- **2 screens use `MaintainUnified`** (Telerik grid with stored procedures): Client Inventory Report and Client Receiving Report (MF:963-984).
- **10 screens are dedicated forms:** RoleMaster, MenuMaster, OperationMaster, Operations (Role Permissions), RoleEmployeeAssociation, EmployeeRoleDetails, EmpLoginActivity, EmpShiftTemplate, TechnicianAreaAssign and XmlMaintenance.
- One more popup belongs to a generic screen: `CarrierProfile`, used by Carriers.
- **The generic editor writes with dynamic SQL**, built in `GFC.InsertUpdateRecords` (GFC:1872), not through stored procedures:
  - It stamps `last_update_userid` and `last_update_dt` (server time).
  - It checks concurrency with `SELECT COUNT(*) … WHERE curr_timestamp = 0x…` and returns -2, which shows message 20001.
  - It has no delete, except the five `cc_rpt_*` report tables, which delete by `record_id` with no concurrency check.
- **Message texts are not in source.** They live in DB table `app_error_msg`, loaded by `usp_GetErrorMsgs` (`BusinessTier\AssignPermissionProcess.cs:351`, MF:1879-1887). Only message IDs could be documented, so every text is **UNKNOWN** until a read-only export of `app_error_msg` is provided.
- **Business Data Maintenance does not use the database.** It edits an in-memory DataSet loaded from the server-side file `BusinessData.xml`, and saves by overwriting a file at a different relative path (`../../BusinessData.xml`). See 5.38.
- Permission screens (U/V/N) are listed in 3.2. Four forms never call `GetFormPermission`, so they show no view-only mode in legacy: MaintainUnified (both reports), EmpLoginActivity and XmlMaintenance.

## 2. Menu to form map

| Menu id | menu_name (permission key) | Caption | Group | Form | Table |
|---|---|---|---|---|---|
| 9 | Carrier | Carriers | Circuits | GMF + CarrierProfile popup | carrier |
| 12 | Circuit Interface Types | Circuit Interface Types | Circuits | GMF | circuit_interface_type |
| 13 | Circuit Signaling Types | Circuit Signaling Types | Circuits | GMF | circuit_signaling_type |
| 56 | Line Number Option | Line Number Options | Circuits | GMF | line_num_option |
| 57 | Line Types | Line Types | Circuits | GMF | line_type |
| 100 | Ship Carrier Desc | Shipping Carriers | Shipping | GMF | ship_carrier |
| 101 | Ship Method | Shipping Methods | Shipping | GMF | ship_method |
| 102 | Ship to Location | Ship To Locations | Shipping | GMF | ship_to_location |
| 103 | Ship Via | Ship Via | Shipping | GMF | ship_via |
| 180 | Country Ship Method | Country Shipping Methods | Shipping | GMF | country_ship_method |
| 181 | Country Shipping Requirement | Country Shipping Requirements | Shipping | GMF | country_shipping_req |
| 200 | Client Shipping Methods | Client Shipping Markup | Shipping | GMF | cc_ship_method |
| 25 | Compensation | Compensation Types | Payroll | GMF | compensation |
| 47 | Holiday | Holidays | Payroll | GMF | holiday |
| 73 | Payroll Schedule | Payroll Schedules | Payroll | GMF | payroll_schedule |
| 113 | Technician Area Assignment | Zip Code Assignment | Field Tech | TechnicianAreaAssign | emp_zip |
| 176 | EmpShiftTemplate | Shift Template | Field Tech | EmpShiftTemplate (default `openForm`) | emp_shift_param, emp_shift_template |
| 177 | SchedActivityType | Prviate Activity Types (sic) | Field Tech | GMF | sched_activity_type |
| 19 | Client Inventory Levels | Client Inventory Levels Report | Auto Reports | GMF | cc_rpt_client_inv_levels |
| 23 | Code Off Report | Code Off Report | Auto Reports | GMF | cc_rpt_code_off |
| 64 | Open Labor | Open Labor Report | Auto Reports | GMF | cc_rpt_open_labor |
| 84 | Project Status | Project Status Report | Auto Reports | GMF | cc_rpt_project_status |
| 104 | Shipped | Shipped Report | Auto Reports | GMF | cc_rpt_shipped |
| 201 | Client Inventory Report | Client Inventory Report | Auto Reports | MaintainUnified | cc_rpt_client_inventory |
| 202 | Client Receiving Report | Client Receiving Report | Auto Reports | MaintainUnified | cc_rpt_client_receiving |
| 124 | Versions | Versions | System | GMF | version |
| 3 | Assign Permission | Role Permissions | Security | Operations | role_oper_perm |
| 39 | Employee Role Details | Employee Role Details | Security | EmployeeRoleDetails | role_emp |
| 63 | Menu Master | Menu Master | Security | MenuMaster | menu (+operation, role_oper_perm via proc) |
| 66 | Operations Master | Operations Master | Security | OperationMaster | operation |
| 92 | Role Employee Association | Employee Role Association | Security | RoleEmployeeAssociation | role_emp |
| 93 | Role Master | Role Master | Security | RoleMaster | role, role_oper_perm, role_emp |
| 189 | EmpLoginActivity | Employee Login Activity | Security | EmpLoginActivity (default `openForm`) | emp_login_activity |
| 2 | App Resource | Application Resources | Programming | GMF | app_resource |
| 36 | Email | Application Email Format | Programming | GMF | email |
| 79 | Product Market Value Factor | Product Market Value Factor | Programming | GMF | prod_mkt_val_factor |
| 119 | Unit Cost Adjustment | Unit Cost Adjustment Codes | Programming | GMF | unit_cost_adj |
| 168 | BusinessData Maintenance | Business Data Maintenance | Programming | XmlMaintenance | none (XML file) |

Routing: MF:777-1218. The default branch `openForm(name)` (MF:2455) instantiates `PresentationTier.<menu_name>` by reflection; EmpShiftTemplate and EmpLoginActivity open that way. "Technician Area Assignment" goes through `OpenTechincianArea` (MF:1093).

## 3. Common behaviour of GenericMaintanceForm (applies to every GMF entity below)

### 3.1 Layout and buttons

| Control | Caption (designer) | Rule |
|---|---|---|
| Grid | — | Editable in place. All search, sort and filter is by column-header sort only. There is no search box (no "Search by"). Default order is the SQL `ORDER BY` given per entity. |
| btn_Add | **&New** | Appends a row. Mandatory cells are shown yellow. "Last Updated By" is prefilled with `"<userid> - <username>"` upper case and "Last Update Dt" with the server time. Both are read-only. Checkbox columns default to **Y**, except a list of display names (GMF:3907-3933) such as "Closed Ind". New and Save are then disabled until a cell changes (GMF:4035-4037). |
| btn_Save | **&Save** | Validates all changed rows (3.3), then inserts or updates. On success: message **5004**, then the grid reloads. |
| btn_Reset | **&Reset** | If there are unsaved changes: **10003** Yes/No/Cancel (Yes saves; No reloads). Otherwise it reloads (GMF:4500). |
| btn_Print | **&Print** | Screen capture print. Hidden on the cc_rpt screens. |
| btn_Close | **&Close** | On FormClosing with unsaved changes: **10001** Yes/No/Cancel (GMF:2978). |
| btnComments | **Edit Comments** | Visible only for bin, version, app_resource, email, package, country_shipping_req and the cc_rpt screens (GMF:221-226). Opens the `Comments` popup. Its max length is the column `_maxLength`, and it gets the form mode. It stays enabled in view mode (GMF:6759). |
| btnRec_email, btnBcc_email, btn_Delete, help icon | Edit Recipient Email / Edit BCC Email / Delete / ? | Only on the five cc_rpt screens (GMF:205-219). |
| Fixed columns | Last Updated By, Last Update Dt (`MM/dd/yyyy hh:mm tt`), hidden curr_timestamp | Appended by `BindGrid` (GMF:1446-1452). |

### 3.2 Permission (U/V/N)

- `FormMode = GetFormPermission(str_screenName)` (GMF:172). `str_screenName` is the menu name. `GetFormPermission` (`BaseForm.cs:2173`) looks for a row in the user's permissions where `menu_name = oper_name = <menu name>`: U if any role has U, else V, else N.
- **N:** message **8016**, then the form closes (`BaseForm.cs:2391`).
- **V:** the grid gets `ControlPermissinMode = V`, which makes it read-only with every cell grey (`TelSource.CustomControls\Custom\GenericDataGridView.cs:52-70`). Only Close, Print and Edit Comments stay enabled (GMF:173, 6759). The Comments popup receives `Mode = V`. The window title gets the suffix " (View Permission)"; U gets " (Update Permission)" (`BaseForm.cs:441, 526`).

### 3.3 Validation on Save (`validations`, GMF:2783)

1. **Mandatory:** every column whose `flag` is true (yellow), except checkboxes, must be non-empty. Otherwise message **5000**, with params {column caption, current row, error row, "Mandatory Field", table}. Focus moves to that cell.
2. **Duplicate check:** a changed row compared with all grid rows, keyed per table as below. It finds itself once, so ≥2 matches means a duplicate, which shows message **5005**. The comparison is client-side and covers only the rows loaded in the grid.

| Duplicate key in grid | Tables |
|---|---|
| cell 0 (string) | line_num_option, line_type, circuit_signaling_type, ship_carrier, ship_method, ship_to_location, compensation, version, sched_activity_type, prod_mkt_val_factor |
| cell 0 as Int16 | unit_cost_adj |
| cell 0 as DateTime | holiday |
| cells 0+1 | circuit_interface_type |
| cells 0+1+2 | ship_via, cc_ship_method |
| start_dt+end_dt | payroll_schedule |
| ship_cd + Country | country_ship_method |
| line_item_num + Country | country_shipping_req |
| none | carrier, email, app_resource, cc_rpt_* |

3. Table-specific checks: ship_carrier web address (**8014**, `isValidURL`) and client_acct_type.

**Cell-level checks** run on CellEndEdit (GMF:3030-3830):
- **Max length:** text longer than `_maxLength` on a Normal column shows **5034** and restores the old value. Rate, Compensation Amt, Discount Percentage, Markup Percentage, MFG List Price, Sale Price and Text Value are exempt.
- **Dates:** a date outside 01/01/1900–06/06/2079 shows **5033**. End date before start date shows **5017**.
- **Numeric limits:** the numeric columns listed per entity show **5036** when the value is >127 (tinyint) and **5030** when it is >32767 (smallint).
- **Email:** an invalid address shows **5023** (email table).
- **Description keys:** typing `<`, `>` or `'` in any column named `generic_desc` is blocked (GMF:999-1010).

### 3.4 Write path (`UpdateRowToDatabase` GMF:1863 → `GFC.InsertUpdateRecords` GFC:1872)

- **Update** happens when cell 0 is non-empty and the row is an existing row, with `ship_via` excluded (it can only insert).
  - The SQL is `UPDATE t SET col = NULLIF('val',''), …, last_update_userid = <user>, last_update_dt = <server time> WHERE <key> AND curr_timestamp = 0x…`.
  - Key: cell 0, by default. circuit_interface_type uses cells 0+1. ship_via, payroll_schedule and cc_ship_method use cells 0+1+2, and cc_ship_method compares `contract_cd` with `ISNULL(contract_cd,'')`.
  - The SET list covers columns 1..n (column 0 is not updated). Checkbox True/False is converted to Y/N.
- **Insert:** `INSERT INTO t(cols…, last_update_userid, last_update_dt) VALUES (…)`. Column 0 is omitted for identity tables (carrier, email, country_ship_method, country_shipping_req, app_resource; cc_rpt omits `record_id` and `ClientName`). Empty strings become `null`.
- **Concurrency:** before an update it runs `SELECT COUNT(*) FROM t WHERE curr_timestamp = <hex>`. A count of 0 returns -2, which shows **20001**. The statement runs in one transaction; if 0 rows are affected it rolls back.
- **Result messages:** -1 shows **5006**; anything else shows **5004**. This includes 0 rows affected, so a failed update can still say "saved" (see 6.4).
- **Delete:** cc_rpt only. Confirm with **5029** Yes/No. The row is removed from the grid. On Save, `DELETE t WHERE record_id='<id>'` runs with no concurrency check (GFC:2088).
- **Audit:** `last_update_userid` = logged-in emp_id; `last_update_dt` = DB server time (`GetServerDateTime`). Grid "Last Updated By" shows `"<emp_id> - <last>, <first>"` from the view join.

## 4. Generic-form entity sections

Key for the Fields tables: **M** = mandatory (yellow). **RO-old** = read-only on loaded rows, editable on a new row. **RO** = always read-only. Max = grid max length. DB = column from `ev\columns.csv`.

### 4.1 Carrier (menu 9) — GMF:6273, popup `PresentationTier\CarrierProfile.cs`
- Load: `SQL_ALL_Carrier` on `dbo.carrier`, ORDER BY carrier_id (GFC `SQL_ALL_Carrier`). PK carrier_id identity.
- Grid is fully read-only (GMF:227). **New** opens `CarrierProfile` (GMF:3874). Double-click opens CarrierProfile in edit mode `E` (GMF:5054). OK writes the values back into the grid row (`NewCarrierRow`, GMF:428); the user then presses Save.
- Grid columns: Carrier ID, Carrier Name, Carrier Address 1, Carrier Address 2, Carrier City, " State", ZIP, "Country ", Phone Num, Phone Number Extn, Text Message Addr.

| Popup field (caption) | Control | Rule | DB |
|---|---|---|---|
| Carrier Id: "(System Assigned)" | text, disabled | identity | carrier_id int |
| Carrier Name: | text M, max 30 | blank shows **5003** | carrier_name varchar(30) NN |
| Carrier Address1: / Address2: | text, max 100 | — | varchar(100) |
| Carrier(City, State, Zip, Country): | AddressControl, default country US | zip fails `CheckZipCode`, or mask incomplete, shows **8032**; zip cut to 9 chars | city 35, state char3, zip char9, country char3 NN |
| Carrier Phone Num: | masked by country phone mask (fallback 20 digits) | incomplete mask shows **827** | char(20) |
| Phone Extn: | numeric text | — | char(10) |
| Text Msg Address: | text max 100, hint "e.g. @xxxxxx.com" | must match `^@domain` regex, else **5037** | varchar(100) |

- Buttons: OK, Cancel. No delete. No duplicate check.
- Popup permission: `GetFormPermission("Carrier")`; Cancel is enabled in view mode (CarrierProfile.cs:85,364).
- Note: the grid columns State and ZIP declare max length 3 (GMF:6284-6285). This is not enforced because the grid is read-only.

### 4.2 Circuit Interface Types (12) — GMF:6239
- Load: `SQL_ALL_CIRCUIT_INTERFACE_TYPE` (v_circuit_interface_type), ORDER BY interface_type_cd. PK (connector_type_cd, interface_type_cd).

| Caption | Col | Type | Rule | DB |
|---|---|---|---|---|
| "Interface Type " | interface_type_cd | text | M, RO-old, max 1 | char(1) NN |
| "Connector Type " | connector_type_cd | text | M, RO-old, max 8 | char(8) NN |
| Active Ind | active_ind | checkbox Y/N | default Y | char(1) def 'Y' |

- Duplicate key: both cells. Update WHERE both. So on existing rows only Active Ind is editable.

### 4.3 Circuit Signaling Types (13) — GMF:6223
- `SQL_ALL_CIRCUIT_SIGNALING_TYPE`, ORDER BY signaling_type_cd. PK signaling_type_cd.
- Signaling Type Code (M, RO-old, max 1); Signaling Type Description (generic_desc, M, max 35); Active Ind (default Y).

### 4.4 Line Number Options (56) — GMF:5557
- `SQL_ALL_LINE_NUM_OPTION`, ORDER BY line_num_option_cd.
- Line Number Option Cd (M, RO-old, max 2); Line Number Option Desc (M, max 20). There is **no Active column**; the table has none.

### 4.5 Line Types (57) — GMF:5859
- `SQL_ALL_LINE_TYPES`, ORDER BY line_type_cd.
- Line Type Code (M, RO-old, max 10); Line Type Description (M, max 30). No Active column.

### 4.6 Shipping Carriers (100) — GMF:5663
- `SQL_ALL_SHIP_CARRIER_CODE` (dbo.ship_carrier), ORDER BY carrier_cd.

| Caption | Rule | DB |
|---|---|---|
| Carrier Cd | M, RO-old, max 3 | char(3) PK |
| Carrier Desc | optional, max 25, `<>'` blocked | varchar(25) null |
| Web Address | optional, max 25; if filled, must pass `isValidURL`, else **8014** | varchar(**50**) |
| Active Ind | default Y | char(1) def Y |

### 4.7 Shipping Methods (101) — GMF:5428
- `SQL_ALL_SHIP_TO_CODE` (dbo.ship_method), ORDER BY ship_cd.

| Caption | Rule | DB |
|---|---|---|
| Shipping Cd | M, RO-old, max 3 | char(3) PK |
| Shipping Description | M, max 35 | varchar(35) NN |
| Carrier Cd | multi-column dropdown, **M**. Initial list is `SQL_CARRIER_CD` (active ship carriers). The editor list on cell enter is `SQL_SHIP_CARRIER` (all of v_ship_carrier, **no active filter**) (GMF AttachDataSource "Carrier Cd") | char(3) null |
| Discount Percentage | **RO**, decimal 3.2, New defaults 0.00, format N | decimal(5,2) def 0 |
| Markup Percentage | M, decimal 7.4, format N | decimal(5,2) def 0 |
| Business Days | M, max 3, integer; >127 shows **5036** | tinyint |
| Active Ind | default Y | |

### 4.8 Ship To Locations (102) — GMF:5677
- `SQL_ALL_SHIP_TO_LOCATION`, ORDER BY cd.
- Ship to Location Cd (M, RO-old, max 1); Ship to Location Desc (M, max 20); Active Ind (default Y).

### 4.9 Ship Via (103) — GMF:5631
- `SQL_ALL_SHIP_VIA` (v_ship_via), ORDER BY contract_cd. PK (contract_cd, client_id, carrier_cd).

| Caption | Control | Rule |
|---|---|---|
| Contract Cd | multi-column (Contract_CD, ClientID, Client Name, Contract Name) | M, RO-old. Search starts after 3 letters. Source `SQL_CONTRACT_NAME` (contract num LIKE 'x%', active clients only, ORDER BY client_id, client_name), or `SQL_NEW_CONTRACT_NAME` filtered by client id. No match shows **79**. |
| Client Id | text, integer, max 5 | M, RO-old. On end edit, a client with no contract, or a contract not owned by the client, shows **5019** and clears the cell (GMF:3270-3310). Out-of-range int shows **1058**. |
| Carrier Cd | multi-column (CarrierCD, Carrier Description) | M, RO-old. Editor list `SQL_SHIP_CARRIER` (all carriers). |

- **Insert only.** Update is explicitly skipped for ship_via (GMF:1885), so all cells of a saved row are read-only and the row cannot be changed or deleted.
- Duplicate key: all 3 cells.

### 4.10 Country Shipping Methods (180) — GMF:6479
- `SQL_GET_ALL_COUNTRY_SHIP_METHOD`, **no ORDER BY**. PK ship_method_id (identity). DB unique key (country, ship_cd).

| Caption | Rule |
|---|---|
| Ship Method ID | RO (identity) |
| Shipping Cd | multi-column (Shipping Cd, Shipping Description) from `SQL_ALL_SHIP_TO_CODE` (**all**, not active-filtered), M |
| Country | multi-column (Country, Country Name) from `SQL_ALL_COUNTRY` (all), M |
| Transit Days | M, max 2 |
| Discount Percentage | M, decimal 3.2 |
| Active Ind | default Y |

- Duplicate: ship_cd + Country.

### 4.11 Country Shipping Requirements (181) — GMF:6502
- `SQL_GET_ALL_COUNTRY_SHIP_REQUIREMENT`, no ORDER BY. PK shipping_req_id. DB unique key (country, req_ind, line_item_num).
- Shipping Req ID (RO); Country (multi-column, M); **Req Ind** (checkbox, default Y); Line Item Num (M, max 2); Comments (RO cell, max 8000, edited only through Edit Comments); Active Ind (default Y).
- Duplicate check in the grid: line_item_num + Country only. It does not include req_ind, so it is stricter than the DB key.

### 4.12 Client Shipping Markup (200) — GMF:5455
- `SQL_CC_SHIPPING_METHODS` (cc_ship_method LEFT JOIN ship_method), ORDER BY client_id, contract_cd, ship_cd. The title passed is "Client Ship Method", but the form caption and permission key use the menu name. No PK; DB unique key AK_CcShipMethod (client_id, contract_cd, ship_cd).

| Caption | Rule |
|---|---|
| Client Id | M, RO-old, int, max 5. No client-existence check (the CellEndEdit client checks apply only to ship_via and cc_rpt). |
| Contract Cd | multi-column, RO-old, **optional**. The editor list is the client's contracts (`GetCLIENTCONTRACTNUM(client_id)`). |
| Shipping Cd | multi-column (Shipping Cd, Shipping Description), M, RO-old, all ship methods |
| Markup Percentage | M, decimal 7.4 |

- No Active column. Duplicate: all 3 key cells. Update WHERE 3 cells with an ISNULL on contract_cd.

### 4.13 Compensation Types (25) — GMF:6045
- `SQL_ALL_COMPENSATION`, ORDER BY comp_cd.
- Compensation Cd (M, RO-old, max 2); Compensation Desc (optional, max 50); Compensation Amt (M, 7.2, currency format, New defaults 0.00); Active Ind (default Y).

### 4.14 Holidays (47) — GMF:5934
- `SQL_ALL_HOLIDAY`, ORDER BY holiday_dt. PK holiday_dt.
- Holiday Date (calendar `MM/dd/yyyy`, M, RO-old; outside 1900–2079 shows **5033**); Holiday Name (M, max 30). No Active column. Duplicate by date.

### 4.15 Payroll Schedules (73) — GMF:5412
- `SQL_ALL_PAYROLL_SCHEDULE`, ORDER BY start_dt. PK (start_dt, end_dt).
- Start Date, End Date, Pay Date: calendars, M, RO-old. Double-click on an empty End or Pay date fills today (GMF:5118). End before Start shows **5017**. Range check shows **5033**.
- Payroll Num: M, max 3; >127 shows **5036**.
- W2 year: M, max 5; >32767 shows **5030**.
- Closed Ind: checkbox, **no default**. Ticking it on an unticked row asks **5014** Yes/No (GMF:4687).
- Update WHERE uses start_dt, end_dt **and pay_dt** (3 cells, GMF:2209).

### 4.16 Private Activity Types (177) — GMF:5891
- `GetSchedActivity` (dbo.sched_activity_type LEFT JOIN employee), **no ORDER BY**. Title "Schedule Activity Type".
- Activity Type (M, RO-old, max 3); Activity Desc (M, max 50, `<>'` blocked); Work Time Ind (checkbox, default Y); Active Ind (default Y).
- DB column `comments_req bit default 0` is not on the screen.

### 4.17 Versions (124) — GMF:5308
- `SQL_ALL_VERSION`, ORDER BY version_num.
- Version Num (M, RO-old, max 8); Version Dt (calendar, M, range check **5033**); Comments (RO cell, max 500, through Edit Comments; read-only on a new row).

### 4.18 Application Resources (2) — GMF:5773
- `SQL_ALL_APP_RESOURCE`, ORDER BY resource_id. Identity resource_id.
- Resource ID (RO); App ID (M, int, max 5; >32767 shows 5030); Group ID (same); Resource Name (M, max 50); VarChar Value (optional, 255); Text Value (optional, length check exempt); Dev Comments (RO cell, 255, through Edit Comments).
- No duplicate check. No delete.

### 4.19 Application Email Format (36) — GMF:5954
- `SQL_ALL_EMAIL`, ORDER BY email_id.
- Email ID (RO identity); Email Resource Name (M, 50); Email From (M, 500); Email To (M, 500); Email CC (500); Email Subject (100); Email Body (M, 5000; DB varchar(max)); Comments (RO, 1000, popup).
- From, To and CC go through `isEmail` on end edit; invalid shows **5023** and the old value is restored (GMF:3450).
- DB columns email_bcc, active_ind and mime_type are not shown.

### 4.20 Product Market Value Factor (79) — GMF:5731
- `SQL_ALL_PROD_MKT_VAL_FACTR`, ORDER BY term_year.
- Term Yr: dropdown from BusinessData XML table `TERMYEAR` (1–20), M, RO-old.
- Rate: optional, decimal 7.4, `N4`, New defaults 0.0000; blanking it restores the old value.
- Active Ind: checkbox, default Y.

### 4.21 Unit Cost Adjustment Codes (119) — GMF:5501
- `SQL_ALL_UNIT_COST_ADJ`, ORDER BY cd.
- Unit Cost Adjustment Cd (M, RO-old, int, max 3; >127 shows **5036**); Unit Cost Adjustment Desc (M, 35); Active Ind (default Y).

### 4.22 Automated Reports: Client Inventory Levels (19), Code Off (23), Open Labor (64), Project Status (84), Shipped (104) — GMF:6293-6410, common columns GMF:6534

- Loads: `SQL_CLIENT_INV_LEVELS`, `SQL_CODE_OFF`, `SQL_OPEN_LABOR`, `SQL_PROJECT_STATUS`, `SQL_SHIPPED`.
  - Each is an inner join of the report table with v_client_contract and v_client, ORDER BY record_id.
  - Because of the inner join, rows whose contract no longer exists are hidden.
- Tables: cc_rpt_client_inv_levels, cc_rpt_code_off, cc_rpt_open_labor, cc_rpt_project_status, cc_rpt_shipped.
- Common columns:

| Caption | Rule |
|---|---|
| Record ID | RO identity |
| Client Name | multi-column search (ClientName, City, State, Phone Number, Client ID) via `ClientComponent.SQL_CLIENT_ID_RPTAUTO('<typed>%')`, M. Unknown name shows **5015**. |
| Contract Cd | multi-column (Contract_CD, Contract Name, SubClient Name) from `GetCLIENTCONTRACTNUM(client_id)`, M. Read-only until a client is chosen. No contracts shows **5016**. |
| Client ID | M, int, max 10. Invalid shows **5019**. Changing the client clears the contract. |
| Recipient Email | M, RO cell, max 1500; edited with **Edit Recipient Email** (`EmailPopup`) |
| Bcc Email | RO cell, 250; **Edit BCC Email** |
| Frequency | dropdown from XML `CLNINVFREQ`: Daily(Tuesday - Saturday)=D, Weekly=W, Daily(EveryDay)=E, Monthly=M. M. |
| Format | dropdown from XML `CLNINVTYPE`: RTF, XLS, PDF. M. |
| Comments | RO cell, 300; **Edit Comments** |

- Per-report extra columns:
  - Client Inventory Levels: "Show Field Levels" (output_detail, tinyint 1/0, New defaults checked).
  - Open Labor: "Show Scheduled Techs" (output_scheduled_emp, tinyint).
  - Project Status:
    - "Show Details " (output_detail) and "Daily Report " (daily_rpt).
    - "By Zone": dropdown of "All" plus active zones (`GetZone_SQL`); All is stored as 999.
    - "By State": dropdown of "All" plus active states (`GetState_SQL`); All is stored as '0'.
    - "Emp Type Cd": dropdown from XML `EMPTYPE` (ALL, CRM, PRM).
    - "Emp_ID": multi-column (Employee Name, Emp_ID), read-only when the type is ALL. An invalid employee shows **5025**.
  - Code Off and Shipped: common columns only.
- Buttons: New, Save, Reset, Close, Delete (confirm **5029**, executes on Save), Edit Recipient Email, Edit BCC Email, Edit Comments, help icon (`GetInstructions("MAINTENANCE","NOTE")`). Print is hidden.
- No duplicate check. No concurrency on delete.
- The insert of output_detail / output_scheduled_emp reads hard-coded cell index 9 (GMF:2380).

## 5. Dedicated forms

### 5.23 Client Inventory Report (201) / 5.24 Client Receiving Report (202) — `PresentationTier\Maintenance\MaintainUnified.cs`

- Titles: "Maintain Client Inventory Report" (MaintainUnified.cs:209) and "Maintain Client Receiving Report" (:815). Telerik grid with filtering on and the group panel off.
- Buttons: Add (new row), Delete (confirm **736**, marks the row Mode D), Reset (reload), Save, Close (unsaved changes: **10001**).
- **No GetFormPermission call** in MaintainUnified, so FormMode stays null and there is no view-only mode or N-close (see 6.1).
- Sub-permission: `GetSubFormPermission("Client Inventory Report","AllowMultipleContracts")`, or `("Client Receiving Report","ReceivingAllowMultipleContracts")`. When it is U, Contract Cd is optional and multi-select (MaxItems 0). Otherwise it is required with a single pick (:230, 837, 570-580).
- Inventory columns (:232-440):
  - Record ID (hidden).
  - Client ID: multi-combo, display client_name, required.
  - Contract Cd: checked dropdown of the client's contracts with `end_dt > now`.
  - To Email: required. To Email and BCC Email: semicolon list; each entry must pass isEmail, else cell error "Invalid Email Address".
  - Report Frequency: XML CLNINVFREQ by SEQ_NUM, required.
  - Report Format: CLNINVTYPE, required.
  - Comments.
  - Include Sub Warehouse, Include Field, Include Vendor, Include Client PO, Excel Friendly: checkboxes, int.
  - Report Type: app_lookup group `RptClInv_RptType`.
  - Only Shortages: app_lookup group `RptClInv_Shortage`.
  - Serial Attributes: checked list of serial app attributes, max 3.
  - Active?
  - Last Update By, Last Update Dt: read-only.
- Required-field error text: "`<Header>` is required." (:717).
- Receiving columns (:839-1002) differ:
  - Subclient ID: active subclients of the client, multi-select; it is cleared when the client changes.
  - Include RMA, Report Type (`RptClRecv_RptType`), Serial Attributes, Excel Friendly, Comments, Active?
- Load procs: `usp_cc_rpt_client_inventory_GetAll` / `usp_CcRptClientReceiving_GetAll`.
- Save procs, one transaction (GFC:3070, 3382):
  - Upsert: `usp_cc_rpt_client_inventory_i_u` / `usp_CcRptClientReceiving_i_u`, with @record_id, @curr_timestamp, every column above, and @last_update_userid.
  - Delete: `usp_cc_rpt_client_inventory_d` / `usp_CcRptClientReceiving_d`, with @record_id and @curr_timestamp.
  - 0 rows affected throws and rolls back. Success shows **7003**.
- DB defaults: active_ind 'Y'; include_field 1; include_rma 1; others 0.

### 5.25 Role Master (93) — `PresentationTier\Security\RoleMaster.cs`, `BusinessTier\RoleComponent.cs:160-325`

- Layout: header fields plus a list grid ("List of Roles :"; columns Role Id, Role Name, Role Description, Active). The grid is read-only; a click loads the header. Load SQL `select … from role` has **no ORDER BY** (RoleComponent.cs:163).
- Fields:
  - Role ID: disabled.
  - Role Name: required, max 50.
  - Role Description: max **150**; the DB column is varchar(100).
  - Comments: max 1000.
  - Active ?: checkbox. Add sets it unchecked.
- Buttons: &Add, &Delete, &Save, &Undo, &Close. Permission key "Role Master". View mode enables only Close and the grid (RoleMaster.cs:66-67).
- Save:
  - Confirm **10002** {"Role"}.
  - Blank name shows **1007** {"Role Name"}.
  - Insert with an existing name (case-insensitive) shows **1107**. Update with another role's name shows **60**.
  - Insert runs dynamic SQL that inserts `role`, then inserts `role_oper_perm` with 'N' for **every operation** (RoleComponent.cs:207-219). Success shows 5004; failure 5006.
  - Update compares curr_timestamp in C#; a mismatch shows **20001**. Success shows 607; failure 608.
- Delete: confirm **1072** {"role"}. Deletes role_oper_perm, role_emp and role in one transaction (cascade, no in-use check). Success shows 5021 {"Role"}; failure 5022.
- Close with unsaved changes: **10001**.

### 5.26 Menu Master (63) — `Security\MenuMaster.cs`, `BusinessTier\MenuComponent.cs`

- Grid columns: Menu Id, Parent Name, Menu Name, Display Name, Active, Display. ORDER BY menu_name.
- Fields:
  - Menu ID: disabled.
  - Menu Name: required, max 50.
  - Display Name: required, no max set (DB 50).
  - Parent Menu: combo of all menus by name; "--" for none.
  - Menu Description: max 100.
  - Active ?, Display ?: checkboxes. Add sets both unchecked.
- Save:
  - Confirm 10002 {"Menu"}. Required fields show 1007.
  - Insert duplicate name shows 1107 {"Menu/Operation"}. Update duplicate shows 60.
  - Proc `usp_security_i_u_menu_operation` with @menu_id, @menu_name, @menu_desc, @display_menu_name, @parent_menu_id, @display_ind, @active_ind, @oper_id=0, @oper_name='', @last_update_userid, @curr_timestamp, @mode I/U/D and @table_type 'M'. The proc reads and writes menu, operation and role_oper_perm (ev procedure-table-access).
  - A proc error containing "CURRENT TIMESTAMP" shows **20001**. A unique-index error `ndx_Operation_OperName` shows 1107.
- Delete: confirm 1072 {"menu"}; same proc with mode D.

### 5.27 Operations Master (66) — `Security\OperationMaster.cs`, `BusinessTier\OperationComponent.cs`

- Grid: Oper Id, Menu Name, Oper Name, Active. Load: operation join menu, no ORDER BY.
- Fields: Operation ID (disabled); Menu Name (combo, required, menus by name); Operation Name (required, max 50); Active.
- Save: same proc with table_type 'O' and @menu_id, @oper_id, @oper_name, @active_ind. Required fields show 1007. Insert duplicate (case-insensitive) shows 1107 {"Operation"}; update duplicate shows 60. Messages 5004/5006, 607/608, 20001.
- Delete: confirm 1072 {"operation"}; mode D.

### 5.28 Role Permissions (3) — `Security\Operations.cs`, `BusinessTier\RoleMenuOperPermComponent.cs`

- Title "Assign Permissions". Permission key "Assign Permission". View mode enables only the role dropdown and Close.
- Role Name dropdown: all roles ORDER BY role_name.
- Menu grid: role_oper_perm for operations whose oper_name equals the menu name, ORDER BY menu_name. Columns Update, View and None are mutually exclusive checkboxes; "Select All" radio buttons (Update, View, None) set every row.
- Operations grid "Operations :<role>": the non-menu operations of the selected menu. Shown only when that menu row is U or V. It has its own Select All.
- Save: every changed row runs `EXEC usp_u_assign_permission @role_id, @oper_id, @permission_ind, @last_update_userid, @sp_message=''`, all in one transaction. Success shows **5004** {"Permission "}; failure **1010**.
- Undo restores the loaded state. Close with pending changes shows **197** Yes/No.

### 5.29 Employee Role Association (92) — `Security\RoleEmployeeAssociation.cs`

- Controls:
  - Role Name combo (all roles); the first role is selected on load.
  - Filter By: "Employee Type" or "Employee Title". Second filter: active types, or all titles, formatted "cd--desc".
  - List "Employees: (Id-Name-Type-Title)": active employees not in the role.
  - List "Employees in `<role>`": employees in the role.
- Buttons: Add >, Add All >>, < Remove, << Remove All, Save, Undo, Close. Save is enabled only when FormMode is U.
- Save: computes the added and removed employees, then runs `EXEC usp_employee_role @emp_id, @role_name, @last_update_userid, @mode 'A'|'D'` for each. Success shows **5004** {"Role "}. Close with pending changes shows **197**.

### 5.30 Employee Role Details (39) — `Security\EmployeeRoleDetails.cs`

- Two employee search controls (Emp ID text max 10 / Emp Name multi-combo max 30).
- Roles list for employee 1 (`RoleComponent.ShowAll(empId)`). A menu tree of the selected role shows colored Update / View / None legends. Expand All / Collapse All.
- Save and Copy To both copy all of employee 1's roles to employee 2 through `usp_employee_role` mode A. Success shows **1078** {"Saved"/"Copied", search type, emp}; otherwise **1079**.
- Messages:
  - Both employees missing: **1080**.
  - Employee 1 has no roles: **1081**.
  - No employee with that name: **1082**.
  - Invalid emp ID: **1025**; overflow **1058**.
  - Close without copying: **1084**.
  - Reset: **10000**.
- View mode enables only the two search controls, Expand All and Close.

### 5.31 Employee Login Activity (189) — `Employee\EmpLoginActivity.cs`

- No GetFormPermission call (see 6.1).
- Radio buttons: "View Login Activities" / "Reset User Password".
- Activity Type: combo from `usp_employee_login_activity_ControlValues @SearchFlag='AT'`. Values used: ALL, CP, FP, SL, FL, RP.
- Employee search: "All Employees" / "Employee ID" (numeric, max 9) / "Employee Last Name". Start Date and End Date.
- Retrieve validation:
  - Employee ID empty: **814**. Last name empty: **821**.
  - Start > End: **5017**. Only End given: **55506**. Only Start given: **55507**.
- Grid: Employee Name, Emp ID, Activity Date, IP Address, Activity, Activity Error, Last Updated Username, Last Updated UserId, Last Updated Date. Label "Rows returned: N"; empty result shows "Results returned 0 records.".
- Data: `usp_employee_login_activity_report` with @emp_id (0 = all), @changed_pw, @forgot_pw, @successfull_login, @activity_error, @reset_pw_by_admin, @StartDate, @EndDate, @activity_type.
- Reset Password flow:
  - Confirm **1111727**.
  - Calls `usp_employee_u_emp_login_activity`, then `LoginComponent.GenerateNewPassword` and `UpdatePassword(...,"F")`.
  - Shows the hard-coded box "Password is send to `<email>`" with title "Reset Password". The email send is commented out.
  - Writes `usp_employee_i_emp_login_activity` with the comment "Reset password by system admin.".
  - No email: **1111728**. Invalid ID or email: **1111732**.

### 5.32 Shift Template (176) — `ShiftPlanner\EmpShiftTemplate.cs`

- Title "Technician Shift Template". Permission key "EmpShiftTemplate"; view mode enables Close only.
- Tech grid (`ShiftTemplate_GetTech.sql`: active TECH employees with a 360-valid employment type, plus techs that already have templates). Columns Tech Id, Tech Name, City, State, Zip, Country, Active, Consultant, Zone, Emp Title.
- Shift Parameter panel (emp_shift_param): Start Time, End Time, Travel To/From/Max Hrs, SnapTime, Cost Km/Hrs/OT, OverTime Hrs, Alt Travel To Hrs, ARS Valid Ind, Last Upd By/Dt.
- Shift Template grid (emp_shift_template): Sched Start Dt, Sched End Dt, Recurrence (combo `SQL_ALL_RECURRENCE`), Start Time, End Time, the same hours/cost columns, Last Updated By. Option "Display Current Template".
- Buttons: Add (parameter), Add Template, Delete (new rows only, else "Cannot delete existing row."), Save, Reset (**10003**), Close (**10001**).
- Validation texts (hard-coded, EmpShiftTemplate.cs:770-830, 1040-1115):
  - "Invalid Start Time; ", "Invalid End Time; ", "End time should be greater than Start Time; ".
  - "<X> should be greater or equal to 0; ", for each hours and cost field.
  - "Invalid Scheduled Start Date; ", "Scheduled End Date should be greater than Scheduled Start Date; ", "Scheduled Start Date cannot be less than today; " (new rows).
  - "Recurrence cannot be empty;", "Duplicate recurrence row not allowed for given time period; ".
  - Plus "Please add and save Shift Parameter before adding new template", "Please fix all the Shift Parameter errors before save", "Successfully Saved Changes".
- Save: `usp_ShiftTemplate_Save @XMLString` writes emp_shift_param, emp_shift_template and employee (emp_360_valid_ind).

### 5.33 Zip Code Assignment (113) — `Employee\TechnicianAreaAssign.cs`, `BusinessTier\ZipCodeComponent.cs`

- Title "Employee Zip Code Assignment". Permission key "Technician Area Assignment". View mode enables Reset, Retrieve, Print, Close, the top group and Unassigned Zip.
- Controls:
  - Country: USA or Canada.
  - Employee: active technicians, max 9; invalid shows 814.
  - Options: "", Assign Zipcodes, Reassign Zipcodes, Erase Entire Assignment, Erase Portion Of Assignment.
  - Assignment Option: By State, By Area Code, By County, By City, By ZipCode Block. ZipCode Block uses From and Thru fields.
  - State/Province, Area and Selected lists; Reassign To combo.
- Grid: Zip code, Zone, Fips, Town, Country, State, AreaCode, Latitude, Emp Id, EmployeeName, Reassign(Y/N).
- Buttons: Retrieve, Unassigned Zip (popup; N shows 8016), Select All, Cancel Selection, Save, Reset (10003), Print, Close (10001).
- Procs:
  - Assign: `usp_TechnicianArea_i_u_zipcode`.
  - Reassign: `usp_TechnicianArea_u_ReAssignzipcode`.
  - Erase: `usp_TechnicianArea_u_Erasezipcode` with cc_ind P or E.
  - All write emp_zip, with PK (zip, emp_id).
- Messages:
  - Assigned: 841. Reassigned: 842. Erase all: 832. Erase portion: 833.
  - Cannot erase: 831. Cannot reassign: 830.
  - Thru missing: 8004. From missing: 8005.
  - Errors: 8006, 8007, 8008.
  - Select portion: 8009. Please select: 8030. No zips: 8003. Zip / zip range: 837 / 838.
  - Concurrency, or a `PK_emp_zip` violation: 20001.

### 5.38 Business Data Maintenance (168) — `PresentationTier\Utilities\XmlMaintenance.cs`

- Title "Xml Maintenance". No GetFormPermission call.
- Controls:
  - "Business Data Roots" dropdown: one entry per DataTable in `MainController.BusinessXmlData`.
  - Grid columns Seq Num (SEQ_NUM), Display Member (DISPLAY_MEMBER), Value Member (VALUE_MEMBER), Comment (COMMENT). AllowUserToAddRows = false.
  - "Name of Root:" text with " Add Node", which adds a table with those 4 columns; empty name shows "Enter Node Name.".
  - "Add Value" appends a row. "&Save". There is **no delete** of rows or nodes.
- Save validation (hard-coded MessageBox text, zero-based row index):
  - "Please Enter Display Member in row N" / "Please Enter Value Member in row N".
  - Confirm "You are about to change the sensitive Business data required for the program\n Are really sure you want to save the change?" (title "Confirm Save").
  - Success "Business Data Saved".
- **Storage (answers the brief):**
  - Read: at login, `MainForm.GetAllXMLData` (MF:1856) calls `LoginComponent.GetBusinessXml()` (`BusinessTier\AssignPermissionProcess.cs:296`). This reads the **file `BusinessData.xml` in the WCF server's working directory** (repo copy `TelSource.InsidEdge.RemotingServer\BusinessData.xml`). It then replaces placeholder keys with `app_lookup.lookup_desc` for `group_name='INVOICE' and active_ind='Y'` (a read-only DB query). The client loads the result into a DataSet.
  - `GetBusinessData()` (:264) returns an empty list; its `ReadXml` is commented out.
  - Write: `SaveBusinessXml(xml)` (:332) **deletes and rewrites `../../BusinessData.xml`** relative to the server working directory. That is not the file that was read. No stored procedure or table is involved.
- The file has 77 roots. Ones used by this batch:
  - CLNINVFREQ: Daily(Tuesday - Saturday)/D, Weekly/W, Daily(EveryDay)/E, Monthly/M.
  - CLNINVTYPE: RTF, XLS, PDF.
  - EMPTYPE: ALL, CRM, PRM.
  - TERMYEAR: 1–20.

## 6. Cross-entity findings and open questions

1. **Missing view mode.** MaintainUnified, EmpLoginActivity and XmlMaintenance never set FormMode, so V or N users can still edit there in legacy. Recommendation: apply the normal menu permission in the new screens. Ask the user whether parity should include this hole. Default reading: enforce the menu permission.
2. **Message texts are UNKNOWN.** They are in `app_error_msg` (`usp_GetErrorMsgs`), which is not in `ev\`. IDs used in this batch:
   - Generic form and reports: 5000, 5004, 5005, 5006, 5014, 5015, 5016, 5017, 5019, 5023, 5025, 5029, 5030, 5033, 5034, 5036, 8014, 8016, 10001, 10003, 20001, 79, 1058, 7003, 736.
   - Carrier popup and security forms: 5003, 827, 8032, 5037, 10002, 1007, 1107, 60, 607, 608, 5021, 5022, 1072, 197, 1010, 1078-1084, 1025, 10000.
   - Login activity and zip code assignment: 814, 821, 55506, 55507, 1111727, 1111728, 1111732, and 829-842 / 8003-8030 (zip).
   - A DBA-provided read-only export of this table is needed to test text parity.
3. **Dynamic SQL with string concatenation** in GFC.InsertUpdateRecords, RoleComponent and RoleMenuOperPermComponent (quotes are only doubled). The new API must use parameterized commands. This changes no visible behaviour.
4. **Silent false success.** Generic updates that affect 0 rows roll back but still show 5004 (GMF:2601). This can happen with payroll_schedule, whose WHERE includes pay_dt (4.15). Recommendation: report a failure. Confirm with the user.
5. **Ship Via is insert-only** in legacy (GMF:1885); rows cannot be edited or deleted. Keep it that way unless told otherwise.
6. **Lookup sources differ between first load and the edit dropdown:**
   - Shipping Methods carrier: active on load, all in the editor.
   - Country Shipping Methods and Client Shipping Markup: Shipping Cd from all ship methods.
   - Countries: all countries.
   - Plan the new dropdowns explicitly. Recommendation: active only for new values, while still displaying the current inactive value.
7. **Grid maximum lengths shorter than the DB, or with no DB-side limit at all:**
   - Ship carrier web address: 25 in the grid, 50 in the DB.
   - Role description: 150 in the UI, 100 in the DB (the UI allows longer than the DB).
   - Carrier grid State/ZIP: 3, not enforced.
   - Recommendation: use the legacy UI limit when it is smaller and the DB limit otherwise.
8. **Duplicate checks are client-side only** (rows loaded in the grid). The DB enforces the PKs and unique keys listed per entity. The new server must return a duplicate error mapped to 5005.
9. **No delete** exists on any GMF entity except the cc_rpt reports. Role, Menu and Operation have hard delete; Role delete cascades its permissions and employee links.
10. **Business Data save path mismatch** (5.38). The save writes `../../BusinessData.xml` while reads come from the working directory, and the saved file has INVOICE placeholders already replaced. Recommendation: the new screen should keep the file-based store behind one configured path. Ask the user whether the new screen should edit the file at all, given "no DB change".
11. **Open questions:**
    - `ClientComponent.SQL_CLIENT_ID_RPTAUTO` and `GetCLIENTCONTRACTNUM` SQL text was not read (UNKNOWN filter and active rules).
    - `EmailPopup` and `Comments` popup validation was not read (UNKNOWN).
    - The `usp_security_i_u_menu_operation`, `usp_u_assign_permission`, `usp_employee_role` and `usp_ShiftTemplate_Save` bodies are not in source (UNKNOWN internal rules). Only their table access is known (`ev\procedure-table-access.csv`).
    - `usp_employee_login_activity_ControlValues` is absent from the evidence.

## 7. Recommendations (not implemented)

- Build each entity with its own component set under `ui/portal/src/app/pages/setup/<route>/`, per the frontend rule. Use the existing route names in `setup.routes.ts`.
- Reproduce sections 3.1–3.4 once as shared test fixtures: mandatory, max length, duplicate (5005), concurrency (20001), audit columns, Active default Y, no delete. Then assert per-entity column specs from section 4.
- Request the `app_error_msg` export before writing message-text assertions.
