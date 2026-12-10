# Legacy discovery 02: Products, Vendors, Bin Locations, Warehouses, Trucks

Read-only. No database was contacted and no code was changed. Proc bodies come from `EV\modules.json` (an offline export), not from a live database.

Paths are shortened:
- `L` = `C:\Users\talhadmi\source\repos\insidedge-wcf-develop_new\insidedge-wcf-develop_new\Acuative.InsidEdge`
- `PT` = `L\TelSource.InsidEdge.PresentationTier`
- `BT` = `L\TelSource.InsidEdge.BusinessTier`
- `GMF` = `PT\GenericMaintanceForm.cs`
- `GFC` = `BT\GenericFormComponent.cs`
- `EV` = `L\analysis\insidedge-business\evidence`

Shared generic-grid behaviour (layout, upper-casing, character filters, New/Save/Reset/Close mechanics, dynamic SQL, `curr_timestamp` check, result codes) is documented in `03-reference-clients-sites.md` section 3. It applies unchanged to the seven generic screens in this batch. This report gives their per-table configuration and the differences only.

## 1. Summary

1. **Seven of the fourteen screens are rows of the generic grid** (`GenericMaintanceForm`, case group at MainForm.cs:1021-1078): Product Class Codes, Inventory Tracking Codes, Product Types, Stocking Codes, Packages, Vendor Types, Bins. **Warehouse Bin Locations** is also the generic grid, with a Warehouse + Rack header filter and a Retrieve button.
2. **Five screens are dedicated forms**, each with a "Search by" control, a detail panel and New / Save / Reset / Close / Print:
   - Manufacturers (`PT\Product\Manufacturers.cs`)
   - Products (`PT\Product\ProductMaintainance.cs`, plus Internal Comments, Components, History and Add Comments popups)
   - Vendors (`PT\Vendor\Vendor.cs`, plus Contact, Employee, Equipment and Email popups)
   - Warehouses (`PT\Warehouse\Warehouse.cs`, plus the View Sub Warehouse and Comments popups)
   - Trucks (`PT\Trucks\Trucks.cs`, plus Comments, History and Truck Maintenance popups)
3. **Delete exists only on Products** ("Delete Product", with an in-use check). No other screen in this batch can delete.
4. **Writes.** The generic screens use client-built dynamic SQL (`InsertUpdateRecords`, GFC:1872). The dedicated forms use stored procedures:
   - `usp_i_u_manufacturer`
   - `usp_i_u_product`
   - `usp_vendor_i_u_vendor_details`
   - `usp_i_u_save_warehouse`
   - `usp_Trucks_Save` + `usp_Trucks_AssignedTo`
   All of them write `last_update_userid` = login user and `last_update_dt` = server `GETDATE()`, and all check `curr_timestamp` on update.
5. **Concurrency surfaces differently per screen:**
   - Generic grid: message 20001.
   - Products and Trucks: 20001.
   - Vendor: the proc text "Vendor record already updated by another User. Please retrieve vendor record again".
   - Manufacturer and Warehouse: `RAISERROR 50010` -> exception -> "Manufacturer save failed" / "Warehouse save failed" (most likely; see Open questions).
6. **Message texts are UNKNOWN.** Ids live in table `app_error_msg` (see report 03). Texts that are returned by procs or hard-coded in C# are quoted exactly below.
7. **Legacy quirks that affect "identical" testing** are listed in section 16.

## 2. Menu, permission and routing

| Menu id | Menu name = operation name (`EV\catalog-operations.csv`) | Parent | Display name | Legacy form (MainForm.cs line) | Portal route (setup.routes.ts) |
|---|---|---|---|---|---|
| 76 | Product Class Codes (op 92) | 82 | Product Class Codes | GMF (1048) | `product-classes` |
| 77 | Product Inventory Type (op 93) | 82 | Inventory Tracking Codes | GMF (1049) | `inventory-tracking-codes` |
| 78 | Product Maintain (op 94; sub-ops InternalComments 194, BundledProduct 195, chkSerialInd 520) | 82 | Products | ProductMaintainance (848, 1723) | `products` (dedicated) |
| 81 | Product Type (op 97) | 82 | Product Types | GMF (1052) | `product-types` |
| 111 | Stocking Status Codes (op 142) | 82 | Stocking Codes | GMF (1058) | `stocking-codes` |
| 62 | Manufacturer (op 78) | 58 | Manufacturers | Manufacturers (841, 1715) | `manufacturers` (dedicated) |
| 72 | Package (op 88) | 58 | Packages | GMF (1021) | `packages` |
| 120 | Vendor (op 159; sub-ops Vendor Employee 171, Vendor Contact 172, VendorEquipment 307) | 151 | Vendors | Vendor (860, 1762) | `vendors` (dedicated) |
| 123 | Vendor Type (op 164) | 151 | Vendor Types | GMF (1064) | `vendor-types` |
| 8 | Bin (op 8) | 152 | Bins | GMF (1066) | `bins` |
| 126 | WareHouse Bin (op 167) | 152 | Warehouse Bin Locations | GMF (1065) | `warehouse-bins` (dedicated) |
| 125 | Warehouse (op 166) | 58 | Warehouses | Warehouse (888) | `warehouses` (dedicated) |
| 116 | Trucks (op 155; sub-op TruckMaintain 369) | 58 | Trucks | Trucks (896) | `trucks` (dedicated) |

