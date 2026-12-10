# Branch G: Automated Reports, System, Programming, Business Data Maintenance

Worktree `.worktrees/mp-g`, branch `maintain-parity-g`.

## Screens done (dedicated component sets under ui/portal/src/app/pages/setup/)
- versions (System > Versions): Version Num (yellow, read only once saved, max 8), Version Dt (yellow, 1900-2079 range 5033), Comments only through Edit Comments (500), not on a new row. No delete.
- app-resources (Programming > Application Resources): App ID / Group ID smallint (5030), Resource Name 50, VarChar 255, Text Value, Dev Comments via Edit Comments (255). No delete.
- email-formats (Programming > Application Email Format): From/To/CC checked with isEmail (5023), Body 5000, Comments via Edit Comments (1000); email_bcc, active_ind, mime_type kept as stored. DELETE route removed (legacy has none).
- product-market-value-factors: Term Yr dropdown 1-20 (BusinessData TERMYEAR), Rate 7.4 default 0.0000 (blank restores old value), Active default Y. DELETE route removed.
- unit-cost-adjustments: code 0-127 (5036), desc 35, Active default Y. DELETE route removed.
- automated-reports/client-inventory-levels, code-off, open-labor, project-status, shipped: common columns (Client Name search 5015, contracts of client 5016, Client ID 5019, Recipient/BCC email popup with 5018/8017/1111677, Frequency CLNINVFREQ, Format CLNINVTYPE, Edit Comments 300), per-report extras (Show Field Levels, Show Scheduled Techs, Show Details/Daily Report/By Zone All=999/By State All='0'/Emp Type Cd EMPTYPE/Emp_ID 5025). Delete confirms 5029, hides the row, deletes on Save (5004); Reset with pending deletes asks 10003. New lookups API `/api/automated-reports/{report}/lookups/*`.
- business-data-maintenance (Programming > Business Data Maintenance, legacy XmlMaintenance): new code-only API `GET/PUT /api/business-data` over the legacy BusinessData.xml (read `BusinessData:ServerDirectory\BusinessData.xml` with the INVOICE app_lookup replacements, save `..\..\BusinessData.xml` via DataSet.GetXml + WriteLine). Node dropdown, grid Seq Num / Display Member / Value Member / Comment, Add Value, Add Node ("Enter Node Name."), save checks ("Please Enter Display Member in row n", 0-based), confirm text and "Business Data Saved".
- Client Inventory Report / Client Receiving Report and the Security screens (roles, menus, operations, role-permissions, role-employee-association, employee-role-details, employee-login-activity) already had dedicated sets from earlier work; not changed in this branch.

## Shared files touched (additive)
- ui/portal/src/app/pages/setup/setup.routes.ts: removed the 10 tier-B lines of these tables, added one dedicated line per entity plus business-data-maintenance.
- src/Acuative.InsideEdge.Application/Setup/Catalog/SetupCatalog.cs: email-formats, product-market-value-factors, unit-cost-adjustments set to NoDelete; Screens entry for "BusinessData Maintenance".
- DI: one line each in Application/DependencyInjection.cs (IBusinessDataService) and Infrastructure/DependencyInjection.cs (AddBusinessDataPersistence, AddGenericReportPersistence).
- tests/Acuative.InsideEdge.IntegrationTests/RouteBaseline.txt regenerated (3 DELETE routes removed; business-data and report lookups added).
- appsettings.json: `BusinessData:ServerDirectory` (empty); appsettings.Development.json points it at the legacy RemotingServer\bin\Debug folder (a path, not a secret).
- docs/maintain-parity-exceptions.md: known legacy defects added.
- New shared portal helpers: pages/setup/legacy-grid/ (list/form bases, messages, comments and email popups) and automated-reports/shared/generic-report-*.

## Decisions (recommended options taken)
- BusinessData read/save path mismatch kept (save not seen by next load); documented.
- XmlMaintenance, MaintainUnified and EmpLoginActivity never apply menu permissions: kept; business-data API requires sign-in only.
- Message texts from read-only SELECTs of app_error_msg (736, 5003, 5015, 5016, 5018, 5021, 5022, 5037, 7003, 8017, 1111673, 1111677).
- Tests use a temporary copy of BusinessData.xml and assert the real files' SHA-256 unchanged; nothing writes the real file.
- tables/packages/packages.component.ts is git-ignored; copied locally only to build (Branch A force-adds it).
