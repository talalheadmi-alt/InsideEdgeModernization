# Design: Scrolling Reports module (legacy menu 98)

Legacy source: `C:\Users\talal\Desktop\Acuative\insidedge-wcf-develop_new\insidedge-wcf-develop_new\Acuative.InsidEdge`,
forms in `TelSource.InsidEdge.PresentationTier\ScrollingReport`, data in `BusinessTier\TicketComponent.cs`.
There are no database changes. Reads go through the legacy procedures as they are; the one embedded legacy SQL file
(`SR_PendingCabinetAssemblies.sql`) is ported to EF LINQ.

## Data access
- Procedures are called through `IDapperContext` (`CommandType.StoredProcedure`), never with inline SQL text.
  `IDapperContext.QueryResultSetsAsync` reads every result set of a procedure (the picking ticket procedure returns three).
- Newly mapped, read only, with `ExcludeFromMigrations()`: `order_prod_seg`, `order_labor_seg`, `order_prod_chg`,
  `receiving`, `recv_seg`, `recv_seg_ser`. `orders` gains `client_id`, `contract_cd` and `site_country`.
- Already mapped: `order_product`, `order_labor`, `order_prod_seg_ser`, `product`, `client`, `client_contract`, `warehouse`.
- SQL baselines: `tests/.../Infrastructure/Sql/Baselines/*Queries.sql.txt` (`ScrollingReportsQueriesSqlTests`).
- Parity of the LINQ port: `PendingCabinetAssemblyQueriesDatabaseTests` runs the legacy SQL text and the LINQ query on
  the local database (rolled-back transaction, fixture rows made to match the report) and compares every row in order.

## Layout (same pattern as the Utilities module)
- **Application:** `ScrollingReports/Contracts/{Screen}Contracts.cs`, `ScrollingReports/Services/{Screen}Service.cs`,
  interfaces in `Interfaces/ScrollingReports/I{Screen}Service.cs`, settings `ScrollingReports/ScrollingReportOptions.cs`,
  shared rules `ScrollingReports/Services/ScrollingReportRules.cs`, DI `ScrollingReports/Registration`.
- **Persistence:** `Interfaces/Persistence/I{Screen}Queries.cs`; `Infrastructure/Persistence/Repositories/ScrollingReports/{Screen}Queries.cs`;
  DI `Infrastructure/Persistence/Registration/ScrollingReportsPersistenceRegistration.cs`.
- **Endpoints:** `WebApi/Endpoints/ScrollingReports/{Screen}Endpoints.cs` under `/api/scrolling-reports/...`.
  Permission keys in `LegacyMenus.ScrollingReports.cs`; menu routes in `SetupCatalog.Screens` (`scrolling-reports/<screen>`).
- **Messages:** `tools/messages/scrolling-reports.txt`.
- **Portal:** `pages/scrolling-reports/<screen>/{components,models,services}`; shared countdown, warehouse picker and print
  helper in `pages/scrolling-reports/shared/`; routes `pages/scrolling-reports/scrolling-reports.routes.ts` at
  `/setup/scrolling-reports/<screen>`; links in `core/navigation/menu-screens.ts`.

## Screens

| Menu (menu_name) | Route | Legacy | Data |
|---|---|---|---|
| Critical Shipments (`CriticalShipments`) | `/setup/scrolling-reports/critical-shipments` | `CriticalShipments.cs` | `usp_CriticalShip_GetShipmentToday`, `usp_CriticalShip_GetLateShipment` (`@WhseId`) |
| Open Staging Tickets (`Staging Tickets`) | `/setup/scrolling-reports/open-staging-tickets` | `OpenStagingTickets.cs` (`StagingTickets`) | `usp_OpenStagingTickets_Get_Data @whse_id` |
| Pending Cabinet Assemblies (`PendingCabinetAssemblies`) | `/setup/scrolling-reports/pending-cabinet-assemblies` | `PendingCabinetAssemblies.cs`, `PendingCabinetAssembliesSrch.cs`, `CommonScreens\ViewProducts.cs` | LINQ port of `SR_PendingCabinetAssemblies.sql`; contracts as `usp_BillingAssurance_GetClientContractDetails 'NONE'` (LINQ); `usp_ViewProducts @iTktNum, 'PendingCabinetAssemblies'` |
| Released Product Tickets (`Released Product Tickets`) | `/setup/scrolling-reports/released-product-tickets` | `ReleasedProductTickets.cs`, `ReportViewerScrolling.cs` | `usp_ReleasedProdtTkt_Get_ReleasedProdtTktDetails`; print: `..._Get_RptReleasedProdtTktDetail`, `..._Get_RptOpsTktNumProdtTktDetail` (3 result sets), `usp_Receiving_Rpt_ProdWhseBinDetails`, `usp_releasedprodttkt_u_order_product`; 5 PM: `..._Get_RptAfter5PMDetails`, `..._Get_RptAfter5PMProdtDetails` |