- All listed menus have `display_ind = active_ind = Y` (`EV\catalog-menus.csv`). Group nodes 82, 151 and 152 open nothing.
- `GetFormPermission(name)` (BaseForm.cs:2173-2185) counts rows in `MainController.dtChkFieldPerm` where `[Menu Name] = name AND [Oper Name] = name`: `U` if any row has U, else `V` if any has V, else `N`. A menu item with N is disabled (MainForm.cs:690).
- The name passed to `GetFormPermission`:
  - Generic screens: the menu name.
  - Warehouse Bin: `"Warehouse Bin"` (GMF:5189). The operation is spelled `WareHouse Bin`. `DataTable.Compute` is case-insensitive by default, so this probably still matches. Verify at runtime.
  - Manufacturer: `"Manufacturer"`. Products: `"Product Maintain"`. Vendor: `"Vendor"`. Warehouse: `"Warehouse"`. Trucks: `"Trucks"`.
- **View mode (V).** Every control is disabled except the form's `ControlsToEnable` list, given per entity below.

## 3. Generic grid: per-table configuration

Column notation: caption, DB column, type, **R** = required (mandatory colour, checked on Save), **K** = locked on existing rows, max length. The fixed trailing columns (Last Updated By, Last Update Dt `MM/dd/yyyy hh:mm tt`, hidden `curr_timestamp`) are added to every grid (GMF:1445-1452).

New-row checkbox defaults follow GMF:3905-3930: every `ActiveInactive` column is checked ("Y") unless its caption is on the exclusion list (Closed Ind, Employee Order Ind, Vendor Order Ind, Client Order Ind, Maint Ind, Maint Response Ind, ...).

### 3.1 Product Class Codes (table `prod_class`, GMF:5791-5800)
| Caption | Column | Type | R | K | Max |
|---|---|---|---|---|---|
| Product Class Cd | prod_class_cd | text (code) | Y | Y | 3 |
| Product Class Desc | prod_class_desc | text | Y | | 35 |
| Product Skill Level | prod_skill_level | numeric text (digits only, GMF:906) | Y | | 5 |

- Load: `SQL_ALL_PROD_CLASS` (GFC:538) from `v_prod_class`, all rows, `ORDER BY prod_class_cd ASC`.
- No Active column is shown, although `prod_class.active_ind` exists (default `'Y'`). An insert omits it, so the DB default Y applies.
- A Skill Level over 32767 gives **5030** (GMF:6668). The DB type is `smallint NOT NULL`.
- Duplicate: single key (cell 0) -> **5005**.

### 3.2 Inventory Tracking Codes (menu "Product Inventory Type", table `prod_inv_type`, GMF:5744-5752)
| Caption | Column | R | K | Max |
|---|---|---|---|---|
| Product Inventory Type Cd | prod_inv_type_cd | Y | Y | 3 |
| Product Inventory Type Desc | prod_inv_type_desc | Y | | 35 |

- Load: `SQL_ALL_PROD_INVENTORY` (GFC:551), all rows, `ORDER BY prod_inv_type_cd`.
- There is no `active_ind` column in the table.
- The grid caption and window title are "Product Inventory Type" (`str_screenName`), not "Inventory Tracking Codes".

### 3.3 Product Types (table `prod_type`, PK `prod_type_cd + client_owned_ind`, GMF:5708-5729)
| Caption | Column | Type | R | K | Max | New default |
|---|---|---|---|---|---|---|
| Product Type Cd | prod_type_cd | text | Y | Y | 2 | blank |
| Product Type Desc | prod_type_desc | text | Y | | 35 | blank |
| Client Owned Ind | client_owned_ind | checkbox | (shown required) | Y | | **checked Y** |
| Active Ind | active_ind | checkbox | | | | checked Y |
| Employee Order Ind | emp_order_ind | checkbox | | | | unchecked N |
| Vendor Order Ind | vndr_order_ind | checkbox | | | | unchecked N |
| Client Order Ind | client_order_ind | checkbox | | | | unchecked N |
| Maint Response | maint_response_ind | checkbox | | | | **checked Y** (the caption "Maint Response" is not in the exclusion list "Maint Response Ind") |

- Load: `GenericFormSql\Get_ProductTypes.sql` from `prod_type`, all rows, `ORDER BY prod_type_cd`.
- Duplicate: `generic_code` and Client Owned formatted value together (GMF:2896).
- **Update is special** (GMF:1925-1952): the SET list includes every column, the key columns too. The WHERE is `prod_type_cd = ... AND client_owned_ind = <cell 2> AND curr_timestamp = ...` (GMF:2193-2203).

### 3.4 Stocking Codes (menu "Stocking Status Codes", table `stocking_status`, GMF:5567-5578)
| Caption | Column | R | K | Max |
|---|---|---|---|---|
| Stocking Code | stocking_cd | Y | Y | 3 |
| Description | stocking_desc | Y | | 35 |
| Active Ind | active_ind (checkbox, New = Y) | | | |

