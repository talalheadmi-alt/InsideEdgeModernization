# Abbreviation Map and Allow-List

Output of task 1.1. This file drives every rename in task 4 and the naming guard in task 1.2. No code has been renamed yet.

## Scan scope

- C#: 820 `*.cs` files under `src/**`, excluding `bin`, `obj`, `logs`. Type, member, parameter and local names, plus file base names. Comments and string literals were stripped before tokenizing.
- Portal: 304 `*.ts` / `*.html` files under `ui/portal/src/**`. Identifiers plus quoted camelCase field names (for example `record['activeInd']`).
- Not scanned: `backup/`, `tests/`, generated folders. `Persistence/Migrations/**` was scanned but is only touched for C# property references (task 4.2).
- Tokenizing: PascalCase / camelCase / snake_case split; a token is matched case-insensitively and only as a whole token (`Desc` matches `WhseDesc`, not `Description`).

Spelling: the target word is `Warehouse`. `Wharehouse` is not used anywhere.

## 1. Token map (abbreviation → full word)

Apply token by token, keeping the surrounding tokens. Rows marked *per property* are resolved in section 2.

| Token | Full word | Found in (examples) |
|---|---|---|
| `Whse` | `Warehouse` | `WhseBin`, `WhseId`, `WhseDesc`, `WhseAddr1`, `ParentWhseId`, `whseId` (portal) |
| `Vndr` | `Vendor` | `VndrType`, `VndrTypeCd`, `VndrOrderInd`, `VndrPoAcctngCd` |
| `Emp` | `Employee` | `EmpType`, `EmpTitle`, `EmpSkillSet`, `EmpPhoneType`, `EmpId`, `EmpName`, `EmpInd`, `OutputScheduledEmp` |
| `Prod` | `Product` | `ProdClass`, `ProdType`, `ProdInvType`, `ProdMktValFactor`, `ProdInd`, `TaxableProdInd`, `ProdSkillLevel` |
| `Desc` | `Description` | `*Desc` properties (about 50), `ParentWhseDesc`, `CiTypeDesc`. Exception: see allow-list (`desc` = descending) |
| `Cd` | `Code` | `*Cd` properties (about 60), `CarrierPicCd`, `ReasonCdType`, `TaxCdType`, `countryCd` (portal fixtures) |
| `Num` | `Number` | `LineNumOption`, `WhsePhoneNum`, `CarrierPhoneNum`, `LineItemNum`, `PayrollNum`, `VersionNum`, `LatLongLineNum` |
| `Ind` | `Indicator` | `ActiveInd` and about 55 other `*Ind` flags |
| `Addr` | `Address` | `WhseAddr1/2`, `CarrierAddr1/2`, `OfficeAddr1/2`, `CarrierWebAddr`, `TextMsgAddr` |
| `Acctng` | `Accounting` | `VndrPoAcctngCd` |
| `Acct` | `Account` | `ClientAcctType`, `AcctTypeCd`, `AcctTypeDesc`, `GlAcctTypeCd` |
| `Adj` | `Adjustment` | `UnitCostAdj`, `UnitCostAdjCd`, `UnitCostAdjDesc` |
| `Amt` | `Amount` | `CompAmt` |
| `Apptmt` | `Appointment` | `ConfirmedApptmt`, `ConfirmedApptmtInd`, `ConfirmedApptmtDesc` |
| `Attn` | `Attention` | `RemitAttn` |
| `Bus` | `Business` | `ClientBusType`, `BusTypeCd`, `BusTypeDesc` |
| `Comp` | `Compensation` | `CompCd`, `CompDesc`, `CompAmt` (entity `Compensation`, table `compensation`) |
| `Coord` | `Coordination` | `CoordInd` (`service_type.coord_ind`) |
| `Corp` | `Corporate` | `CorpCreditCards` (caption "Corporate Credit Cards") |
| `Def` | `Default` | `DefOrderLaborTypeCd` |
| `Dept` | `Department` | `DeptId`, `DeptDesc`, `GlDeptCd`, `deptId` |
| `Dt` | `Date` or `DateTime` | *per property*, section 2.1 |
| `Equip` | `Equipment` | `EquipMounting`, `EquipMountingCd`, `EquipMountingDesc` (caption "Equipment Mounting") |
| `Ext` | `Extension` | `CarrierPhoneExt` |
| `Freq` | `Frequency` | `ClientBillingFreq`, `BillingFreq`, `BillingFreqDesc`, `RptFreq` |
| `Hrs` | `Hours` | `CoverageHrs` |
| `Impl` | `Implementation` | `ImplInd`, `RemoteImplInd` |
| `Inv` | `Inventory` | `ProdInvType`, `CcRptClientInvLevels` (caption "Client Inventory Levels") |
| `Lat` / `Long` | `Latitude` / `Longitude` | `LatLongInd`, `LatLongLineNum`, `Zone*LatLongLineNum` |
| `Gt` / `Le` | `GreaterThan` / `LessOrEqual` | `ZoneGtLatLongLineNum`, `ZoneLeLatLongLineNum` |
| `Len` | `Length` | `PhoneLen` |
| `Maint` | `Maintenance` | `MaintInd`, `MaintResponseInd`, `TaxableMaintInd` |
| `Mfg` / `Mfr` | `Manufacturer` | `MfgListPrice` (`Mfr` not found) |
| `Mkt` | `Market` | `ProdMktValFactor` (caption "Product Market Value Factor") |
| `Mo` | `Month` | `BillingMo`, `PeriodMo` |
| `Msg` | `Message` | `TextMsgAddr` |
| `Pct` | `Percent` | `DiscountPct`, `MarkupPct` |
| `Pw` | `Password` | `ChangedPw`, `ForgotPw` (`LegacyLoginActivity`), Dapper row `web_pw`, `temp_pw`. Not the stored-procedure parameters, see 5a |
| `Temp` | `Temporary` | Dapper row `temp_pw`, `temp_pw_expire_dt` |
| `Reg` | `Registration` | `OfficeTaxReg` |
| `Rep` | `Representative` | `ServiceRepPhone` |
| `Req` | `Required` or `Requirement` | *per property*, section 2.2 |
| `Rpt` | `Report` | `CcRpt*`, `RptFreq`, `RptFormat`, `DailyRpt` |
| `Sched` | `Schedule` | `SchedActivityType` (table `sched_activity_type`) |
| `Tkt` | `Ticket` | `TktTypeInd`, `InternalTktInd`, `ClientPortalUpdateTkt` |
| `Uid` | `UserId` | `ClientUid` (`reason_cd.client_uid`, `varchar(28)`); matches the existing label "User ID" in `SetupLabels` |
| `Remit` | `Remittance` | `RemitName`, `RemitAddress1/2`, `RemitCity`, `RemitState`, `RemitZip`, `RemitFax`, `RemitAttn`; matches `SetupLabels` |
| `Cover` | `Coverage` | `ContractCoverCd`; matches `SetupLabels` |
| `Dev` | `Developer` | `DevComments`; matches `SetupLabels` |
| `Val` | `Value` | `ProdMktValFactor` |
| `Yr` | `Year` | `PeriodYr` |
| `Qty` | `Quantity` | not found today; kept for the guard |

