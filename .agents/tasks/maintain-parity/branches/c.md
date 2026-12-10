# Branch C: Vendors, Bin Locations, Warehouses, Trucks

Worktree `.worktrees/mp-c`, branch `maintain-parity-c` (from `maintain-parity` 3954ea0), commit 54538e1. Not pushed.

## Verification (commit 54538e1)
- `dotnet build Acuative.InsideEdge.slnx`: 0 errors.
- `dotnet test Acuative.InsideEdge.slnx`: IntegrationTests 206/206; UnitTests 737/738 (only the known NamingGuardTests failure, rename step pending).
- `npm run build`: succeeded. `npm test -- --watch=false --browsers=ChromeHeadless`: 53/53.

## Screens done
- **Warehouse Bin Locations** (`/setup/warehouse-bins`, menu `WareHouse Bin`): list rebuilt to the legacy flow. Header Warehouse Id (multi-column text: name, address, city, state, zip, id; active parent warehouses) and Rack, plus a Retrieve button. The grid is empty on open; Retrieve shows 111 "Please Enter Warehouse Id." / "Please Enter Rack." and 1042 "No Records found."; changing the warehouse or rack clears the grid; the grid lists active and inactive bins (search box and Active-only switch removed); captions Active Ind / Last Update Dt. New starts with the retrieved warehouse and rack; after Save the list re-retrieves the saved row's warehouse and rack. Dialog messages 5005, 20001, 5004 text. No delete (unchanged).
- **Vendors** (`/setup/vendors`): server messages 816 and 826 ("Please enter proper email address for Email ." / "Order Email ."), stale text "Vendor record already updated by another User. Please retrieve vendor record again". Save writes NULL to `vndr_phone_ext` like the legacy proc (defect kept); Entered Date stays the server date.
- **Warehouses** (`/setup/warehouses`): server and portal messages 507, 521, 522, 525, 20005, 511 (parent confirmation), 524 (saved), 20001.
- **Trucks** (`/setup/trucks`): server and portal messages 532/533/534 (required), 547, 561, 562, 563, 565, 540, 538, 551, 20003, 20001.

## Parity tests
`tests/Acuative.InsideEdge.IntegrationTests/Parity/VendorsWarehousesTrucksParityTests.cs` (rollback-only `RollbackScope`, DB fingerprint equal before/after):
- warehouse-bins: add, duplicate, edit, stale edit (legacy GenericMaintanceForm SQL vs API).
- vendors: edit, stale edit (usp_vendor_i_u_vendor_details vs PUT).
- warehouses: edit, stale edit (usp_i_u_save_warehouse vs PUT).
- trucks: edit, truck_chg history, stale edit (usp_Trucks_Save + usp_Trucks_AssignedTo vs PUT).
All 4 pass against the configured database. Portal specs added for the warehouse-bins list/dialog/service, the trucks/warehouses rules and the four API services.

## Shared files touched
- `src/Acuative.InsideEdge.Application/Common/Resources/ErrorMessages.resx` and `.Designer.cs`: texts of existing Warehouse*/Truck*/VendorProductOnlyHasEmployees keys changed to the legacy texts; one new key `VendorEmailInvalid`. (Edited by hand: these are existing keys, not `tools/messages` screen messages. Merge note: re-run `tools/Add-ErrorMessages.ps1` if the other branches regenerate the resx.)
- `docs/maintain-parity-exceptions.md`: three bullets under "Known legacy defects kept on purpose" (vendors, warehouse-bins, trucks).
- Not touched: setup.routes.ts, RouteBaseline.txt, SetupCatalog, DI registration (routes and endpoints already existed).

## Decisions
- Recommended options taken (recorded in context.json user_decisions, "Branch C").
- `tables/packages/packages.component.ts` is git-ignored; copied locally from the user checkout so the portal builds, not committed (Branch A force-adds it, Branch B supersedes it).
- Not done / UNKNOWN in legacy: Vendor Equipment popup, Truck Maintenance details beyond the existing dialog, Print; vendor and warehouse add parity (identity ids differ; edit covers the column mapping).