Load: `SQL_ALL_STOCKING_STATUS` (GFC:663) from `v_stocking_status`, all rows, `ORDER BY stocking_cd`.

### 3.5 Packages (table `package`, GMF:5754-5771)
| Caption | Column | Type | R | K | Max |
|---|---|---|---|---|---|
| Package Cd | package_cd | text | Y | Y | 18 |
| Package Desc | package_desc | text | **N** | | 35 |
| MFG List Price | mfg_list_price | decimal, 11 digits . 2, currency format | Y | | |
| Sale Price | sale_price | decimal, 11 digits . 2, currency format | Y | | |
| Active Ind | active_ind (New = Y) | checkbox | | | |
| Comments | comments | text, **read-only in the grid** | | | 255 |

- Load: `SQL_ALL_PACKAGE` (GFC:506), all rows, `ORDER BY package_cd`. Prices are read as `Convert(varchar, ...)`.
- Price cells: `FormatDecimalValue(11,2)`, `-` removed, and an empty value becomes "0" (GMF:888-904). The DB type is `decimal(13,2) NOT NULL`.
- A **Comments** button is visible for `package` (GMF:234-238). It opens the `Comments` popup ("Edit Comments ", max length 255, mode = form mode), writes back into the current row and enables Save (GMF:4812-4910).

### 3.6 Vendor Types (table `vndr_type`, GMF:5334-5345)
| Caption | Column | R | K | Max |
|---|---|---|---|---|
| Vendor Type Cd | vndr_type_cd | Y | Y | 2 |
| Vendor Type Desc | vndr_type_desc | Y | | 20 |
| Active Ind | active_ind (New = Y) | | | |

Load: `SQL_ALL_VENDOR_TYPE` (GFC:902) from `v_vndr_type`, all rows, `ORDER BY vndr_type_cd`.

### 3.7 Bins (table `bin`, PK `rack + upright + shelf`, GMF:5261-5306)
| Caption | Column | Type | R | K |
|---|---|---|---|---|
| Rack | rack | dropdown (`SELECT distinct rack FROM v_bin ORDER BY rack`, GFC:959) | Y | Y |
| Upright | upright | dropdown, numeric (`distinct upright`, GFC:963) | Y | Y |
| Shelf | shelf | dropdown (`distinct shelf`, GFC:961) | Y | Y |
| Comments | comments | text, editable, normal case (GMF:689) | | max 255 |

- Load: `SQL_ALL_BIN` (GFC:927), `ORDER BY rack`. The query selects `bin.comments` twice. There is no active column.
- **The dropdowns list only values that already exist in `bin`** (`DataGridViewComboBoxColumn`, GenericDataGridView.cs:474-488). A new rack, upright or shelf letter therefore cannot be entered from this screen. UNKNOWN how the first values were seeded.
- Duplicate: cells 0, 1 and 2 together (GMF:2925).
- Update: WHERE rack, upright, shelf (GMF:2219-2231). The Comments button is also visible for `bin`.

### 3.8 Warehouse Bin Locations (menu "WareHouse Bin", table `whse_bin`, PK `whse_id + rack + upright + shelf`, GMF:5187-5259, 6784-6893)

**Header:**
- Warehouse Id: a multi-column combo (Warehouse Name, Address, City, State, Zip Code, Warehouse Id), read-only text, from `GetActiveWarehouses` = `v_warehouse WHERE active_ind='Y' AND emp_id IS NULL AND parent_whse_id IS NULL` (WarehouseComponent.cs:31-45).
- Rack: a drop-down list of distinct racks.
- **Retrieve** button:
  - Empty Warehouse -> message **111** {"Warehouse Id"}.
  - Empty Rack -> **111** {"Rack"}.
  - No rows -> **1042**.
- Changing the warehouse or rack after a retrieve clears the grid (GMF:262-300).

**Grid** (loaded by `SQL_ALL_WAREHOUSE_BIN`, `WHERE whse_id = #1 AND rack = '#2' ORDER BY whse_id`, GFC:885):

| Caption | Column | Type | R | K |
|---|---|---|---|---|
| Warehouse Id | whse_id | multi-column combo (active parent warehouses) | Y on first open, N after Retrieve (GMF:6830) | Y |
| Rack | rack | dropdown | Y | Y |
| Upright | upright | dropdown | Y | Y |
| Shelf | shelf | dropdown | Y | Y |
| Comments | comments | text, normal case | | max 255 |
| Active Ind | active_ind | checkbox (New = Y) | | |

- The screen opens with an empty grid.
- In V mode, the header combos and Retrieve stay enabled (GMF:5254-5257).
- **Insert duplicate check is server-side**: `SELECT COUNT(*) FROM whse_bin WHERE whse_id, rack, upright, shelf` (GFC:1932-1941). If the count is 1 or more -> -3 -> message **5005**, then the grid is re-retrieved (GMF:2597-2601). The client-side 4-key check also runs (GMF:2914).
- Update: the SET list includes every column. The WHERE is the 4 keys + `curr_timestamp` (GMF:2232-2247).
- After Save, the header is set to the saved row's warehouse and rack, and the grid is retrieved again (GMF:2606-2619).
- There is no Comments button (the `btnComments` visibility list omits `whse_bin`).

