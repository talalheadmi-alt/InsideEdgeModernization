# Branch B: Products, Manufacturers, Packages

Worktree `.worktrees/mp-b`, branch `maintain-parity-b` (from `maintain-parity` after FEAT-001). Local commits only.

## Screens done
- **Packages** (menu 72, generic grid, table `package`): converted from tier B `tables/packages` (that component was
  never committed: `packages/` is in the root `.gitignore`, only `setup.routes.ts` referenced it) to the dedicated set
  `ui/portal/src/app/pages/setup/packages/{components,models,services}`: list, form dialog, specs. Legacy columns and captions,
  SQL_ALL_PACKAGE order (package_cd), Package Cd required and locked after save, Package Desc optional, both prices
  required (11.2), Active Ind default Y, Comments read-only and edited in the "Edit Comments" popup (255), no delete,
  View mode read-only. Messages 5000/5004/5005/20001/119/10001 with the app_error_msg texts. Server: `PackageDto`
  got `LastUpdateUserName` and a new `PackageReadRepository` fills it (legacy "id - Last, First").
- **Manufacturers**: existing dedicated set aligned with the legacy form. Messages 10 (control Tags), 8032, 827, 5 (GL
  code), "Manufacturer Record Saved.", "Manufacturer save failed" for a stale row; caption "Manuf Extention"; Close
  asks 10001 Yes/No/Cancel (Yes saves first). Server text `ManufacturerGlCodeInvalid` = legacy 5.
- **Products**: existing dedicated set aligned. Legacy messages 10, 10+"should not be less than 2 char", 20517, 2037,
  2030, 11, 2034, 2047, 20001, 119, search 3039/2027/2038/2039, 10001 on Close. Comments made read-only with the
  "Add Comments" popup ("Product Maintenance Comments", 255), as legacy. Server message texts (resx + tools/messages/products.txt)
  set to the app_error_msg texts (product, component popup and internal comments popup messages).

## Parity tests (rollback-only, `tests/Acuative.InsideEdge.IntegrationTests/Parity/ProductGroupParityTests.cs`)
- Packages: list (legacy SQL_ALL_PACKAGE vs API, values and order), add, duplicate, edit (desc cleared -> NULL), stale edit.
- Manufacturers: add and edit vs `usp_i_u_manufacturer` (same parameters as ManufacturerComponent), stale edit.
- Products: add, duplicate (proc returns 2), edit plus the `prod_chg` audit row vs `usp_i_u_product`, stale edit.
- Server and portal message texts vs `dbo.app_error_msg` (read-only SELECT).
- Each test checks the table fingerprints before and after (no commit).

## Shared files touched
- `ui/portal/src/app/pages/setup/setup.routes.ts`: removed the `packages` line from SETUP_SCREEN_ROUTES, added one line to SETUP_DEDICATED_ROUTES.
- New shared helpers: `shared/utils/pending-changes-prompt.ts` (legacy 10001/10003 Yes/No/Cancel), `shared/components/ui/comments-popup/` (legacy comments popup).
- `ErrorMessages.resx` / `.Designer.cs`: values only (no keys added or removed), synced with `tools/messages/products.txt`.
  `ManufacturerGlCodeInvalid` is not in a tools/messages file; it was edited in resx directly (value only).
- `docs/maintain-parity-exceptions.md`: 3 legacy behaviours kept on purpose.
- Tests updated for the legacy texts: ProductEndpointTests, ProductComponentServiceTests, MaintainScreenEndpointTests, ManufacturerServiceTests.
- No RouteBaseline, SetupCatalog or DI change (the read repository is registered automatically).

## Decisions
- Message texts are the exact app_error_msg texts (read-only SELECT, allowed by the user decision). Grid message 5000
  drops the row number (a one-record dialog has no grid row).
- Legacy behaviour kept (listed in the exceptions file): Products update requires Maintenance Tax Code, insert does not;
  Package Desc optional; Manufacturer stale save shows "Manufacturer save failed".
- `ui/portal/node_modules` in the worktree is a junction to the main checkout's node_modules (same package-lock); no install.

## Results (commit e12a10d on maintain-parity-b)
- dotnet build: 0 errors. dotnet test: UnitTests 737/738 (only the known NamingGuardTests failure), IntegrationTests 207/207 (5 new parity tests).
- Portal: ng build ok; ng test 72/72 on three consecutive runs (random spec order), no warnings or console errors.
- Another session also edited this worktree during the step: it removed the Packages DELETE route (PackageEndpoints,
  SetupCatalog, RouteBaseline) and added `!ui/portal/src/app/pages/setup/packages/` to .gitignore. Both are kept and
  committed. Its artifacts (`vb-*.txt`, `verify-b.cmd`) stay untracked and are not committed.
