# Plan: remaining Maintain entities + legacy parity testing

Legacy source: `C:\Users\talhadmi\source\repos\insidedge-wcf-develop_new\insidedge-wcf-develop_new\Acuative.InsidEdge`
(WinForms: `TelSource.InsidEdge.PresentationTier`, `BusinessTier`, `DataAccessTier`; analysis evidence in
`analysis\insidedge-business\evidence\`, menus in `catalog-menus.csv`).

## Hard constraint: no database changes

No schema, table, column, index, stored procedure, data or migration changes in any database, including new
tables and EF migrations. All work is code only (API, portal, tests, docs). Consequences:
- Reuse the existing legacy tables and procedures as they are. If an entity seems to need a new column or table, stop and ask.
- Business Data Maintenance must read and write the same store the legacy app uses (found in phase 1), not a new table.
- Test and parity runs must not write to a shared or production database. See the open question in section 7.

## 1. Scope: what "remaining" means

The legacy Maintain module is menu 58 and its children (`catalog-menus.csv`). Every leaf maps to a route
under `/setup/...` in `ui/portal/src/app/pages/setup/setup.routes.ts`. That file has three tiers:

| Tier | Meaning | Count (approx.) |
|---|---|---|
| A. Dedicated component set | list + form dialog + api service + models + specs (matches the `frontend-entity-components` rule) | 26 routes (warehouses, warehouse-bins, manufacturers, vendors, employees, products, sites, trucks, labor-codes, roles, menus, operations, role-permissions, role-employee-association, employee-role-details, employee-login-activity, employee-phone-numbers, employee-skill-assignment, employee-sales-quota, zip-code-assignment, shift-templates, client-site-lookups, client-shipping-markup, automated-reports/client-inventory, automated-reports/client-receiving) |
| B. Per-table screen (`tables/<name>`) on the generic setup API | one screen component each, but still the generic `setup-record-dialog` / dynamic form | ~59 routes |
| C. Not in the portal at all | no route | see 1.2 |

**Decision needed from you (assumption used below):** "remaining entities" = every Maintain leaf that is
tier B or C. The frontend rule says each entity gets its own list, form dialog, API service and specs, so tier B
is converted to tier A. If you only want tier C, skip phase 3.

### 1.1 Tier B list (convert to dedicated sets), grouped by legacy menu

- Employees: employee-phone-types, employee-skills, employee-titles, employee-types, departments, credit-card-types (hidden in legacy: display N / active N)
- Labor: appointment-types, labor-classes, labor-types, labor-ticket-types, severity-levels
- Products: product-classes, inventory-tracking-codes, product-types, stocking-codes, packages
- Reference: billing-terms, billing-periods, service-types, comment-types, contact-types, countries, states, status-codes, reason-codes, offices, zones (Regions), contract-approvals, contract-coverages
- Circuits: carriers, carrier-pic-codes, circuit-interface-types, circuit-signaling-types, line-number-options, line-types
- Equipment: equipment-mountings (hidden in legacy)
- System/Programming: versions, app-resources, email-formats, product-market-value-factors, unit-cost-adjustments
- Vendors/Bins: vendor-types, bins
- Clients: client-account-types, client-billing-frequencies, client-billing-types, client-business-types
- Shipping: shipping-carriers, shipping-methods, ship-to-locations, ship-via, country-shipping-methods, country-shipping-requirements
- Payroll: compensation-types, holidays, payroll-schedules
- Field Technicians: activity-types (legacy "Prviate Activity Types", menu 177)
- Automated reports: client-inventory-levels, code-off, open-labor, project-status, shipped

### 1.2 Tier C (no portal route yet), checked against the legacy code
- **Business Data Maintenance** (menu 168, under Programming): in scope. Legacy form `XmlMaintenance`
  (`PresentationTier\Utilities\XmlMaintenance.cs`), opened from `MainForm.cs` line 1201. It is not a database
  table screen. It edits an XML dataset (`MainController.BusinessXmlData`, loaded by `LoginComponent.GetBusinessData`,
  saved by `LoginComponent.SaveBusinessXml`). Behaviour to reproduce: pick a node (table) from a dropdown, grid of
  DISPLAY_MEMBER / VALUE_MEMBER / SEQ_NUM / COMMENT, Add row, Add node (error "Enter Node Name."), save checks
  ("Please Enter Display Member in row n", "Please Enter Value Member in row n"), confirm text "You are about to change
  the sensitive Business data required for the program...", success text "Business Data Saved". Needs a new API
  (read/save business XML) and a dedicated screen; locate where the XML is stored in phase 1.
- **Contract Sparing Methods** (menu 191, under Maintenance Contracts, which is under Programs, not Maintain): legacy form
  `MaintSparingInd` (`PresentationTier\MaintenanceContractRenewal\MaintSparingInd.cs`, opened by the generic
  `openForm`). It is not a code table. It searches contract tickets (Sparing Method, Coverage Code, Site State,
  Product ID, Order #, Ticket #, Client ID, contract) and updates the sparing method on the results with a from-date.
  It belongs to the Maintenance Contracts program group. **Decision: out of scope, moved to the contracts module.**
- **Preferences** (menu 75): not a Maintain screen. The menu row is its own parent (75 under 75), `MainForm.cs` has no handler for
  it, and no `Preferences` form exists in the PresentationTier (only the `UserPreferences` control in CustomControls
  and Field Nation API models). Orphaned menu row. **Decision: out of scope.**
- **Customize ToolBar** (menu 33) is out of scope (decided by the user).
- Anything found in phase 1 that the menu catalog does not show (forms opened from buttons, not from menus)

Hidden legacy menus (display_ind=N / active_ind=N: Carriers 11, Carrier Pic Codes 10, Corporate Credit Cards 31,
Equipment Mounting 45, Tools 115) are out of scope (decided by the user: only the visible Maintain menu).

## 2. Phase 1: legacy discovery (one record per entity, before any code)

For each entity produce `docs/legacy-specs/<route>.md` from the legacy code (form, business class, DAL, procs):

- Form class and menu name; permission operation names (U/V/N behaviour).
- Fields: caption, control type, required, max length, default, enabled/disabled rules, tab order.
- Dropdown sources (proc/table, active filter, sort).
- Buttons and their rules: Add, Edit, Save, Cancel, Delete (many have none), Search/Filter, extra popups.
- Validation messages (exact text), duplicate-key rules, "in use" checks.
- Stored procedures called, parameters, and the audit columns written (`last_update_userid`, `last_update_dt`).
- Grid columns, default sort, paging, search behaviour.
- Behaviour on concurrent edit (`curr_timestamp`).

Method: use `evidence\code-procedure-references.csv`, `code-procedure-call-parameters.csv`, `procedure-table-access.csv`,
`columns.csv`, `primary-keys.csv`, `check-constraints.csv`, then read the form code for what the data cannot show.
This is read-only work and splits cleanly by menu group, so it can run in parallel.

## 3. Phase 2: server gaps
For each entity, compare the generic setup endpoint with the legacy spec. Add a dedicated validator, lookups
endpoint or custom rule only where the legacy has behaviour the generic service lacks (cascading dropdowns,
"cannot deactivate while in use", computed fields, sub-record dialogs). Legacy tables and procs are not changed.
Add Business Data Maintenance (and any entity found in phase 1) as a code-only endpoint; no new tables.

## 4. Phase 3: portal components (per entity)
Follow `.kiro/steering/frontend-entity-components.md`, folder `pages/setup/<route>/`:
`<route>-list`, `<route>-form-dialog`, extra popups, `<route>.models.ts`, `<route>-api.service.ts`, specs for
list, dialog and service. Register it in `SETUP_DEDICATED_ROUTES`, remove the tier B line, and delete the
now-unused `tables/<name>` screen. Reuse shared UI blocks, follow `ui/portal/AGENTS.md` (Tailwind tokens, dark mode,
logical RTL properties, `@if`/`@for`).

Order (small, regular tables first so the pattern is proven, then the complex ones):
1. Simple code/description tables (about 35 of them).
2. Tables with dropdowns or flags (service-types, reason-codes, status-codes, shipping-methods, countries, states, offices, zones).
3. Tables with sub-records or special popups (country-shipping-*, contract-*, holidays, payroll-schedules, automated-reports/*).
4. Tier C entities.

Done per entity = legacy spec checked off, API tests pass, UI specs pass, parity test (phase 5) green.

## 5. Phase 4: full-cycle test of the Maintain module

One scenario script per entity, executed the same way against both apps:

1. Open screen (permission V, permission U, permission N: menu visible/hidden, buttons enabled/disabled).
2. List: default sort, search, filters, paging, column values.
3. Add: valid record, each required field empty, max-length, duplicate key, bad format.
4. Edit: change each field, concurrent edit (stale `curr_timestamp`).
5. Delete/deactivate where legacy has it; verify there is no delete where legacy has none.
6. Dropdowns: contents, order, active-only filter.
7. Popups and sub-records.
8. Audit columns, `active_ind`, defaults written to the database.

Layers:
- **API tests** (xUnit, `tests/Acuative.InsideEdge.IntegrationTests`): per entity, against the test database chosen in section 7 (never a shared one). Assert response, validation messages, and resulting rows.
- **UI unit specs** (Karma/Jasmine): list, dialog, service.
- **UI end-to-end** (Playwright against the portal, `ui/portal/e2e`): the scenario script above.
- **Legacy side**: the same script run against the WinForms app with UI automation (FlaUI/WinAppDriver), or, where automation of a form is not practical, by calling the legacy business/DAL classes and stored procs directly with the same inputs.

## 6. Phase 5: parity comparison (identical testing and results)
- Both apps run against the test database chosen in section 7. Write scenarios run the legacy side and the new side one after the other from the same starting data (a rollback or a copy you provide resets it). I create no database and change no schema.
- Each scenario step records: UI outcome (message text, enabled/disabled, grid rows) and a database diff (rows and columns changed, audit columns normalised for user/time).
- A comparer fails the run when any step differs. Allowed differences are listed in `docs/maintain-parity-exceptions.md` with a reason (for example: new generic login errors, rowversion handling, no typed password stored).
- Output: per-entity parity report (pass/fail per step) and a total matrix. Maintain is complete only when the matrix has no unexplained differences.

## Decisions (user)
- Write scenarios run inside a transaction that is always rolled back (option b). Nothing is committed.
- The legacy app is available on this machine for UI automation.
- Goal: every Maintain entity matches legacy and the whole suite passes 100% with no backend or frontend errors.

## 7. Risks and open questions
- Legacy has no automated tests, so legacy "expected results" come from running it, not from existing assertions.
- WinForms/Telerik UI automation may not cover every form; the fallback is direct business-layer calls.
- With no database changes allowed, add/edit/delete scenarios cannot run against the shared database. Options: (a) you provide a
  separate throwaway copy that is yours to write to, (b) write scenarios run inside a transaction that is rolled back, (c) only
  read-only scenarios run against the real database. Which one? Credentials stay in user-secrets.
- Do hidden legacy menus need a portal screen?
- Tier B screens already work. Converting them to the dedicated pattern is your frontend rule; confirm that you want all of them converted, not only the missing ones.
- Legacy sort orders and message texts need to match, not just the field set.

## 8. Suggested milestones
1. Discovery specs for all Maintain leaves (phase 1).
2. Parity harness: scenario format, state reset per section 7, comparer, one pilot entity (e.g. `billing-terms`) end to end in both apps.
3. Tier B conversion in batches of about 8 entities, each with parity green.
4. Tier C entities.
5. Full-module run and parity report sign-off.