## 4. Manufacturers (`PT\Product\Manufacturers.cs`, designer `Manufacturers.designer.cs`; `BT\ManufacturerComponent.cs`)

**Permission.** `GetFormPermission("Manufacturer")` (line 63).
- `ControlsToEnable` = Close, Reset, Search, Print. `ControlsToDisableAlways` = Last Updated By/Date.
- V mode: New is disabled (ResetManufacturer, lines 516-519). Address fields turn grey (lines 742-748).
- Field-level permissions are applied with an **empty form name** (`strFormName` is never set, line 79). UNKNOWN effect.

**Search by** (designer 386-389): "Manuf Id" (textbox), "Manuf Short Name" (dropdown), "Manuf Name" (dropdown).
- Manuf Id: digits only, right aligned, max length 10 (line 85).
  - Non-Int32 -> **8021** {"Manufacturer Id"}.
  - Not found -> **505**, then reset.
- Name searches start after 2 letters (`NumberofLetters = 2`, line 161). The SQL is `v_manufacturer WHERE <field> LIKE '<text>%'`, with no active filter, `ORDER BY` short name or name (ManufacturerComponent.cs:100-121).
  - Combo columns: Manufacturer Short Name / Manufacturer Name / Manufacturer ID.
  - No match -> **504** {"Manuf Short Name"} or {"Manuf Name"}.
- Detail load: `v_manufacturer WHERE manuf_id = #1` (lines 33-52).

**Fields** (designer):
| Caption | Control | Required | Max | Notes |
|---|---|---|---|---|
| Manuf Long Name: | text, UPPER | Y | 35 | |
| Manuf Short Name: | text, UPPER | Y | 8 | |
| Manuf Address 1: / 2: | text, UPPER | N | 100 | |
| City, State, Zip, Country: | AddressControl | Zip and Country required | | Country defaults "US" (line 543). The zip mask and phone mask come from the country. |
| Manuf Phone Number: | masked text | Y | mask | Disabled until the country is loaded |
| Manuf Extention: | numeric text | N | 10 | |
| GL Manuf Code: | numeric text | Y | 2 | Must be exactly 2 characters, else message **5** {"Two Characters GL Manufacturer Code"} (line 619) |
| Active | checkbox | | | Default checked (New and Reset) |
| Last Updated By: / Last Updated Date: | read-only | | | Date as `MM/dd/yyyy hh:mm tt` |

**Validation on Save** (`ValidateBeforeSaving`, lines 595-628), in order:
1. `CheckRequiredFields`: Long Name, Short Name, Zip, Phone, GL Code. The message id is inside CommonUtility: UNKNOWN, probably 10.
2. `CheckZipCode`.
3. Zip mask incomplete -> **8032** {mask}.
4. Phone mask incomplete -> **827** {mask}.
5. GL code length is not 2 -> **5**.

There is no duplicate check on name or short name (UNKNOWN whether the DB has a unique index; none in `unique-constraints.csv`).

**Save** calls `usp_i_u_manufacturer` (17 params; ManufacturerComponent.cs:147-208). Values are trimmed, and empty strings become NULL.
- Insert (`@isAdd='Y'`) or update (`'N'`, which first checks `manuf_id + curr_timestamp`, else `RAISERROR(50010)`).
- Writes `last_update_userid` and `last_update_dt = getdate()`.
- Output `@sp_Message = 'Manufacturer Record Saved.:<id>'`. The UI shows "Manufacturer Record Saved." as an information box and reloads the record.
- On exception the component returns "Manufacturer save failed", which is shown as the message.

**Buttons:**
- **New**: if Save is enabled, **10004** {"manufacturer"} Yes/No/Cancel. Yes validates and saves first.
- **Reset**: **10003** Yes/No/Cancel if dirty.
- **Close**: **10001** Yes/No/Cancel if dirty. Yes validates and saves, and cancels the close if validation fails.
- **Print**: screen print.
- **Help picture**: opens instructions.
- **No Delete.**

## 5. Products (`PT\Product\ProductMaintainance.cs`; `BT\ProductMaintainComponent.cs`)

**Permission.** `GetFormPermission("Product Maintain")`.
- `ControlsToEnable` = Search group, Reset, Print, Close, Components, Internal Comments, Add Comments, Product History (line 127).
- `ControlsToDisableAlways` = Comments text, Last Updated, Last Updated Dt, Commission Base, Last Cost, Entered Dt, Entered By.
- In V mode the Stocking combo is read-only (line 1504), and Delete and New are disabled.

**Search by** (lines 133-138):
- **Product ID** (dropdown):
  - Fewer than 2 characters -> **3039**.
  - Uses `usp_select_product_ticket(@ProductId, 'ProdId')`: `product_id LIKE '<x>%'` (`[ _ %` escaped; `?` acts as a wildcard), all active and inactive, `ORDER BY product_id`.
  - Combo columns: Product ID, Product Desc, Manuf Name, Serial Ind, Bundled Ind.
  - No match -> **3039** and reset.
- **Product Desc** (dropdown):
  - Fewer than 3 characters -> **2027**.
  - `product_desc LIKE '<x>%'`.
  - No match -> **2027**.
