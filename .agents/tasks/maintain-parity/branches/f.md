# Branch F: Shipping, Payroll and Field Technicians (worktree .worktrees/mp-f, branch maintain-parity-f)

## Screens done (dedicated component set each: list, form dialog, models, api service, specs)

| Route | Legacy menu_name | Notes |
|---|---|---|
| shipping-carriers | Ship Carrier Desc | Web Address max 25 + legacy isValidURL (8014, client and API). |
| shipping-methods | Ship Method | Carrier Cd dropdown = every carrier (`/lookups/carriers`); Carrier Cd, Markup %, Business Days required; Discount % read only, 0.00; Business Days 0-127 (5036). |
| ship-to-locations | Ship to Location | — |
| ship-via | Ship Via | Insert only (no PUT route, rows open read only). Contract Cd search from 3 letters (`/lookups/contracts`), picking fills Client Id; client without the contract = 5019 (API). |
| country-shipping-methods | Country Ship Method | Shipping Cd (every method) and Country (every country) dropdowns; Transit Days, Discount % required. |
| country-shipping-requirements | Country Shipping Requirement | Comments edited only in a Comments popup; duplicate Country + Line Item Num (5005, API). |
| compensation-types | Compensation | Compensation Amt required, default 0.00. |
| holidays | Holiday | Date range 01/01/1900-06/06/2079 (5033). |
| payroll-schedules | Payroll Schedule | Start/End/Pay date range (5033), End >= Start (5017), Payroll Num 0-127 (5036), W2 year (5030); Closed Ind asks 5014, no default (NULL on insert); Pay Date read only on edit. |
| activity-types | SchedActivityType | Title "Prviate Activity Types" (legacy spelling); comments_req sent back as read. |

Client Shipping Markup (menu 200) and Zip Code Assignment / Shift Template already had dedicated screens from earlier work; not changed.

All screens: legacy captions and column order, title suffix "(Update Permission)" / "(View Permission)", New + Reset, View = read-only dialog with no Save, 10001 on close with pending changes, 5000 / 5004 / 5005 / 20001 / 119 texts from app_error_msg, upper-case text, `<>'` dropped in description cells, no Delete.

## Server changes

- No DELETE on the 7 screens that had one (legacy has no Delete): endpoints removed, SetupCatalog Soft -> NoDelete.
- "Last Updated By" name on all 10 DTOs (`IAuditedDto` + `AuditNameReadRepository`, same files as branch D).
- Legacy save checks the generated validators do not have live in the services (`ValidateCreateAsync`/`ValidateUpdateAsync`) with `ShippingPayrollRules`; contracts and generated validators are unchanged.
- New read-only lookups: `ShippingLookupEndpoints` + `IShippingLookupQueries` (parameterized SQL, SELECT only).

## Shared files touched (additive)

- `ui/portal/src/app/pages/setup/setup.routes.ts`: 10 `setupScreenRoute` lines removed, 10 entries appended after Shift Template.
- `tests/Acuative.InsideEdge.IntegrationTests/RouteBaseline.txt`: 7 DELETE lines removed, 6 lookup GET lines added.
- `src/Acuative.InsideEdge.Application/Setup/Catalog/SetupCatalog.cs`: 7 lines Soft -> NoDelete.
- `src/Acuative.InsideEdge.Infrastructure/DependencyInjection.cs`: one line (IShippingLookupQueries).
- `docs/maintain-parity-exceptions.md`: 6 "known legacy defects kept" bullets.
- Same-content files as branch D (merge: identical add): `Setup/Contracts/IAuditedDto.cs`, `Setup/Validators/LegacyGridRules.cs`, `Repositories/Setup/AuditNameReadRepository.cs` (D's copy also declares its own read repositories; mine are in `ShippingPayrollReadRepositories.cs`).
- 10 `ui/portal/src/app/pages/setup/tables/<route>` components deleted.

## Tests

- Parity (rollback only): `tests/Acuative.InsideEdge.IntegrationTests/Parity/ShippingPayrollParityTests.cs` - add/edit/stale edit/no delete per screen vs the legacy InsertUpdateRecords SQL, Ship Via add + 5019 + no update, Country Shipping Requirements duplicate, list counts, dropdown sources; DB snapshot equal before/after.
- Unit: `ShippingPayrollRulesTests`. Portal: 3-4 specs per screen.

## Decisions

- Legacy save checks put in services, not validators (validators are generated; SetupValidatorParityTests).
- Messages kept as constants (like branch D's LegacyGridRules), not in ErrorMessages.resx.
- Legacy defects kept and listed in docs/maintain-parity-exceptions.md (see above).
- Local note: `ui/portal/src/app/pages/setup/tables/packages/packages.component.ts` is git-ignored (`.gitignore` `packages/`), so a fresh worktree lacks it and the portal build fails; I copied it from the main checkout (not committed; branch A force-adds it).
- Known pre-existing failure kept: NamingGuardTests (rename step later, per user decision).
