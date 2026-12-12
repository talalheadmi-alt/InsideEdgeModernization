# Legacy notes: Dispatch Scheduling Utility (menu_name `TicketSchedulingUtility`, menu 199)

Source: `TelSource.InsidEdge.PresentationTier\WPF\TicketScheduler\` (MainWindow and the pickers) and
`BusinessTier\TicketSchedulerComponent.cs`. `MainForm.cs:768` opens it.

## Screen
- **Title:** "InsidEdge - Dispatch Scheduling Utility".
- **Toolbar:** Load CSV File, CSV Template, Clear Form, Sync Scheduled Dates, Validate, and Save Tickets (disabled at
  first). There is also the "Always Show Row Status" option and a "Ticket(s): N" counter.
- **Grid columns:** Row Status (Show Errors, Remove Row), Order #, Ticket # (ticket picker, view only), Site Name, Store #,
  Appt Type (combo `confirmed_apptmt_ind`/`_desc`), SLA Start Date (read only), Due Date, Ticket Status (Administrators
  only), Schedule Date, Employee (picker), ARS Exception (Y/N), Vendor Req (Y/N), Vendor (picker, plus a header button
  "Update all Vendors..."), Vendor Resource (picker), Ticket Log (edit), Dispatch Instructions (edit).

## Import
- **Required headers:** `Ticket #`, `Due Date`, `Appt Type`. A missing one shows "Invalid file format!\r\n\r\n'<col>' column
  is missing!".
- **Optional headers:** Schedule Date, Employee, ARS Exception, Vendor Req, Vendor, Vendor Resource, Ticket Log, Vendor PO,
  Dispatch Instructions.
- **Sources:** a CSV file (comma) or pasted Excel rows (tab). Pasted rows are not validated straight away.
- **Row rules:**
  - Rows without a ticket are skipped.
  - Appt Type matches an active description or indicator, else "Invalid appointment type.".
  - A missing or bad date gives "{col} is missing." or "{col} is invalid.".
  - The Y/N columns use their first letter and default to N.
  - When the appointment type has `due_time`, the due time is replaced with it. SLA start is due plus
    `start_time_minutes`. Without `due_time`, a 12:00 AM due time gives "Due Time is required.".
- **Resolving vendor, employee and resource:**
  - Resource given: load the contact, then its vendor, then the vendor's first employee. Errors: "Vendor Resource not
    found.", "Invalid Vendor.", "Invalid Employee.", "Invalid Vendor Resource.".
  - Vendor given: load the vendor, then its first employee. Errors: "Vendor not found.", "Invalid Employee.".
  - Employee given: load the TECH employee, then the vendor mapped to it. Errors: "Employee not found.", "Vendor does not
    map to Employee.".
- **After loading tickets:** "Duplicate Ticket #", "Invalid Appointment Type.", "Ticket not on hold." (status not H),
  "Ticket not found in InsidEdge.". A row with several errors shows "Multiple errors.".

## Validate
- Clears the row errors, then checks again. Adds "Due Date is missing.", "Due Date cannot be in the past." and
  "Scheduled Date cannot be in the past.".
- Status text: "{n} row(s) imported, {e} rows have error(s). Please refer to 'Row Status' column for details.".
- Save is enabled only when there are no errors. Any edit disables Save.

## Grid actions
- **Appt Type change:** a type other than E clears Schedule Date, then due time and SLA start are recalculated.
- **Sync Scheduled Dates:** asks "Are you sure you want to update Scheduled Date with Due Date for Exact Time tickets?",
  then sets scheduled = due on type E rows.
- **Remove row:** asks "Are you sure you want to remove ticket# {n} from the grid?".
- **Update all Vendors:** asks "Are you sure you want to change the vendor on all tickets to {vendor}?".
- **Ticket Log / Dispatch Instructions dialogs:** up to 2000 characters.

## Save
1. When no row is OK: "There must be at least one ticket with Row Status 'OK' in order to save.".
2. Validate on the server: `usp_sched_util_validate_tickets @tickets_xml xml`. It returns (ols_tkt_num, row_status) rows:
   "Ticket does not exist.", "Invalid Vendor Resource.", "Invalid Employee.". Any rows mean "Form is invalid.".
3. Update: `usp_sched_util_update_tickets @tickets_xml xml, @update_by int` returns the rows updated. It runs in one
   transaction:
   - inserts `order_labor_chg` (reason 999, type H, 'Ticket Scheduling Utility update.');
   - updates `order_labor` (due, sla start, status, appointment, scheduled, emp, 360 exc, vndr_req (+changed dt),
     vndr, vndr resource, audit);
   - inserts a LAB-INT comment (the internal comments);
   - updates or inserts the LAB-DIS comment.
4. The XML is `ArrayOfTicket/Ticket` (XmlSerializer of TicketViewModel, `csv_*` fields). Only RowStatus OK rows are sent.
   There is no curr_timestamp check.
5. Results:
   - Success: "{n} ticket(s) saved successfully." and OK rows become "Saved".
   - Zero rows updated: "Unexpected error, tickets were not updated.".
6. Email `MASS_SCHEDULER_UPDATE_LABORTICKETS` goes to the user and to `email_to`. Placeholders: {UpdatedTickets} (an
   HTML table), {UpdateCount} and {TicketXML}. Failures are ignored.

## Reads
- **Appointment types:** `v_confirmed_apptmt` where active, with due_time and start_time_minutes.
- **Statuses:** `v_status` where table_name 'ORDER_LABOR' and active, ordered by status_cd.
- **Tickets (one by one in legacy):** order by ticket (SQL_TKTNUM_DETAILS), then `usp_getOrders`, then
  `usp_getOrderDetails @flag=1`, then `dbo.f_get_labor_ticket_dispatch_instructions`. A web version should use one
  set-based query on order_labor ⋈ orders.
- **Vendor list:** active vendors that have an active TECH employee, ordered by name.
- **Technicians:** active TECH employees, ordered by last name.
- **Vendor resources:** contacts of contact type V-R in vndr_contact, searched by vendor, contact id and name LIKE.
- **Vendor ⇄ employee:** `vndr_emp`.

## Permissions
- Permissions come only from the menu (Update for Schedulers, System Administrator and Vendor Management).
- Administrators can change Ticket Status. In legacy, Administrator means a member of the Active Directory group
  "DL-Information Systems". **Decision needed:** what replaces that group (a role or an operation).

## Port notes
- The legacy Standard user sends no `csv_status_cd`. Set it from the database value.
- `vndr_user_id` is never used.
- The vndr_emp join in the resource search duplicates rows.
- Serve the CSV template as a download.