- **Product Class Cd**: a dropdown of all `prod_class` rows. It opens the `ProductClassCode` popup titled "Product Class Code: <cd>", listing products from `usp_get_ProductMaintain(cd,'ProdClsCD')`. None -> **2038**.
- **Contained Phrase**: a textbox (max 10). On leave it opens the popup "Contained Phrase: <text>", listing products whose id or desc contains the text. None -> **2039**.
- When the same product id exists under more than one manufacturer, a "Manufacturer:" drop-down (short names) appears so the user can pick one (CheckManufacturer, lines 1553-1584).
- Detail: `STR_GETPRODMAINTAIN_DETAILS_SQL` (component lines 96-130), from `product JOIN manufacturer`, by id + manuf_id.

**Fields** (designer + code):
| Caption | Control | Required | Max / rule | Default on New | Source |
|---|---|---|---|---|---|
| Product ID: | text, UPPER (shown on New only) | Y | 36, at least 2 characters | blank | |
| Product Desc: | text, UPPER | Y | 80, at least 2 characters on insert. Special characters are removed (StandardFields) | blank | |
| Manufacturer: | multi-column combo (Manuf Name, Manuf Id, Manuf Short Name) | Y | locked after load | blank | `v_manufacturer WHERE active_ind='Y' ORDER BY manuf_name` |
| Product Class Cd: | multi-column combo (Code, Description) | N | | blank | `v_prod_class`, no active filter, no ORDER BY |
| Inventory Tracking: | drop-down list | Y | | none | `v_prod_inv_type`, all, no ORDER BY |
| Stocking Code: | drop-down list (typing blocked) | Y | | none | `v_stocking_status WHERE active_ind='Y'` |
| Tax Code: | multi-column combo (Tax Code, Accounting Code, Tax Code Desc) | Y | | blank | `LaborComponent.GetTaxType()` (SQL not traced: UNKNOWN) |
| Maintenance Tax Code: | same combo | Y on insert only (missing from the update required list, line 1029) | | the row with Accounting Code `SM020200` | same |
| Manufacturer List Price: | currency text | Y | max 13; at most 7 digits before the decimal, else **2037**; a negative value gives **20517** and the old value is restored | blank | |
| Last Cost: | currency, read-only | | | $0.00 | not changed by an update |
| Commission Base Amt: | hidden | | | .00 | |
| Comments: | read-only text | | 255 | blank | edited via "Add Comments" (PopupComments "Product Maintenance Comments", 255 max) |
| Active | checkbox | | | checked | |
| Serial Ind | checkbox | | | **checked** | see the rule below |
| Countable Ind | checkbox | | | unchecked | |
| Bundled Product | checkbox | | | unchecked | enables Components |
| ARS Consumable Ind | checkbox | | | checked | |
| Entered By: / Entered Dt: | read-only | | | user / server time | |
| Last Updated By: / Last Update Dt: | read-only, hidden on New | | | | |

**Serial Ind change** on an existing product (lines 2051-2097):
- Ignored in V mode, or unless sub-permission `chkSerialInd` = U.
- Blocked with **20516** (the box reverts) if `usp_check_product` finds rows in `emp_rma_seg`, `prod_vndr`, `prod_whse` or open (`status_cd NOT IN ('C','X')`) `order_prod_seg_ser`.

**Save** (lines 981-1093):
- Update path: required = Desc, Manufacturer, List Price, Stocking, Inventory, Tax Code, Maint Tax Code.
- Insert path: Product ID first (**10** {"Product ID"}), then the required list without Maint Tax Code. Then the 2-character check, an information box built from message 10 {"Product ID or Desc"} + `" should not be less than 2 char"`, then the 7-digit price rule.
- Proc `usp_i_u_product` (23 params, component lines 461-514):
  - `@Indicator`: I = insert, U = update.
  - `web_tech_order_ind = 'N'` and `tech_order_qty = 0` are fixed values.
  - Insert results: 1 -> **2030** and the record reloads. 2 (id + manufacturer already exists) -> **11**. The insert sets `entered_by`, `entered_dt`, `last_update_userid` and `last_update_dt`.
  - Update: a `curr_timestamp` mismatch gives `RAISERROR 50010`. The component catches `SqlException` and returns -1. The UI shows **20001** only if the exception reaches it containing "ConcurrencyError"; otherwise nothing is shown (UNKNOWN, see section 17).
  - On update, if any of bundled, inventory type, countable, active, list price, serial, tax code, maint tax code or ARS consumable changed, a `prod_chg` audit row is inserted with old and new values.

**Delete Product** (lines 1719-1767):
1. Bundled component parts exist -> **2036**.
2. Any count from `usp_check_product` -> **2036**.
3. Otherwise confirm **2047** (Yes/No), then `DELETE product WHERE product_id AND manuf_id`. Success -> **2034** and reset; 0 rows -> **2036**.

