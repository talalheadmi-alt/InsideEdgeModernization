# Implementation Plan

## Overview

Build the legacy Utilities menu (menu 183) in the API and the portal, on the legacy tables and procedures, with no
database change. Design: `design.md`.

## Tasks

- [x] 1. Analyse the legacy screens
  - Read each form, component and procedure; record fields, captions, rules, defaults, messages and sort order
  - Record the Dispatch Scheduling Utility in `dispatch-scheduling-legacy.md` (phase 2)

- [x] 2. API foundation
  - [x] 2.1 Permission keys `LegacyMenus.Utilities.cs` and menu routes in `SetupCatalog.Screens`
  - [x] 2.2 Messages in `tools/messages/utilities.txt`, generated with `tools/Add-ErrorMessages.ps1`
  - [x] 2.3 Map `order_labor`, `order_labor_comments`, `orders`, `cc_billing_service`, `emp_quota_comp` and
    `quota_prod_margin_pct` with `ExcludeFromMigrations()`; regenerate the schema baseline

- [x] 3. Screens (contracts, service, queries/store, endpoints)
  - [x] 3.1 Export Invoices
  - [x] 3.2 Mass Update Labor Comments (LINQ port of the legacy ticket and service-type SQL)
  - [x] 3.3 Payroll Export (ADP file and Excel workbook)
  - [x] 3.4 Calculate Sales Commission (port of `ProcessEmpCommission`, employee search)
  - [x] 3.5 Site Utility (Cherwell clients, Add Site, `usp_i_u_site_siteclient` XML)
  - [x] 3.6 Shipment Tracking search and update

- [x] 4. Carrier tracking integration
  - [x] 4.1 FedEx and UPS Track REST clients with OAuth token providers, reply records and mappers
  - [x] 4.2 `ShipmentTrackingXml` for `usp_track_insert(_ups)`; `ShipmentTrackingJob` in the Worker
  - [x] 4.3 Options bound from `Integrations:FedEx` / `Integrations:Ups`; credentials from user-secrets or a vault only

- [x] 5. Tests
  - [x] 5.1 Service unit tests for every screen's business rules (`UnitTests/Application/Utilities`)
  - [x] 5.2 SQL baselines for every queries class (`UtilitiesQueriesSqlTests`)
  - [x] 5.3 Tracking XML, airbill mapping and FedEx/UPS tracker tests (token cache, 401 retry, outages, errors)
  - [x] 5.4 Endpoint tests: routes, permissions and validation messages (`UtilitiesEndpointTests`); route baseline

- [x] 6. Portal
  - [x] 6.1 `pages/utilities/<screen>/{components,models,services}` for the seven screens
  - [x] 6.2 `utilities.routes.ts` before `SETUP_ROUTES`; links in `menu-screens.ts`
  - [x] 6.3 `npm run build`; temporary specs run and deleted

- [ ] 7. Open items
  - [ ] 7.1 Rotate the legacy FedEx/UPS credentials found in the legacy App.config; store the new ones in a vault
  - [ ] 7.2 Dispatch Scheduling Utility (phase 2): map the "DL-Information Systems" group, then build from
    `dispatch-scheduling-legacy.md`
  - [ ] 7.3 Decide on the missing `SALES_COMM_QUOTA_NOT_SETUP` email template
  - [ ] 7.4 Decide whether to add `Microsoft.Extensions.Http.Resilience` for the carrier clients (package approval)
