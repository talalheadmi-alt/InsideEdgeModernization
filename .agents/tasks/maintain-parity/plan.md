# Implementation Plan

Source of truth for scope and rules: `C:\Users\talhadmi\source\repos\InsideEdgeModernization\docs\maintain-parity-plan.md` (uncommitted in the user's checkout; read it there, never copy it into a commit that the ff-merge could clobber). The work splits into five sequential FEATs (artifacts in this folder: `task.json`, `context.json`, `features/FEAT-00N.json`). Worktree: `C:\Users\talhadmi\source\repos\InsideEdgeModernization\.worktrees\maintain-parity`.

- [ ] 1. FEAT-001 Parity foundation: legacy specs, rollback-only test harness, comparer, report generators.
      Write `docs/legacy-specs/<route>.md` per in-scope entity (use discovery reports in `.agents/tasks/maintain-discovery/` when present, else read legacy code). Add a test-owned transaction fixture (always rolled back) next to `tests/Acuative.InsideEdge.IntegrationTests/ApiFactory.cs`, a comparer, and generators for `docs/maintain-parity-report.md` and `docs/maintain-parity-exceptions.md`. Ask the user (send_message warning) before adding FlaUI/Playwright packages.
      Files: docs/legacy-specs/*, tests/Acuative.InsideEdge.IntegrationTests/*, new parity folder under tests/
      Verify: `dotnet build Acuative.InsideEdge.slnx` and `dotnet test Acuative.InsideEdge.slnx` pass.

- [ ] 2. FEAT-002 Employees, Labor, Products, Vendors/Bins: convert tier-B tables and fix existing dedicated screens (depends on 1).
      Files: ui/portal/src/app/pages/setup/<route>/..., setup.routes.ts, API validators/lookups under src/Acuative.InsideEdge.Application/Setup, tests.
      Verify: `dotnet test Acuative.InsideEdge.slnx`; in ui/portal `npm run build` and `npm test -- --watch=false --browsers=ChromeHeadless`.

- [ ] 3. FEAT-003 Reference, Clients, Sites, Circuits tables (depends on 2 for the established pattern).
      Verify: same commands as item 2.

- [ ] 4. FEAT-004 System/Programming, Shipping, Payroll, Field Techs, Automated Reports tables, plus Business Data Maintenance (new code-only API reading/saving the legacy business XML store) (depends on 3).
      Verify: same commands as item 2.

- [ ] 5. FEAT-005 Full parity run and sign-off (depends on 1-4).
      Run API/rollback scenarios on both sides, run Playwright and legacy UI automation for non-committing steps, record DB before/after checksums, API-log and console-error checks; generate the report and exceptions file.
      Verify: full solution build and tests, `npm run build`, `npm test`, parity suite all green, DB checksums equal.

## Digest
- Build: `dotnet build Acuative.InsideEdge.slnx` (root of worktree). Tests: `dotnet test Acuative.InsideEdge.slnx` (projects tests/Acuative.InsideEdge.UnitTests, tests/Acuative.InsideEdge.IntegrationTests). Portal: `npm run build`, `npm test` in `ui/portal` (Karma/Jasmine). I did not run them; baseline unverified.
- `ui/portal/src/app/pages/setup/setup.routes.ts`: `SETUP_SCREEN_ROUTES` (~59 `setupScreenRoute(...)` lines, tier B, to remove as converted) and `SETUP_DEDICATED_ROUTES` (26 entries with `matcher: setupScreenMatcher(...)`, to extend). Dedicated pattern to copy: `pages/setup/manufacturers/{components,models,services}`.
- Existing integration tests: `tests/Acuative.InsideEdge.IntegrationTests/*EndpointTests.cs`, `SetupCatalogDriftTests.cs`, `RouteBaseline.txt` (update when routes are added).
- Discovery dir `.agents/tasks/maintain-discovery/` did not exist when planned.
- Worktree had no tracked docs/maintain-parity-plan.md; it exists only as untracked in the user checkout.