**Popups:**
- **Internal Comments** (`ProductComments.cs`): requires sub-permission `InternalComments` (N -> **8016**).
  - Grid: Memo Code (comment types `PROD-PCK` and `PROD-STA` with `program_ind='p'`), Comment Date, Last Updated By, Last Update Dt, Comment (edit max 500).
  - **Add Comment** adds one row at a time (Comment Date and Last Updated set). Existing rows are read-only.
  - **Delete Comment** asks **914** {"delete"}.
  - **Save** validates: Memo Code empty -> **2032**, Comment empty -> **17**. It runs `usp_i_product_comments` (I/D) as one batch. Success -> **20513**; failure -> **20518** {"Product Comment"}.
  - **Close**: **10001** if dirty.
  - Table `prod_int_comments`, PK `product_id + manuf_id + comment_dt`.
- **Components**: requires sub-permission `BundledProduct`. Before opening, messages **20512** (product in prod_site/whse/vndr) and **20511** (product in an assembly). The `BundledProduct` form itself was not analysed: UNKNOWN.
- **Product History**: a read-only grid from `prod_chg` (component lines 161-187).
- **New** asks **20514**, **Reset** asks **10003** and **Close** asks **10001** (Yes/No/Cancel) when Save is enabled.

## 6. Vendors (`PT\Vendor\Vendor.cs`; `BT\VendorComponent.cs`)

**Permission.** `GetFormPermission("Vendor")`.
- `ControlsToEnable` = Search, Close, Reset. `ControlsToDisableAlways` = Last User, Last Update Date, Entered Date, Order Email, Email.
- In V mode, Vendor Equipment, Vendor Employee and Vendor Contact stay enabled (lines 527-531), and New is disabled.

**Search by** (designer 702-706):
- Vendor ID (textbox, digits only, max 8, no spaces). Invalid -> **815**.
- Vendor Name (dropdown, `v_vendor WHERE vndr_name LIKE`, ORDER BY name, all). No match -> **836**.
- Employee ID. Invalid -> **814**.
- Employee Last Name (vendor employees). No match -> **821**.
- Detail: `STR_VNDRDETAIL_SQL` (component line 234).

**Fields:**
| Caption | Control | Required | Max / rule | Source / default |
|---|---|---|---|---|
| Vendor Name: | text, UPPER | Y | 30 | |
| Vendor Type: | drop-down list | Y | | `vndr_type WHERE active_ind='Y'` (no ORDER BY) |
| Terms: | multi-column combo (Code, Description) | Y | | `terms_of_billing WHERE active_ind='Y'` |
| Address 1: / 2: | text, UPPER | N | 100 | |
| City,State,Zip,Country: | AddressControl | Zip required | | Country "US" |
| Phone: | masked | Y | country mask | |
| Accounting Code: | text, UPPER | N | 8 | |
| Customer ID: | text, UPPER | N | 30 (the proc allows 50) | |
| Email / Order Email | read-only text, set by the **Email** / **PO Email** buttons | N | 200, comma-separated, each address validated, else **826** {"Email"} / {"Order Email"} | |
| Web Address: | text | N | 50 | |
| Federal Tax ID: | masked `##-#######` | N | | |
| Entered Date: | read-only | | | server time on New |
| Active | checkbox | | | checked |
| Last Update By: / Last Update Date: | read-only | | | |

- Vendor type rules (lines 1261-1350):
  - Type `P` hides **Vendor Employee**.
  - Changing an existing vendor to `P` while it has employees -> **816** and the change reverts.

**Save:** required fields, then `CheckZipCode`, emails, zip mask (**8032**) and phone mask (**827**).
- Proc `usp_vendor_i_u_vendor_details` (24 params; empty values become NULL inside the proc).
- Success text `'Vendor record saved.:<id>'`, shown as "Vendor record saved." (info), then the record reloads.
- Stale timestamp: proc text `'Vendor record already updated by another User. Please retrieve vendor record again'`, shown as info, and the transaction is rolled back.
- Failure: "Vendor Save Failed".
- Columns written: vndr_name, addresses, city, state, zip, `vndr_country`, phone, ext, active_ind, terms_cd, `entered_dt` (= Entered Date), vndr_email, `vndr_ord_email`, acctng_vndr_cd, `vndr_type_cd`, vndr_cust_id, vndr_web_addr, fed_tax_id, last_update_userid, last_update_dt.

**Buttons:**
- **New**: **10004** {"Vendor"} when dirty.
- **Reset**: **10003** {"Vendor"}.
- **Close**: **10001** {"Vendor"}.
- **Vendor Contact**, **Vendor Employee**, **Vendor Equipment**: sub-permissions; N -> **8016**. These popups are not documented in this batch (UNKNOWN).
- **No Delete.**

## 7. Warehouses (`PT\Warehouse\Warehouse.cs`, `SubWarehouse.cs`; `BT\WarehouseComponent.cs`)

**Permission.** `GetFormPermission("Warehouse")`.
- `ControlsToEnable` = Close, View Sub Warehouse, Print, Reset, Search, Comments.
- In V mode the Comments popup is view-only. New is disabled in V (lines 1503-1508).

**Search by** (lines 393-403):
- Warehouse Description (dropdown, `v_warehouse WHERE whse_desc LIKE '<x>%' ORDER BY whse_desc`, all). No match -> **509**.
- Warehouse ID (textbox, max 5). Invalid -> **510**.
- Employee Last Name. No match -> **503**.
- Employee ID. Invalid -> **814**.
- Type-ahead starts after 3 letters.

