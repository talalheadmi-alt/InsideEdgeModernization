# Branch A: Maintain > Employees and Maintain > Labor

Worktree `.worktrees/mp-a`, branch `maintain-parity-a` (from `maintain-parity` at 3954ea0, FEAT-001).

## Screens

Converted from the generic setup table to dedicated component sets (list, form dialog, models, API service, specs
for all three) under `ui/portal/src/app/pages/setup/<route>/{components,models,services}`:

| Menu | Route | Legacy |
|---|---|---|
| Department Codes | departments | GMF `department` |
| Employee Phone Types | employee-phone-types | GMF `emp_phone_type` |
| Employee Skill Codes | employee-skills | GMF `emp_skill_set` |
| Employee Title Codes | employee-titles | GMF `emp_title` |
| Employee Types | employee-types | GMF `emp_type` (Region / Dispatch Zone Required Ind default N) |
| Appointment Types | appointment-types | GMF `confirmed_apptmt` (Due Time default 00:00:00, 5020) |
| Labor Class Codes | labor-classes | GMF `labor_class` |
| Labor Code Types | labor-types | GMF `labor_type` |
| Labor Ticket Types | labor-ticket-types | GMF `order_labor_type` |
| Severity Levels | severity-levels | GMF `severity_level` (legacy column order, integer cells, alerts default Y) |

Each screen: legacy captions and column order, Last Updated By ("id - Last, First") and Last Update Dt, all rows
(active and inactive) in key order, key typed only on New, text upper case, `< > '` dropped from descriptions,
required (yellow) rules with message 5000, 5004 on save, 5005 duplicate, 20001 concurrency (with Reload), 119 for
other errors, 10001 Yes/No/Cancel on close with changes, title "(Update Permission)" / "(View Permission)",
View = read only, no New/Save; no Delete.

Already dedicated screens of the group (employees, employee-sales-quota, employee-skill-assignment,
employee-phone-numbers, labor-codes): spot-checked (menu names, no master delete, child deletes only where legacy
has them) and covered by their existing unit and integration tests; not re-audited line by line in this branch.

## Server changes

- `SetupCatalog`: the ten tables changed from `Soft` to `NoDelete` (one line each); the `MapDelete` and
  `DeleteAsync` handler removed from their ten endpoint files; ten `DELETE` lines removed from `RouteBaseline.txt`.
- `LastUpdateUserName` ([NotMapped]) added to the ten DTOs through new `IHasLastUpdateUserName`; filled by the read
  repositories in `Infrastructure/.../Setup/EmployeeLaborCodeTableReadRepositories.cs` (auto-registered by
  `AddOverrides`, no DI line).
- Appointment Types Due Time must be `hh:mm:ss` (attribute + validator, new resource `AppointmentDueTimeInvalid` =
  "Please Enter Valid Time.", `Contracts/AppointmentDueTime.cs`). Severity Resolve Minutes required (legacy yellow).

## Shared files touched

`ui/portal/src/app/pages/setup/setup.routes.ts` (10 lines removed from SETUP_SCREEN_ROUTES, 10 one-line entries
appended to SETUP_DEDICATED_ROUTES), `tests/.../RouteBaseline.txt` (10 DELETE lines removed), `SetupCatalog.cs`
(10 lines), `ErrorMessages.resx` / `.Designer.cs` (1 entry), `docs/maintain-parity-exceptions.md` (new section,
no table rows). Deleted `tables/<name>` components of the ten routes.

`ui/portal/src/app/pages/setup/tables/packages/packages.component.ts` was added: it was never committed (the
repository `.gitignore` ignores `packages/` folders) although `setup.routes.ts` imports it, so `npm run build` failed
on a clean checkout. Identical to the copy in the main checkout; force-added. The products branch can replace it.

## Parity tests

`tests/Acuative.InsideEdge.IntegrationTests/Parity/EmployeesLaborParityTests.cs`: for the ten screens in one
rollback-only transaction: read (legacy read query from the legacy source vs GET list: keys, order, description,
active, Last Updated By), add (legacy INSERT vs POST), edit (legacy UPDATE vs PUT), stale edit (both refuse). DB
fingerprint before = after. All steps pass; no exception rows needed.

## Decisions

- Legacy defects of this group: none of the four listed open decisions apply. The Labor Codes tax-code fallback
  (discovery 18.1) was not copied (existing screen unchanged).
- Message 5000 in a single-record dialog names row 1. Close prompt: Yes saves, No discards, Esc/outside = Cancel.
- Delete removed from the API for these ten tables (legacy has none).
- Severity Level Id limited to 0-255 in the dialog (tinyint).
