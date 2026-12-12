# Design: Utilities module (legacy menu 183)

Legacy source: `C:\Users\talal\Desktop\Acuative\insidedge-wcf-develop_new\insidedge-wcf-develop_new\Acuative.InsidEdge`.
There are no database changes. Every read and write goes through the legacy tables and stored procedures as they are.

## Data access
- Table reads are EF LINQ.
- Newly mapped, read only, with `ExcludeFromMigrations()`: `order_labor`, `order_labor_comments`, `orders`,
  `cc_billing_service`, `emp_quota_comp` and `quota_prod_margin_pct` (`Persistence/Tables`,
  `Configurations/Tables`).
- Already mapped: site, site_client, employee, payroll_schedule, period, v_emp_quota_setup, v_emp_quota_percentages,
  status, service_type, zone, country.
- Stored procedures are called through `IDapperContext` (`CommandType.StoredProcedure`), never with inline SQL text.
- SQL baselines: `tests/.../Infrastructure/Sql/Baselines/*Queries.sql.txt` (`UtilitiesQueriesSqlTests`).

## Layout (same pattern as the hand-built Maintain screens)
- **Application:**
  - Contracts: `Utilities/Contracts/{Screen}Contracts.cs`.
  - Services: `Utilities/Services/{Screen}Service.cs`, with interfaces in `Interfaces/Utilities/I{Screen}Service.cs`.
  - Options: `Utilities/UtilityOptions.cs` and `ShipmentTrackingOptions.cs`.
  - DI: `Utilities/Registration/UtilitiesScreenRegistration.cs`.
- **Persistence:**
  - Reads (`I{Screen}Queries`) and writes (`I{Screen}Store`) are declared in
    `Interfaces/Persistence/I{Screen}Queries.cs`.
  - One `Infrastructure/Persistence/Repositories/Utilities/{Screen}Queries.cs` class implements both.
  - DI: `Infrastructure/Persistence/Registration/UtilitiesPersistenceRegistration.cs`.
- **Carrier tracking:**
  - `Interfaces/Integrations/IShipmentTracker` (keyed `fedex` / `ups`).
  - `Integrations/{FedEx,Ups}/` holds the tracker, token provider, reply records and mapper; `Integrations/Common/CarrierJson.cs`.
  - `ShipmentTrackingXml` rebuilds the XML that `usp_track_insert(_ups)` reads.
  - Worker job: `Worker/Jobs/ShipmentTrackingJob.cs`.
- **Endpoints:**
  - `WebApi/Endpoints/Utilities/{Screen}Endpoints.cs`, under `/api/utilities/...`.
  - Permission keys are in `LegacyMenus.Utilities.cs`.
  - Menu routes are in `SetupCatalog.Screens` (`utilities/<screen>`).
- **Messages:** `tools/messages/utilities.txt`.
- **Portal:**
  - Feature folders: `pages/utilities/<screen>/{components,models,services}`.
  - Shared helpers: `pages/utilities/utility-errors.ts`.
  - Routes: `pages/utilities/utilities.routes.ts`, spread before `SETUP_ROUTES`, at `/setup/utilities/<screen>`.
  - Menu links: `core/navigation/menu-screens.ts`.

## Screens

| Menu (menu_name) | Route | Legacy | Data |
|---|---|---|---|
| Calculate Sales Commission (`UtilSalesCommission`) | `/setup/utilities/sales-commission` | `Sales Commission\UtilSalesCommission.cs`, `SalesCommissionComponent` | `usp_sales_commission_2013 'S'`, `usp_SalesCommission_getTotalCredits`, `usp_sales_commission_save`, `usp_SalesCommission_GetCommission`; LINQ on `v_emp_quota_setup`, `v_emp_quota_percentages`, `quota_prod_margin_pct`, `emp_quota_comp`, `period` |
| Change Password (`ChangePassword`) | `/setup/utilities/change-password` | `ChangePassword.cs` | existing `POST /api/auth/change-password` |
| Dispatch Scheduling Utility (`TicketSchedulingUtility`) | none yet (phase 2) | WPF `WPF\TicketScheduler\MainWindow` | see "Dispatch Scheduling Utility" |
| Export Invoices (`UtilExportInvoices`) | `/setup/utilities/export-invoices` | `Invoice\UtilExportInvoices.cs` | `usp_util_gl_export_gl_data @ExportAll`, `usp_util_gl_export_notifications` |
| Mass Update Labor Comments (`UpdateLaborComments`) | `/setup/utilities/labor-comments` | `Utilities\UpdateLaborComments.cs`, `TicketComponent` | LINQ port of `SQL_GET_LABOR_TICKET_FOR_COMMENT_UPDATE`, `SQL_GET_LABOR_SERVICE_TYPE`, `SQL_STATUS 'L'`; `usp_UpdateOrderLaborComment` |
| Payroll Export (`PayrollExport`) | `/setup/utilities/payroll-export` | `Payroll\PayrollExport.cs` | LINQ on `payroll_schedule`; `usp_vs_payroll_export`, `usp_vs_payroll_export_not_locked` |
| Shipment Tracking (`ShipmentTracking`) | `/setup/utilities/shipment-tracking` | external WPF `Acuative.Shipment.TrackService` | `usp_track_get_ticket_airbills`; FedEx/UPS Track REST APIs plus `usp_track_insert(_ups)` |
| Site Utility (`SiteUtility`) | `/setup/utilities/site-utility` | `Utilities\SiteUtility.cs`, `SiteUtilityEnterSite.cs`, `SiteComponent` | LINQ on `site`, `site_client`, `employee`, `zone`, `country`; `usp_i_u_site_siteclient @XMLString` |