Tokens that were checked and are already full words (no change): `Bin`, `Rack`, `Shelf`, `Sub`, `Info`, `Spare`, `Pay`, `Sale`, `Markup`, `Tech` (only in `TechEmployeeType`, `WarehouseDepotEmployeeNotTech`; keep, it is the legacy employee-type wording).

The map agrees with the label dictionary that already exists in `src/Acuative.InsideEdge.Application/Setup/Metadata/SetupLabels.cs` (`Abbreviations`, lines 18-75), which the team uses to turn legacy names into captions. Where that dictionary expands a token (for example `Uid` → "User ID", `Coord` → "Coordination", `Remit` → "Remittance"), this map uses the same word.

## 2. Per-property resolutions

### 2.1 `Dt`

Rule: a column that stores a calendar day (`smalldatetime` used as a date key or business date) becomes `Date`. A column that stores an event timestamp (`datetime`, time of day is significant) becomes `DateTime`.

| Current | Column (type) | New name |
|---|---|---|
| `LastUpdateDt` (`IAuditableEntity`, `SetupEntity`, every Setup DTO, `LegacyEmployeePhone`) | `last_update_dt` (`datetime`) | `LastUpdateDateTime` |
| `LastLoginDt` (`LegacyLoginActivity`) | `last_login_dt` (`datetime`) | `LastLoginDateTime` |
| `HolidayDt` (`Holiday`, key) | `holiday_dt` (`smalldatetime`) | `HolidayDate` |
| `StartDt`, `EndDt` (`PayrollSchedule` key, `Period`) | `start_dt`, `end_dt` (`smalldatetime`) | `StartDate`, `EndDate` |
| `PayDt` (`PayrollSchedule`) | `pay_dt` (`smalldatetime`) | `PayDate` |
| `VersionDt` (`AppVersion`, `CreateAppVersionRequest`) | `version_dt` (`smalldatetime`) | `VersionDate` |
| `pw_expire_dt`, `temp_pw_expire_dt` (`EmployeePasswordRow`) | `employee.pw_expire_dt`, `temp_pw_expire_dt` | `PasswordExpireDate`, `TemporaryPasswordExpireDate` (expiry is compared by day in the legacy rules) |
| Portal fixtures `effectiveDt`, `createdDt` (`setup-keys.spec.ts` and other specs) | none (test data) | `effectiveDate`, `createdDate` |

