# Bugfix Design: Backend Naming Cleanup

## Overview

Backend identifiers still use legacy abbreviations (`VndrType`, `WhseBin`, `WhseId`, `ActiveInd`, `LastUpdateDt`, `CompDesc`, `EmpTypeCd`). The fix replaces each abbreviation with a full English word in C# code, file names, the JSON contract and the portal, and leaves the database untouched.

Key decisions:

- **One abbreviation map, applied mechanically.** A single token map drives every rename, so `Whse` is always `Warehouse`.
- **Semantic renames, not text replace.** Types, files, properties and methods are renamed with Roslyn-aware tooling so references, namespaces and `nameof` usages update together. Text replacement is limited to string literals that must match renamed members (Dapper aliases, portal field names).
- **Database stays as is.** Every renamed property keeps an explicit `HasColumnName(...)` / `ToTable(...)`. No migration is added.
- **JSON contract changes with the property names.** The portal is updated in the same change. REST route segments (`vendor-types`, `warehouse-bins`) do not change.
- **Spelling.** The requested `Wharehouse` is treated as a typo. The target word is `Warehouse`.
- **Scope exclusions.** `backup/`, `bin/`, `obj/` and `logs/` are not touched. Names already spelled out (`Warehouse`, `Country`, `CountryCode`) are not touched.

## Glossary

- **Bug_Condition (C)**: An identifier, file name, JSON property or portal field name contains a legacy abbreviation from the map.
- **Property (P)**: The same element uses the full English word, and its database mapping is unchanged.
- **Preservation**: Database object names, REST routes, data, validation, permissions and concurrency behavior stay as they are.
- **Abbreviation map**: The reviewed table of abbreviation to full word, with an allow-list of accepted exceptions (`Id`, `Gl`, `Po`, `Url`).
- **Model diff**: Comparison of the EF Core model with `AppDbContextModelSnapshot`. It must be empty after the fix.

## Bug Details

### Bug Condition

The bug shows up wherever a name is derived from the legacy schema without expansion. Examples: types `VndrType`, `WhseBin`, `VndrTypeEndpoints`, `WhseBinReadRepository`; properties `WhseId`, `ActiveInd`, `LastUpdateDt`, `ParentWhseId`; Dapper result classes with `WhseDesc`; `LegacyMenus.VndrType`; portal fields `activeInd`, `lastUpdateDt`.

```
FUNCTION isBugCondition(name)
  INPUT: name of a C# type, member, file, JSON property or portal field
  OUTPUT: boolean
  RETURN tokens(name) INTERSECT abbreviationMap.keys IS NOT EMPTY
         AND name NOT IN allowList
END FUNCTION
```

### Examples

- `VndrTypeEndpoints` should be `VendorTypeEndpoints`.
- `WhseBin` should be `WarehouseBin`, and `whseId` in JSON should be `warehouseId`.
- `ActiveInd` should be `ActiveIndicator`, and the portal check `record['activeInd']` should read `activeIndicator`.
- `Country` and `CountryCode` are already spelled out and stay unchanged.

## Expected Behavior

### Fix Checking

For every name where `isBugCondition` holds, the result contains the full word from the map (bugfix 2.1 to 2.5, 2.7). The renamed property maps to the same table and column (2.6). The solution and portal build and pass tests with no reference to the old names (2.8).

### Preservation Checking

For every element where `isBugCondition` does not hold, and for all database objects, routes, SQL object names, captions and request behavior, behavior and text are identical before and after (3.1 to 3.8). The model diff is empty.

## Hypothesized Root Cause

1. The entities, DTOs and endpoints were generated or ported directly from legacy table and column names, so each C# name is the column name converted to PascalCase.
2. Shared interfaces (`IHasActiveFlag.ActiveInd`, `IAuditableEntity.LastUpdateDt`) spread abbreviations into every Setup entity.
3. The portal's schema-driven screens hard-code a few field names (`activeInd`, `lastUpdateDt`, `lastUpdateUserId`), which tie it to the abbreviated JSON.
4. No rule or test enforces readable names, so new entities repeat the pattern.

## Fix Implementation

### Changes Required

```mermaid
flowchart LR
    Map[Abbreviation map] --> Domain[Domain entities and interfaces]
    Domain --> App[Application: DTOs, requests, validators, services, catalog]
    App --> Infra[Infrastructure: configurations, repositories, Dapper]
    Infra --> Web[WebApi: endpoints, OpenAPI]
    Web --> Portal[ui/portal models, adapters, specs]
    Infra --> Db[(Database: unchanged)]
```