**Fields:**
| Caption | Control | Required | Max | Source / default |
|---|---|---|---|---|
| Warehouse ID: | read-only | | | identity |
| Warehouse Description: | text, UPPER | Y | 65 | |
| Warehouse Location: | text, UPPER | Y | 30 | |
| Address1: / Address2: | text, UPPER | N | 100 | |
| City, State, Zip, Country: | AddressControl | Zip required (**10** {zip tag}); mask incomplete -> **8032**; city " --SELECT CITY-- " -> **828** | | |
| Phone Number: | masked | Y | country mask, else **827** {mask} | |
| Employee: | multi-column combo (Employee ID, Employee Name, Employee Type) | Y only when Depot is checked (**525**) | | all employees with a type + "NONE" (`GetWarehouseEmployee`); Depot -> TECH only; default NONE |
| Parent Warehouse: | multi-column combo (WhseID, Warehouse, Address, City, State, Zip) | required when a non-TECH employee is chosen (**522**) | | `v_warehouse WHERE active_ind='Y' AND emp_id IS NULL AND parent_whse_id IS NULL` + "NONE", ORDER BY whse_id; default NONE |
| Test Room Indicator | checkbox | | | unchecked; only when a parent is chosen |
| Depot Indicator | checkbox | | | unchecked; only with a TECH or NONE employee and parent NONE |
| Active | checkbox | | | checked |
| Comments | read-only rich text; **Comments** button -> PopupComments "Warehouse Comments", "Warehouse Comments - 500 characters max" | | 500 | |
| Last Updated By: / Last Updated Date: | read-only | | | |

**Validation** (`ValidateBeforeSave`, lines 1573-1693), in order:
1. Required fields.
2. Employee already assigned to another non-depot warehouse -> **20005** {emp, whse}.
3. Test Room with a parent that already has a test room -> **521**.
4. Test Room with no parent -> **522**.
5. Parent required but NONE -> **522**.
6. Depot with no employee -> **525**.
7. Phone -> **827**.
8. Zip blank -> **10**; zip mask -> **8032**; city -> **828**.
9. Depot and Test Room both checked -> **507**.
10. New with parent NONE and employee NONE -> **511** Yes/No ("this will be a parent warehouse"); No cancels.

**Save:** proc `usp_i_u_save_warehouse` (20 params).
- `@whse_id = 0` -> insert. Employee 0 and parent 0 become NULL. Empty address parts and comments become NULL.
- Update checks `curr_timestamp`; a mismatch gives `RAISERROR 50010` -> the component returns "Warehouse save failed", shown in a MessageBox titled "Information".
- Success (`'RECORD SAVED SUCCESSFULLY.:<id>'` or `'RECORD UPDATED SUCCESSFULLY.:<id>'`) -> message **524**, then the record reloads.

**View Sub Warehouse** (lines 1291-1335, `SubWarehouse.cs`):
- Enabled only when the loaded warehouse has parent 0 and employee 0 (lines 838-845, the last rule applied).
- Query: `v_warehouse WHERE emp_id IS NULL AND parent_whse_id = <id>`, active and inactive, no ORDER BY.
- Grid (read-only): Sub Warehouse ID, Sub Warehouse Description, Test Room Indicator (checkbox), Phone Number (masked). One button: **Close**.

**Buttons:** **Reset** asks **10003** and **Close** asks **10001**. **No Delete.**

## 8. Trucks (`PT\Trucks\Trucks.cs`; `BT\TruckComponent.cs`)

**Permission.** `GetFormPermission("Trucks")`.
- `ControlsToEnable` = Search, Truck Maintenance, Enter, Close, Reset, Print, History.
- In V mode both detail groups are disabled and Comments opens view-only (lines 400-407).

**Search by** (lines 506-510):
- Employee ID. Invalid -> **527**.
- Employee Last Name. No match -> **531**.
- Assigned Truck Num. Invalid -> **560** or **526**.
- VIN (LIKE prefix). No match -> **542**.

**Fields:**
| Caption | Control | Required | Max / rule |
|---|---|---|---|
| Truck ID: | read-only | | identity |
| Assigned Truck Num: | numeric | Y (**532**) | 5 digits, 0..32767 (**562**); on New must not exist (**547** {num}) |
| VIN: | text, UPPER | Y (**533**) | 30 |
| Make: / Model: | text, UPPER | N | 25 / 25 |
| Year: | numeric | N | 4; no more than current year + 2 (**561** {"Year"}) |
| Lic Plate: | text, UPPER | N | 8 |
| Cap Num: | numeric | N | 5, 0..32767 (**563**) |
| Registration: | text, UPPER | N | 20 |
| Reg Exp Date: | date picker | N | |
| Key Num: | text, UPPER | N | 10 (**564**) |
| Mileage: | numeric | Y (**534**) | 10, 0..2147483647 (**565**) |
| Condition: | text, UPPER | N | 10 |
| WEX Card Num: | text, UPPER | N | 20 |
| AC Indicator | checkbox (`chkYes`) | | default checked |
| Active | checkbox | | default checked |
| GPS Enabled? | checkbox | | default unchecked |
| Comments | read-only; **Comments** button -> PopupComments "Trucks Comments", "Trucks Comments - 255 characters max" | N | 255 |
| Assigned To: / ID: | employee multi-column combo (active employees, ORDER BY last, first, id) / read-only emp id | N | taking a truck from another employee asks **20003** {truck num, name} Yes/No |
| Unassign Employee | checkbox | | disables Assigned To |
| Last Updated By: / Last Updated Date: | read-only | | |

