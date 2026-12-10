# Branch E (maintain-parity-e): status

Status: NOT DONE. No code was changed and nothing was committed in `.worktrees\mp-e`. Only investigation was finished.

## Screens done
None.

## Shared files touched
None.

## Findings for whoever continues

Scope: 21 tables (billing-terms, billing-periods, service-types, comment-types, contact-types, contract-approvals,
contract-coverages, countries, states, status-codes, reason-codes, offices, zones, client-account-types,
client-billing-frequencies, client-billing-types, client-business-types, circuit-interface-types,
circuit-signaling-types, line-number-options, line-types) plus the existing screens sites and client-site-lookups.

- Field, caption, required, max-length and default rules per screen: discovery report 03 sections 3 to 6 and report 04
  sections 4.2 to 4.5 (circuit and line screens). Message texts are in `docs/legacy-specs/_generic-maintenance-form.md`.
- The generic API (`/api/{route}`, `SetupCatalog`) already serves all 21 tables. Key order for composite keys:
  billing-periods `{periodMo}/{periodYr}`, status-codes `{statusCd}/{statusTypeInd}`,
  reason-codes `{reasonCd}/{reasonCdType}`, circuit-interface-types `{connectorTypeCd}/{interfaceTypeCd}`.
  Zones key is `zoneId`, countries `countryCode`, states `stateCode`.
- The generic DTOs return only `lastUpdateUserId`, not the "id - Last, First" name that legacy shows. Showing the name
  needs a change in the generic read path (or a per-entity DTO field).
- Update requests overwrite columns that the legacy grid does not show (for example service-types TaxCdType,
  countries PhoneCode, reason-codes subcategory). A PUT must send the loaded record's hidden values back.
- Dedicated pattern to copy: `ui/portal/src/app/pages/setup/manufacturers` (list, form dialog, api service, models).
  No `*.spec.ts` exists under `pages/setup` yet.
- Dedicated routes are matched before `SETUP_SCREEN_ROUTES`, so a new dedicated route wins even before the old
  `tables/<name>` line is removed.
- No lookup exists for `response_time` (contract-coverages Response Time) or an office's parent warehouse list.
- `ui/portal/node_modules` is absent in the worktree. `npm ci --prefix <worktree>\ui\portal` is needed before the
  portal build and tests.

## Decisions taken
None recorded in context.json.

## Orchestrator correction (read first)
Branch D (commit a1393d3, `d.md`) already covered billing-terms, billing-periods, service-types, comment-types,
contact-types, contract-approvals, contract-coverages, countries, states, status-codes, reason-codes, offices, zones.
Do NOT redo them. Remaining for E: client-account-types, client-billing-frequencies, client-billing-types,
client-business-types, circuit-interface-types, circuit-signaling-types, line-number-options, line-types,
plus fixes to the existing sites and client-site-lookups screens.

## Blocker
The task is too large to finish reliably in one pass in this session (about 21 new component sets, parity tests, fixes
to Sites and Client Site Lookups, then four full builds and test runs). The shell tool also returned empty output
and a working directory that belonged to other agents' worktrees. Splitting branch E into smaller assignments
(for example Reference tables, Clients and Circuits, Sites) is recommended.
