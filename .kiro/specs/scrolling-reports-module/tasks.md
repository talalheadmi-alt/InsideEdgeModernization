# Implementation Plan

## Overview

Build the legacy Scrolling Reports menu (menu 98) in the API and the portal, on the legacy procedures and tables, with
no database change. Design: `design.md`.

## Tasks

- [x] 1. Analyse the legacy screens
  - Read each form, the shared timer base classes, the report viewer, the RDLC layouts and the procedures; record
    captions, rules, messages, permissions and sort order

- [x] 2. API foundation
  - [x] 2.1 Permission keys `LegacyMenus.ScrollingReports.cs` and menu routes in `SetupCatalog.Screens`
  - [x] 2.2 Messages in `tools/messages/scrolling-reports.txt`, generated with `tools/Add-ErrorMessages.ps1`
  - [x] 2.3 Map `order_prod_seg`, `order_labor_seg`, `order_prod_chg`, `receiving`, `recv_seg`, `recv_seg_ser`
    (`ExcludeFromMigrations()`) and the `orders` columns; regenerate the schema baseline
  - [x] 2.4 `IDapperContext.QueryResultSetsAsync`; `ScrollingReportOptions` (refresh intervals)

- [x] 3. Screens (contracts, service, queries/store, endpoints)
  - [x] 3.1 Critical Shipments
  - [x] 3.2 Open Staging Tickets
  - [x] 3.3 Pending Cabinet Assemblies (LINQ port, contracts, View Products)
  - [x] 3.4 Released Product Tickets (grid, Print Picking Tickets, Reprint, 5 PM report)

- [x] 4. Tests
  - [x] 4.1 Service unit tests (`UnitTests/Application/ScrollingReports`)
  - [x] 4.2 SQL baselines for every queries class (`ScrollingReportsQueriesSqlTests`)
  - [x] 4.3 Local database parity of the Pending Cabinet Assemblies LINQ port against the legacy SQL
  - [x] 4.4 Endpoint tests: routes, permissions, validation (`ScrollingReportsEndpointTests`); route baseline
  - [x] 4.5 Local database test of every procedure read and of Mark Picked (picked, and legacy error 50010)

- [x] 5. Portal
  - [x] 5.1 Shared countdown, warehouse picker and print helper
  - [x] 5.2 The four screens; routes before `SETUP_ROUTES`; links in `menu-screens.ts`
  - [x] 5.3 `npm run build`; temporary specs run and deleted

- [ ] 6. Open items
  - [ ] 6.1 Order Entry / View Order buttons and row double-click once the portal has an Order Entry screen