Warehouses (all screens): active warehouses with no employee and no parent (legacy `WareHouseDetails_SQL`), the
existing `IWarehouseQueries.GetParentWarehousesAsync`.

## Common behaviour
- **Automatic refresh:** "Screen Will Refresh In mm:ss Minutes" counts down and retrieves again at zero.
  "Stop Automatic Refresh" stops it ("Automatic Refresh Stopped"). The check box is enabled only with the Update level
  of the operation `tchkRefreshCritical`, `tchkRefreshStaging`, `tchkRefreshPCA` or `tchkRefreshReleased` (legacy
  `GetSubFormPermission`). Interval settings `ScrollingReports:*RefreshSeconds` (legacy appSettings
  `CriticalShipmentTktTimer`, `OpenStagingTimer`, `ReleasedTktTimer` in ms, `PendingCabinetAssembliesTimer`): the three
  older screens use 60 s when the value is outside 60–360 s; Pending Cabinet Assemblies accepts 0–3600 s, 0 turns it off.
- Selecting a warehouse retrieves at once (Critical Shipments, Open Staging, Released); Pending Cabinet Assemblies waits
  for Retrieve and clears the grid when a criterion changes (legacy #2488).
- No warehouse: message 234 "Please select Warehouse.".
- Empty results: Critical Shipments 111130, Open Staging and Released 235, Pending Cabinet Assemblies 1042.
- "Print Report" opens the legacy RDLC layout as a printable page (browser print dialog).
- Order Entry and View Order buttons and row double-click are not built: the portal has no Order Entry screen yet
  (open item). The Pending Cabinet Assemblies "Schedule To" button was always disabled in legacy and is not built.

## Behaviour notes per screen
- **Critical Shipments:** "Shipments for Today: MM/dd/yyyy" and "Late Shipments" grids. Stage? shows Yes (red, bold) or
  No. Late grid shows Days Late (red, bold). Escalated rows (escalation E, not on hold) are red and bold in both grids.
  "Site Name" shows `ship_to_name` (legacy field mapping).
- **Open Staging Tickets:** "STAGING TICKETS FOR: <warehouse>". Prod Ticket # 0 shows blank; Hold? Y/N/blank. Rows whose
  Prod Due Dt is today or earlier are blue; escalated rows red. The legacy "Lab Due Date" column was always blank (the
  procedure returns no `due_dt`) and is not shown.
- **Pending Cabinet Assemblies:** criteria Warehouse (required), Client Id (loads its contracts; none found = message
  1042 and the previous client is kept) and Contract Cd. Header "Pending Cabinet Assemblies for: <whse>; Client Id: n;
  Contract: c". "Total:" shows the row count. View Products lists the product ticket's products (Product ID, Manuf,
  Owner TLS/Client, Prod Type, Ordered) and the serial numbers of the selected product. The legacy blue/bold
  "partially assembled" rows needed an `sp_Message` column the SQL never returned, so no row was ever highlighted.
- **Released Product Tickets:** Stage? Yes in red; escalated rows red; Site Phone # formatted with the country phone mask.
  - "Print Picking Tickets" (Update): reads the released ('R') tickets and their products, sets them to Picked ('P')
    through `usp_releasedprodttkt_u_order_product` as the signed-in user, then prints one picking ticket per ticket.
    None released: message 236. A ticket changed by someone else (procedure raises 50010): message 20001, nothing printed.
  - "Reprint" (Update, legacy disabled in View mode): the selected ticket with its current status, no change.
  - "Print 5 PM Report" (View): released and picked tickets not on hold with their products, "CURRENTLY IN STAGING"
    when staged.
  - Picking ticket: legacy `RptPickingTkt.rdlc` (customer and ship-to blocks, staging note, product lines with ownership,
    condition Good/Bad, serial lines "Assign SN:"/"SN:____", PROD-PCK comments and bin location, hidden when staged).