## Behaviour notes per screen
- **Export Invoices:** checkbox "Export All Invoices" sends `@ExportAll` Y or N. Go runs both procedures and shows
  "Invoices Exported Successfully". Needs the Update permission.
- **Mass Update Labor Comments:**
  - Client ID and Contract Cd are required (message 111).
  - Service Type lists the client contract's labor service types with ---ALL---.
  - Status lists active 'L' statuses except C and X, with ---ALL---.
  - Comment Type is Problem (LAB-PROB) or Dispatch (LAB-DIS).
  - Retrieve shows message 3 when nothing is found. Save needs selected tickets (message 8030) and a comment
    (message 111, max 3000).
  - Each ticket is updated through the procedure in one transaction. Tickets that fail with a stale timestamp are
    listed with the legacy text.
- **Payroll Export:**
  - Year comes from `payroll_schedule.w2_year`. The period combo value is End Date and is passed as `@payroll_dt`.
  - Retrieve shows the "Both Payroll Weeks Locked" and "Payroll Week(s) Not Locked" grids with a TOTALS row.
  - "Export Payroll File" downloads `EPIQG6{week}.csv` (ADP layout, same columns and codes). It is a browser download:
    the legacy directory setting and overwrite prompt do not apply in a browser.
  - "Export To Excel" downloads `{M-d-yyyy}_IE_EXPORT` with the Locked and Not Locked sheets.
  - Region shows the zone number: the procedures return `zone`, not a description.
- **Calculate Sales Commission:**
  - Pick an Employee ID, a last name, or All Employees.
  - The employee must have `comm_payable_ind` other than N (message 4503) and exist (message 4515).
  - Year and month are required (message 4502). The year must not be below the `Utilities:SalesCommission:MinimumYear`
    setting (legacy `CalculateCommissionYear`, message 4522).
  - Months run from the selected month to the first open period month of that year (12 for past years). The user
    confirms first (message 4500).
  - The legacy `ProcessEmpCommission` is ported in C#.
  - When an employee has no quota, the legacy app emailed template `SALES_COMM_QUOTA_NOT_SETUP`. That template does not
    exist in the database, so the employee is skipped, a warning is logged and the screen lists the skipped
    employees (message 4506).
  - The employee search (`GET employees/search`) lists employees by last-name prefix, inactive included.
  - With View permission only, the screen is limited to the signed-in employee, as in the legacy V mode.
- **Site Utility:**
  - The Cherwell clients come with the zones and countries in `GET lookups`. Pick one and Retrieve its active sites.
  - Edit the legacy grid columns. Site Client Store Num and Site Client Active? are left out: the procedure does not
    read them.
  - Add Site by ID only for an active site that belongs to no client.
  - Save sends the changed rows with `siteUpdated`, `siteClientUpdated` and `newSiteClient` to the procedure, then
    Retrieves again with no message (legacy).
  - Store Num and Site Code must be unique in the list.
  - Locked sites need Sites / Edit Locked Sites.
  - Changing the client or Reset with unsaved edits asks message 1112200 first.
  - Copy UID copies the client UID. "Client Site Lookups" links to the existing screen.
- **Change Password:** an in-app page around the shared change-password form. On success it shows message 1111743.
- **Shipment Tracking:**
  - Retrieve reads `usp_track_get_ticket_airbills` with the legacy filters (FedEx or UPS, ship date range, product
    ticket, client, contract). The legacy columns include Exception and Delivery Attempts.
  - "Update Tracking" sends the checked shipments that are still trackable to the FedEx or UPS tracker:
    - OAuth client credentials; the token is cached until it expires.
    - A 401 refreshes the token and retries once.
    - A 4xx reply becomes a failed result (PROGRAM_ERROR on the row).
    - 5xx, 403, 429 and refused credentials are a carrier outage (503).
  - Replies are saved through `usp_track_insert(_ups)` as user 11005 (legacy parity).
  - `ShipmentTrackingJob` (Worker) runs the same update on a schedule.
  - Credentials: `Integrations:FedEx` and `Integrations:Ups`, from user-secrets or a vault only. Without them the
    endpoint returns 503 (message UtilityTrackingNotConfigured).

## Dispatch Scheduling Utility (phase 2, its own task list; not built)
A grid that mass-updates labor tickets, loaded from a CSV file or pasted Excel rows. It is not a calendar.

- **Required CSV headers:** `Ticket #`, `Due Date`, `Appt Type`.
- **Optional CSV headers:** `Schedule Date, Employee, ARS Exception, Vendor Req, Vendor, Vendor Resource, Ticket Log,
  Vendor PO, Dispatch Instructions`.
- **Row rules:**
  - Appointment type `due_time` and `start_time_minutes` set the due time and the SLA start.
  - "Ticket not on hold." when `status_cd <> 'H'`.
  - Due and scheduled dates cannot be in the past.
  - Vendor, employee and resource are resolved and cross-checked.
- **Writes:**
  - Validate calls `usp_sched_util_validate_tickets @tickets_xml`.
  - Save calls `usp_sched_util_update_tickets @tickets_xml, @update_by`, with XML `ArrayOfTicket/Ticket` and the
    `csv_*` fields.
  - After a save, email `MASS_SCHEDULER_UPDATE_LABORTICKETS`.
- **Pickers:** Employee (TECH), Vendor, Vendor Resource (contact type V-R), Ticket Log, and Dispatch Instructions
  (2000 characters).
- **Open decisions:**
  - Map the "DL-Information Systems" Active Directory group (Administrators may change Ticket Status) to a role or
    operation.
  - Legacy sends no `csv_status_cd` for Standard users. The port initialises it from the database.
- Full legacy notes: `dispatch-scheduling-legacy.md` in this folder. Read the WPF sources before building.