Portal: `lastUpdateDt` → `lastUpdateDateTime`. `lastUpdateUserId` contains no map token and stays.

### 2.2 `Req`

| Current | Column | Meaning | New name |
|---|---|---|---|
| `CountryShippingReq` (entity and all artifacts) | table `country_shipping_req` | caption "Country Shipping Requirement" | `CountryShippingRequirement` (so `CreateCountryShippingRequirementRequest`, `ICountryShippingRequirementService`, ...) |
| `ShippingReqId` | `shipping_req_id` | requirement key | `ShippingRequirementId` |
| `ReqInd` (`CountryShippingReq`) | `req_ind` | the requirement is mandatory | `RequiredIndicator` |
| `StateReqInd` (`Country`, `WarehouseCountryOption`, portal `stateReqInd`) | `state_req_ind` | state is required | `StateRequiredIndicator` |
| `ZoneReqInd`, `DispatchZoneReqInd` (`EmpType`) | `zone_req_ind`, `dispatch_zone_req_ind` | zone is required | `ZoneRequiredIndicator`, `DispatchZoneRequiredIndicator` |
| `CommentsReqInd` (`ReasonCode`) | `comments_req_ind` | comments are required | `CommentsRequiredIndicator` |
| `CommentsReq` (`SchedActivityType`, `bool`) | `comments_req` (`bit`) | comments are required | `CommentsRequired` |

`Req` never means "Request" in the current code. The existing `*Request` suffix on request models is already spelled out.

### 2.3 `Cd`

`Cd` always means `Code`. Tables named `*_cd` (for example `reason_cd`, `carrier_pic_cd`) keep their table name.

