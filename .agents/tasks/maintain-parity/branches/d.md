# Branch D: Maintain reference codes

Worktree `.worktrees/mp-d`, branch `maintain-parity-d`.

## Screens done (dedicated list + dialog + models + api service + specs each)
billing-terms, billing-periods, service-types, comment-types, contact-types, contract-approvals, contract-coverages,
countries, states, status-codes, reason-codes, offices, zones (Regions). All 13 left `SETUP_SCREEN_ROUTES`; their
`tables/<name>` components are deleted.

## Shared files touched
- `ui/portal/src/app/pages/setup/setup.routes.ts`: 13 `setupScreenRoute` lines removed, 13 one-line entries appended to `SETUP_DEDICATED_ROUTES`.
- `src/Acuative.InsideEdge.Application/Setup/Catalog/SetupCatalog.cs`: the 12 Soft entries of these tables set to `NoDelete`.
- `tests/Acuative.InsideEdge.IntegrationTests/RouteBaseline.txt`: 12 DELETE lines removed; 3 lookup GET lines added.
- `src/Acuative.InsideEdge.Infrastructure/DependencyInjection.cs`: one line (`IReferenceCodeQueries`).
- `docs/maintain-parity-exceptions.md`: 4 bullets under "Known legacy defects kept on purpose".
- `tables/packages/packages.component.ts` force-added (hidden by `.gitignore`, same as branch A; merge will see the same file).
- Unit tests `SetupMetadataServiceTests`, `SetupSchemaProviderTests`: countries now has no delete.

## New shared pieces (portal)
- `pages/setup/state/legacy-grid-rules.ts`: app_error_msg texts, BusinessData.xml lookups, legacy cell filters.
- `pages/setup/state/legacy-reference-screen.ts`: base list page / dialog / api classes the 13 sets extend (each set still has its own components, template, models, service).
- `pages/setup/state/legacy-reference-testing.ts`: spec helpers.

## Backend
- DTOs implement `IAuditedDto` (`lastUpdateUserName`, `[NotMapped]`), filled by `AuditNameReadRepository<T>` subclasses (Zone keeps the zone 11 filter).
- DELETE endpoints removed for the 12 tables (period already had none).
- Lookups: `GET /api/states/lookups/countries`, `/api/offices/lookups/warehouses`, `/api/contract-coverages/lookups/response-times`.
- Legacy save rules in the services (`Services/Setup/LegacyGridRules.cs`), not in the generated validators (SetupValidatorParityTests requires validators = attributes).

## Decisions (recorded in context.json user_decisions)
- No Delete anywhere; lists show all rows (Active only off by default); 5000 names row 1; 10001 Yes saves / No discards.
- Message texts from a read-only SELECT of `app_error_msg`.
- Country `phone_len` is a computed column, so the legacy New works; parity test asserts identical adds.
- Service Type add with blank ARS values and Reason Code edit with blank Ticket Type fail in legacy; refused the same way.
- Zone flags copied: open unchecked, untouched flag saved as NULL.
- Print not reproduced. Columns the legacy grid does not show are sent back unchanged on update.

## Tests
- Parity (`Parity/ReferenceCodesParityTests.cs`, rollback-only): add/edit/stale-edit for 12 screens, list counts for 13, dropdown sources, failing saves; DB snapshot unchanged.
- dotnet test: UnitTests 737/738 (only the known NamingGuardTests failure), IntegrationTests 217/217.
- Portal: build OK, 78/78 specs.