**Save** (`SaveTruckDetails`, lines 1641-1940):
1. `usp_Trucks_Save` (`@Mode` A/U):
   - **`0` and empty values are stored as NULL**, including year, cap_num, **mileage 0**, and assigned_truck_num 0.
   - A stale timestamp returns 'UPDATED BY ANOTHER USER' -> **20001**.
2. Then `usp_Trucks_AssignedTo` in the same transaction:
   - Clears `employee.truck_id` for this truck, then sets it on the new employee.
   - Inserts `truck_chg` if the employee changed.
   - Maintains `employee.gps_source_cd` ('V' for a TECH employee on a GPS truck, 'N' for the previous employee).
3. Results: success -> **538**; other failure -> **540**.

**Buttons:**
- **New**: **10005** when dirty.
- **Reset**: **10003**.
- **Close**: **10001**.
- **History**: `truck_chg` grid.
- **Truck Maintenance**: sub-permission `TruckMaintain` (N -> **8016**). Requires a saved truck (**544**). Not analysed: UNKNOWN.
- **Print**.
- **No Delete.**

## 9-15. (Entity sections end at section 8. Section numbers kept for references in earlier drafts.)

## 16. Cross-entity behaviour and legacy quirks to reproduce or decide on

- **Common UI**:
  - The Save button is a "dirty" button: enabled only after a change.
  - Reset, Close and New ask Yes/No/Cancel (10003, 10001, 10004 or 10005 / 20514) when Save is enabled. Yes saves first and stops if validation fails.
  - Dates display as `MM/dd/yyyy hh:mm tt`. Last Updated By shows `id - Last, First`.
  - Text boxes are upper-cased.
- **Active handling.** Every list or search shows inactive rows too. Only dropdowns filter `active_ind='Y'`:
  - manufacturers in Products
  - stocking codes
  - vendor types, terms
  - parent warehouses
  - truck employees
  Product Class and Inventory Type dropdowns have no active filter.
- **No hard deletes** except Products. The in-use check is `usp_check_product`, which looks at emp_rma_seg, prod_vndr, prod_whse and open order_prod_seg_ser.
- **Quirks** (decide whether to reproduce):
  1. Product Types: New defaults Client Owned = Y and Maint Response = Y (the latter is a caption mismatch in GMF:3923).
  2. Bins: new rack, upright or shelf values cannot be entered (the dropdowns come from existing rows).
  3. Product Classes: no Active column, although the DB has one.
  4. Products update: Maintenance Tax Code is not required; a stale-row error may show nothing.
  5. Trucks: mileage 0 and other zero numbers are saved as NULL.
  6. Manufacturer: field-level permissions are applied with an empty form name.
  7. Warehouse Bin: the permission name differs in case from the operation name.
  8. Package Desc is optional while every other generic description is required.

## 17. Open questions (UNKNOWN)

1. Message texts and icons for every id above. They need a read-only `SELECT` on `app_error_msg` or screenshots.
2. Whether `ExceptionComponent.LogExceptionAndPropogate` re-throws. This decides what Products, Manufacturer and Warehouse show on a concurrency error (`usp_handle_exception` behaviour).
3. The SQL behind `LaborComponent.GetTaxType()` (Products tax code lists) and `EmployeeComponent.GetWarehouseEmployee()`.
4. The popups not covered: BundledProduct (Components), Truck Maintenance, Vendor Contact, Vendor Employee, Vendor Equipment, Vendor Email / PO Email, and the ProductClassCode result list columns.
5. The exact message id used by `CommonUtility.CheckRequiredFields` and `CheckZipCode` (probably 10 / 8032).
6. How the Federal Tax ID mask value is sent (with or without the dash) to `fed_tax_id char(9)`.
7. Whether `prod_class.active_ind` or `bin` seeding is maintained anywhere else.

## 18. Recommendations (nothing implemented)

- Build Manufacturers, Products, Vendors, Warehouses (+ Sub Warehouse popup + Comments popup), Warehouse Bins and Trucks as dedicated component sets. Routes for all of them already exist in `setup.routes.ts`.
- Keep the seven generic tables on their existing screen components, but match the column rules in section 3 (keys locked on edit, defaults, required flags, max lengths, the Package Comments popup).
- For parity tests, assert per entity:
  - the list SQL order
  - defaults on New
  - each validation message id, in the order given
  - the stored values for edge cases (Truck zeros -> NULL, Product Type defaults, the Warehouse parent/depot/test-room rules)
  - `last_update_userid` / `last_update_dt`, and the `curr_timestamp` rejection
- Resolve the open questions (especially message texts and concurrency behaviour) before declaring the tests "identical".