| Current | New name | Note |
|---|---|---|
| `CarrierPicCd` (entity and artifacts, `LegacyMenus.CarrierPicCd`) | `CarrierPicCode` | `Pic` is allow-listed |
| `PicCd`, `PicCdDesc` | `PicCode`, `PicCodeDescription` | |
| `ReasonCd`, `ReasonCdType`, `ReasonCdCategory`, `ReasonCdSubcategory` | `ReasonCode`, `ReasonCodeType`, `ReasonCodeCategory`, `ReasonCodeSubcategory` | entity is already `ReasonCode`; the property `ReasonCode.ReasonCd` becomes `ReasonCode.ReasonCode`, which C# rejects (member named like its type). Use `ReasonCode.Code` for that one property |
| `TaxCdType` | `TaxCodeType` | |
| `TermsCd`, `TermsCdDesc` | `TermsCode`, `TermsCodeDescription` | |
| `VndrPoAcctngCd` | `VendorPoAccountingCode` | `Po` is allow-listed |
| `GlAcctTypeCd`, `GlDeptCd`, `GlServiceCd` | `GlAccountTypeCode`, `GlDepartmentCode`, `GlServiceCode` | `Gl` is allow-listed |
| `DefOrderLaborTypeCd` | `DefaultOrderLaborTypeCode` | |
| `UnitCostAdjCd` | `UnitCostAdjustmentCode` | |
| Portal fixtures `countryCd`, `stateCd`, `regionCd` | `countryCode`, `stateCode`, `regionCode` | |

### 2.4 Other ambiguous or compound properties

| Current | Column | New name |
|---|---|---|
| `ContractCoverCd` | `contract_cover_cd` | `ContractCoverageCode` (entity `ContractCoverage`) |
| `CiTypeDesc` | `ci_type_desc` | `CiTypeDescription` (`Ci` = configuration item, allow-listed) |
| `ProdInd` (`ContractCoverage`) | `prod_ind` | `ProductIndicator` |
| `EmpInd`, `EmpOrderInd` | `emp_ind`, `emp_order_ind` | `EmployeeIndicator`, `EmployeeOrderIndicator` |
| `OutputScheduledEmp` | `output_scheduled_emp` | `OutputScheduledEmployee` |
| `DailyRpt` | `daily_rpt` | `DailyReport` |
| `ZoneGtLatLongLineNum` | `zone_gt_lat_long_line_num` | `ZoneGreaterThanLatitudeLongitudeLineNumber` |
| `ZoneLeLatLongLineNum` | `zone_le_lat_long_line_num` | `ZoneLessOrEqualLatitudeLongitudeLineNumber` |
| `LatLongInd`, `LatLongLineNum` | `lat_long_ind`, `lat_long_line_num` | `LatitudeLongitudeIndicator`, `LatitudeLongitudeLineNumber` |
| `St360ValidInd` | `st_360_valid_ind` | `St360ValidIndicator` (`St360` allow-listed) |
| `ClientPortalUpdateTkt` | `client_portal_update_tkt` (`bit`) | `ClientPortalUpdateTicket` |
| `RemoteMacInd` | `remote_mac_ind` | `RemoteMacIndicator` (`Mac` allow-listed) |
| `ClientUid` | `client_uid` | `ClientUserId` |
| `CoordInd` | `coord_ind` | `CoordinationIndicator` |
| `DevComments` | `dev_comments` | `DeveloperComments` |
| `TestroomInd` | `testroom_ind` | `TestRoomIndicator` (pending open question 2) |
| `AutoRmaInd` | `auto_rma_ind` | `AutoRmaIndicator` (`Rma` allow-listed) |
| `WhseBinBinNotFound`, `WhseBinWarehouseInvalid` (error codes) | none | `WarehouseBinBinNotFound`, `WarehouseBinWarehouseInvalid` |
| `excludeWhseId` (parameter) | none | `excludeWarehouseId` |

## 3. Type renames (entity roots)

Each root renames every derived artifact and its file: entity, `I<Root>Service`, `<Root>Service`, `<Root>Dto`, `Create<Root>Request`, `Update<Root>Request`, `Create/Update<Root>RequestValidator`, `<Root>Validators`, `<Root>Configuration`, `<Root>Endpoints`, `<Root>ReadRepository` where present, the `SetupCatalog` entry and the `LegacyMenus` constant name. Constant values (captions) and route segments do not change.

