# Implementation Plan

## Overview

Rename abbreviated backend identifiers and the matching JSON and portal names to full English words, without changing the database.

## Tasks

- [x] 1. Write the exploration test (fails on unfixed code)
  - [x] 1.1 Inventory identifiers and write the abbreviation map
    - Scan type, member and file names in `src/**` and field names in `ui/portal/src/**`
    - Record the reviewed map and allow-list, resolving ambiguous tokens (`Dt`, `Req`, `Cd`) per property
    - _Requirements: 1.1, 1.2, 1.3, 2.3_
  - [x] 1.2 Write the naming guard architecture test
    - Fail when a type, member or file name contains a map token that is not in the allow-list
    - Run it on unfixed code and confirm it lists `VndrType`, `WhseBin`, `VndrTypeEndpoints` and the other abbreviated names
    - _Requirements: 1.1, 1.2, 1.3, 2.1, 2.2, 2.3_

- [x] 2. Write preservation tests (pass on unfixed code)
  - [x] 2.1 Capture the database model baseline
    - Add a model-diff check that compares the EF Core model with `AppDbContextModelSnapshot` and reports no pending changes
    - _Requirements: 2.6, 3.1, 3.2, 3.3_
  - [x] 2.2 Capture endpoint and repository behavior
    - Add or confirm tests for sampled setup entities, including vendor types and warehouse bins: status codes, validation messages, permissions, row-version conflicts, and populated values from Dapper reads
    - Record the current route list and assert it is unchanged
    - _Requirements: 3.4, 3.5, 3.7_
  - [x] 2.3 Capture the JSON contract and portal baseline
    - Add contract tests (or an OpenAPI snapshot) for sampled DTOs and confirm the portal specs pass on the current names
    - _Requirements: 1.4, 1.5, 3.4_

- [x] 3. Checkpoint: exploration test fails, preservation tests pass
  - Ask the user if questions arise.

- [ ] 4. Implement the rename
  - [ ] 4.1 Rename Domain entities, properties and shared interfaces
    - `VndrType`→`VendorType`, `WhseBin`→`WarehouseBin`, `IHasActiveFlag.ActiveInd`, `IAuditableEntity.LastUpdateDt`, and the other mapped names
    - Rename files to match types
    - _Requirements: 2.1, 2.2, 2.3_
  - [ ] 4.2 Make column mappings explicit and update configurations
    - Keep `ToTable` and `HasColumnName` on every renamed property, including convention-mapped ones
    - Update keys such as `HasKey(e => new { e.WarehouseId, ... })`
    - Update the snapshot and migration designer files only for C# property references
    - _Requirements: 2.6, 3.1, 3.2, 3.3_
  - [ ] 4.3 Rename Application contracts, validators, services and catalog
    - DTOs, `Create*Request`, `Update*Request`, `*Validators`, `I*Service`, `*Service`, `SetupCatalog` entries, `LegacyMenus` constants
    - _Requirements: 2.1, 2.2, 2.3, 2.7_
  - [ ] 4.4 Rename Infrastructure repositories and Dapper result classes
    - Rename `*ReadRepository` and `WarehouseQueries` result classes, update SQL aliases (`AS WhseId` → `AS WarehouseId`), keep DB object names in SQL
    - Update `Persistence/Metadata` and `Persistence/Legacy` references
    - _Requirements: 2.3, 2.6, 3.1, 3.7_
  - [ ] 4.5 Rename WebApi endpoints and OpenAPI metadata
    - `VndrTypeEndpoints`→`VendorTypeEndpoints`, `WhseBinEndpoints`→`WarehouseBinEndpoints`, keep route segments
    - _Requirements: 2.1, 2.2, 2.4, 2.7, 3.4_
  - [ ] 4.6 Update existing C# tests to the new names
    - _Requirements: 2.8_
  - [ ] 4.7 Update the portal to the new JSON names
    - Replace hard-coded fields (`activeInd`, `lastUpdateDt`, `lastUpdateUserId` and renamed entity fields) in adapters, the record dialog, models and specs
    - Check `form-errors.ts` key mapping
    - _Requirements: 1.5, 2.5_

- [ ] 5. Verify the fix
  - [ ] 5.1 Exploration test now passes
    - Run the naming guard from task 1.2 and confirm it reports no abbreviated names
    - _Requirements: 2.1, 2.2, 2.3_
  - [ ] 5.2 Preservation tests still pass
    - Run tasks 2.1 to 2.3 checks and confirm the model diff is empty, routes are unchanged and behavior matches
    - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7, 3.8_
  - [ ] 5.3 Run regression and integration tests
    - Full `dotnet build` and `dotnet test`, portal `ng build` and `ng test`, and a smoke run of the vendor type and warehouse bin screens
    - _Requirements: 2.4, 2.5, 2.8_

- [ ] 6. Final checkpoint
  - Ensure all tests pass, ask the user if questions arise.

## Notes

- Tasks run in order. Each layer in task 4 must build before the next one starts.
- `Wharehouse` in the request is treated as a typo for `Warehouse`.
- No database migration is created. If the model diff is not empty, fix the column mapping instead of adding a migration.