1. **Abbreviation map.** Scan identifiers in `src/**` and `ui/portal/src/**`, then record the reviewed map. Initial entries:

   | Abbreviation | Full word | Abbreviation | Full word |
   |---|---|---|---|
   | `Whse` | `Warehouse` | `Vndr` | `Vendor` |
   | `Desc` | `Description` | `Cd` | `Code` |
   | `Num` | `Number` | `Ind` | `Indicator` |
   | `Addr` | `Address` | `Acctng` | `Accounting` |
   | `Emp` | `Employee` | `Prod` | `Product` |
   | `Dt` | `DateTime` or `Date`, chosen per property type | `Qty` | `Quantity` |
   | `Amt` | `Amount` | `Mfg` / `Mfr` | `Manufacturer` |
   | `Pct` | `Percent` | `Req` | `Required` or `Request`, chosen per meaning |

   Ambiguous tokens are resolved per property from the legacy column name before renaming starts.

2. **Domain.** Rename entities, properties and the shared interfaces. Update every `IEntityTypeConfiguration` so each property keeps an explicit column name, including convention-mapped ones.
3. **Application.** Rename DTOs, requests, validators, service interfaces and services, `SetupCatalog` entries and `LegacyMenus` constants. Rename files to match types.
4. **Infrastructure.** Rename configurations and repositories. Update Dapper result classes and SQL aliases (`AS WhseId` to `AS WarehouseId`). Update the schema metadata under `Persistence/Metadata`. Touch `AppDbContextModelSnapshot` and migration designer files only for C# property references.
5. **WebApi.** Rename endpoint classes and files (`VndrTypeEndpoints.cs` to `VendorTypeEndpoints.cs`, `WhseBinEndpoints.cs` to `WarehouseBinEndpoints.cs`) and OpenAPI metadata. Keep route segments.
6. **Portal.** Update hard-coded field names in adapters and the record dialog, plus models and specs, to the new camelCase names.
7. **Naming guard.** Add an architecture test that fails when a type, member or file name contains a map token that is not in the allow-list.

Order: Domain, Application, Infrastructure, WebApi, tests, portal. Each step builds before the next one starts.

## Testing Strategy

Property-based testing does not fit this change because it is a mechanical refactor with no new logic. The strategy uses exploration, preservation and integration tests, and no correctness-properties section is included for that reason.

### Exploration Test

Before the rename, write the naming guard test and run it on the unfixed code. It must fail and list the abbreviated names, which confirms the bug condition.

### Fix Checking

| Requirement | Verification |
|---|---|
| 2.1, 2.2, 2.3, 2.7 | Naming guard passes. Build has no references to old names. |
| 2.4 | Contract tests (or an OpenAPI snapshot) assert new camelCase names for sampled DTOs, including `VendorTypeDto` and `WarehouseBinDto`. |
| 2.5 | Portal unit tests use the new field names. `ng build` and `ng test` pass. |
| 2.6 | Model diff is empty. Repository integration tests read and write sample rows for `whse_bin` and `vndr_type` through the renamed properties. |
| 2.8 | Full solution build and `dotnet test` pass. |

### Preservation Checking

Before renaming, record observed behavior on unfixed code: model snapshot, endpoint responses for sampled setup entities (status codes, validation messages, permissions, row-version conflicts), and route list. After the rename, the same checks pass with only the property names mapped through the map.

| Requirement | Verification |
|---|---|
| 3.1, 3.2, 3.3 | Empty model diff. Migrations still compile and apply. |
| 3.4, 3.5 | Existing endpoint and repository tests pass with renamed names only. Route list is identical. |
| 3.6, 3.7, 3.8 | Diff review: spelled-out names, raw SQL object names, captions and `backup/` unchanged. |

### Integration Tests

- Dapper alias coverage: repository tests assert that renamed result classes are populated (a missed alias returns defaults and compiles).
- End-to-end smoke of the vendor type and warehouse bin screens through the portal against the API.

## Error Handling

- **Silent column drift.** A convention-mapped property would change its column name after a rename. The model-diff check catches this.
- **Dapper aliases.** A missed alias gives default values without a compile error, so aliases are covered by the repository tests above.
- **Problem-details keys.** Validators and `form-errors.ts` derive error keys from property names. They are updated together and covered by dialog tests.
- **Other API clients.** The portal is the only known consumer. The JSON change is breaking for any other client and is noted in the change description.
- **Half-renamed state.** Each layer is fixed to build before the next layer starts.