| Current root | New root | Table (unchanged) |
|---|---|---|
| `VndrType` | `VendorType` | `vndr_type` |
| `WhseBin` | `WarehouseBin` | `whse_bin` |
| `CarrierPicCd` | `CarrierPicCode` | `carrier_pic_cd` |
| `ClientAcctType` | `ClientAccountType` | `client_acct_type` |
| `ClientBillingFreq` | `ClientBillingFrequency` | `client_billing_freq` |
| `ClientBusType` | `ClientBusinessType` | `client_bus_type` |
| `ConfirmedApptmt` | `ConfirmedAppointment` | `confirmed_apptmt` |
| `CorpCreditCards` | `CorporateCreditCards` | `corp_credit_cards` |
| `CountryShippingReq` | `CountryShippingRequirement` | `country_shipping_req` |
| `EmpPhoneType` | `EmployeePhoneType` | `emp_phone_type` |
| `EmpSkillSet` | `EmployeeSkillSet` | `emp_skill_set` |
| `EmpTitle` | `EmployeeTitle` | `emp_title` |
| `EmpType` | `EmployeeType` | `emp_type` |
| `EquipMounting` | `EquipmentMounting` | `equip_mounting` |
| `LineNumOption` | `LineNumberOption` | `line_num_option` |
| `ProdClass` | `ProductClass` | `prod_class` |
| `ProdInvType` | `ProductInventoryType` | `prod_inv_type` |
| `ProdMktValFactor` | `ProductMarketValueFactor` | `prod_mkt_val_factor` |
| `ProdType` | `ProductType` | `prod_type` |
| `SchedActivityType` | `ScheduleActivityType` | `sched_activity_type` |
| `UnitCostAdj` | `UnitCostAdjustment` | `unit_cost_adj` |
| `CcRptClientInvLevels` | `<Cc>ReportClientInventoryLevels` | `cc_rpt_client_inv_levels` |
| `CcRptCodeOff` | `<Cc>ReportCodeOff` | `cc_rpt_code_off` |
| `CcRptOpenLabor` | `<Cc>ReportOpenLabor` | `cc_rpt_open_labor` |
| `CcRptProjectStatus` | `<Cc>ReportProjectStatus` | `cc_rpt_project_status` |
| `CcRptShipped` | `<Cc>ReportShipped` | `cc_rpt_shipped` |

`<Cc>` is pending (open question 1); default `Cc`.

Shared interfaces: `IHasActiveFlag.ActiveInd` → `ActiveIndicator`; `IAuditableEntity.LastUpdateDt` / `SetupEntity.LastUpdateDt` → `LastUpdateDateTime`.

## 4. Dapper result classes and SQL aliases (task 4.4)

Aliases to update (DB object names inside the SQL stay):

- `WarehouseQueries.cs`: `AS WhseId`, `AS WhseDesc`, `AS WhseAddr1`, `AS WhseCity`, `AS WhseState`, `AS WhseZip`, `AS WhsePhoneNum`, `AS ParentWhseId`, `AS TestroomInd`, `AS ActiveInd`, `AS EmpId`, `AS EmpName`, `AS EmpTypeCd`, `AS StateReqInd`.
- `WarehouseReadRepository.cs`: `AS WhseId`, `AS WhseDesc`.
- `EmployeeNames.cs`: `AS EmpId`.
- `Repositories/Rows/EmployeePasswordRow.cs`: properties are raw column names (`emp_id`, `emp_email_addr`, `web_pw`, `temp_pw`, `pw_expire_dt`, `temp_pw_expire_dt`) with `IDE1006` suppressed. Rename to `EmployeeId`, `EmployeeEmailAddress`, `WebPassword`, `TemporaryPassword`, `PasswordExpireDate`, `TemporaryPasswordExpireDate` and add `AS` aliases in the query in `EmployeeAccountRepository.cs`.

Convention-mapped properties (no explicit `HasColumnName` today) were not listed by this scan; task 4.2 must add explicit column names for them before renaming.

## 5. Portal field names (task 4.7)

Hard-coded or modelled abbreviated fields:

- `pages/setup/components/setup-record-dialog/setup-record-dialog.component.ts`: `record['lastUpdateDt']` → `lastUpdateDateTime`.
- `pages/setup/setup-form.adapter.ts` (comment mentions `activeInd`), `testing/setup-testing.ts`, `setup-adapters.spec.ts`, `setup-list-state.spec.ts`, `core/setup/setup-keys.spec.ts`, `setup-record-dialog.component.spec.ts`: `activeInd`, `lastUpdateDt`, `countryCd`, `countryDesc`, `stateCd`, `regionCd`, `effectiveDt`.
- `pages/setup/warehouses/warehouses.models.ts` and `warehouses-api.service.ts`: `whseId`, `whseLocation`, `whseDesc`, `whseAddr1/2`, `whseCity`, `whseState`, `whseZip`, `whsePhoneNum`, `whseCountry`, `activeInd`, `parentWhseId`, `parentWhseDesc`, `testroomInd`, `empId`, `empName`, `empTypeCd`, `depotInd`, `stateReqInd`, `lastUpdateDt`, and `WAREHOUSE_DISPLAY_FIELDS`.
- `ContractCoverCd` and other entity fields reach the portal only through the schema endpoint (`fields[].name`), so the generic screens pick up new names without code changes. Only the files above hard-code names.

## 5a. Code that depends on abbreviated names (must change with the rename)

- `Application/Setup/Metadata/SetupLabels.cs`: `Humanize` drops a trailing `Ind` for flags (line ~112) and reads `Req` as "Required"/"Requirement" (line ~136). After the rename it must drop `Indicator` instead, and the new full words must produce the same captions as today. `DateTime` must humanize to "Date" (today `LastUpdateDt` reads "Last Update Date") so captions and validation messages (`{PropertyName}`) do not change (bugfix 3.4).
- `Application/Setup/Metadata/SetupFieldOverrides.cs`: keyed by property name; update keys to the new names.
- `Infrastructure/Persistence/Metadata/SetupSchemaProvider.cs` `LabelField` (line ~180): picks the label column with `EndsWith("Desc")`. Change to `EndsWith("Description")`.
- `Application/Common/Resources/ErrorMessages.resx` and `ErrorMessages.Designer.cs`: keys `WhseBinBinNotFound`, `WhseBinWarehouseInvalid` → `WarehouseBinBinNotFound`, `WarehouseBinWarehouseInvalid`. Message text stays.
- WebApi endpoint string literals: OpenAPI operation names (`"GetCarrierPicCd"`, `"CreateClientBillingFreq"`, ...) follow the new type names (bugfix 2.7). Route templates keep their path segments; route parameter placeholders (`{picCd}`, `{billingFreq}`) are not part of the URL and are renamed together with the handler parameters (`{picCode}`, `{billingFrequency}`).

Must NOT change (bound to the database, not to C# names):

- Stored procedure parameter names in `Infrastructure/Persistence/Repositories/EmployeeAccountRepository.cs` (lines ~70-87): `newPW`, `empID`, `pwExpireDuration`, `emp_id`, `newPw`, `updateFlag`, `validateFlag`. Dapper binds them to `@newPW` and others in `dbo.usp_*`. Add them to the guard's allow-list by file.
- `ListQuery.Desc` / query parameter `desc` (`WebApi/Models/ListQuery.cs`) means descending.

## 6. Allow-list (accepted tokens, never flagged)

Domain and legacy acronyms:

| Token | Meaning | Reason |
|---|---|---|
| `Id` | identifier | standard .NET naming |
| `Gl` | general ledger | accounting acronym |
| `Po` | purchase order | accounting acronym |
| `Url`, `Uri` | web address | standard |
| `Pic` | primary interexchange carrier | telecom acronym (`CarrierPicCode`) |
| `Ci` | configuration item | ITSM acronym (`CiTypeDescription`) |
| `Rma` | return merchandise authorization | industry acronym |
| `Tac` | technical assistance center | industry acronym (`TacSupport`) |
| `Wfm` | workforce management | product acronym (`WfmGroupCode`) |
| `St360` | ST360 product name | proper name |
| `Mac` | moves, adds and changes | telecom acronym (`RemoteMacIndicator`); `SetupLabels` shows "MAC" |
| `Us` | United States | `UsTerritoryInd` → `UsTerritoryIndicator` |
| `W2` | US tax form | `W2Year` |
| `Lan` | LAN login id | `LanId` |
| `Cc`, `Bcc` | email copy recipients | only in `EmailCc`, `BccEmail`; not the `CcRpt` prefix |

Technical acronyms: `Api`, `Dto`, `Db`, `Sql`, `Http`, `Https`, `Html`, `Json`, `Jwt`, `Jti`, `Ip`, `Utc`, `Ldap`, `Smtp`, `Ssl`, `Tls`, `Hsts`, `Mime`, `Ansi`, `Ascii`, `Utf`, `Sha`, `Hmac`, `Pkcs`, `Des` (cipher), `Iv`, `Ui`, `Clr`, `Mvc`, `B2B`, `Ups`, `FedEx`, `Qas`, `EzTax`, `Seq`, `Redis`, `Cdk`, `Brn`, `Apex`.

Context exceptions:

- `desc` / `Desc` meaning *descending* in list queries (`ListQuery.Desc` and query parameter `desc`, portal `query.desc`, `ListState.desc`) is not `Description` and stays. SQL keywords `DESC`/`ASC` in strings are out of scope.
- Stored-procedure parameter names in `EmployeeAccountRepository.cs` (section 5a) stay.
- `SetupLabels.Abbreviations` keys are data (the abbreviation dictionary itself) and stay.
- `Min`, `Max`, `Init`, `Temp` in framework or UI code that is not a legacy column (for example `MaxLength`, `ngOnInit`) stay. `Temp` is only expanded in the Dapper password row.
- Third-party and framework identifiers (EF Core, FluentValidation, Angular, spartan, ApexCharts, SVG path data in templates) are out of scope.
- Migration class names and historical migration designer files keep their names; only compile-breaking C# property references change (bugfix 3.3).
- `LegacyMenus` string values, `SetupCatalog` route segments, table and column names in `ToTable`/`HasColumnName` and raw SQL stay (bugfix 3.1, 3.7).

## 7. Open questions (need a decision before task 4)

1. `Cc` in `CcRpt*` (tables `cc_rpt_*`, captions "Client Inventory Levels", "Code Off Report", "Open Labor", "Project Status", "Shipped"). The code and docs do not say what `Cc` stands for. `SetupLabels` renders it as the acronym "CC". Options: (a) allow-list `Cc` as an acronym for these five entities (`CcReportClientInventoryLevels`, ...), which is the default if no answer is given; (b) expand it once the meaning is confirmed; (c) drop the prefix (`ReportClientInventoryLevels`).
2. `Testroom` (`TestroomInd`, portal `testroomInd`) is a compound word, not an abbreviation. Proposed: `TestRoomIndicator`, to match the existing `WarehouseTestRoom*` names. Alternative: `TestroomIndicator` (token rule only).
3. `LastUpdateDt` → `LastUpdateDateTime` follows the design's "per property type" rule. If shorter names are preferred, `LastUpdateDate` keeps today's caption with no `SetupLabels` change. Either choice is mechanical; it must be fixed before task 4.1.

Resolved from `SetupLabels.Abbreviations` (no decision needed): `Uid` → `UserId` (`ClientUserId`), `Coord` → `Coordination`, `Dev` → `Developer`, `Mac` kept as the MAC acronym, `Remit` → `Remittance`.
