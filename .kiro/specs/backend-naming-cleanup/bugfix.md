# Bugfix Requirements Document

## Introduction

Many backend names carry abbreviations copied from the legacy InsidEdge schema, for example `VndrType`, `VndrTypeEndpoints`, `WhseBin`, `WhseBinService` and properties such as `WhseId` and `WhseDesc`. They appear in C# types, file names, namespaces, properties, methods, DTOs, request models and the JSON contract. The portal in `ui/portal` consumes the same names. The names are hard to read and inconsistent with names that are already spelled out, such as `Warehouse`, `WarehouseDto` and the `vendor-types` route.

The fix renames abbreviated identifiers to full English words everywhere in the solution and in the portal that depends on the JSON contract. Database table and column names stay unchanged and are mapped explicitly, because the database is shared with the legacy system.

## Bug Analysis

### Current Behavior (Defect)

Abbreviated names are used in backend code and in the JSON contract.

1.1 WHEN a developer opens the Setup entities, services, validators, configurations, repositories and endpoints for vendor types THEN the system exposes abbreviated names such as `VndrType`, `IVndrTypeService`, `VndrTypeDto`, `CreateVndrTypeRequest` and `VndrTypeEndpoints`.
1.2 WHEN a developer opens the Setup artifacts for warehouse bins THEN the system exposes abbreviated names such as `WhseBin`, `IWhseBinService`, `WhseBinDto`, `WhseBinReadRepository` and `WhseBinEndpoints`.
1.3 WHEN other entities, properties or methods contain abbreviations such as `Whse`, `Vndr`, `Emp`, `Prod`, `Desc`, `Cd`, `Num`, `Ind`, `Addr` or `Acctng` THEN the system keeps those abbreviations in C# identifiers, file names and Dapper result classes (for example `WhseId`, `WhseDesc`, `VndrOrderInd`, `ParentWhseId`).
1.4 WHEN the API serializes DTOs and request models THEN the system emits JSON property names derived from the abbreviated C# property names.
1.5 WHEN the portal in `ui/portal` calls the API THEN the system reads and sends the abbreviated JSON property names in its models, forms and tests.
1.6 WHEN the legacy menu keys, setup catalog entries and OpenAPI metadata reference entities THEN the system references the abbreviated type names (for example `LegacyMenus.VndrType`, `LegacyMenus.WhseBin`).

### Expected Behavior (Correct)

All abbreviated identifiers use full English words, and the portal matches the new contract.

2.1 WHEN a developer opens the vendor type artifacts THEN the system SHALL name them `VendorType`, `IVendorTypeService`, `VendorTypeDto`, `CreateVendorTypeRequest`, `UpdateVendorTypeRequest`, `VendorTypeValidators`, `VendorTypeConfiguration` and `VendorTypeEndpoints`, with file names matching the type names.
2.2 WHEN a developer opens the warehouse bin artifacts THEN the system SHALL name them `WarehouseBin`, `IWarehouseBinService`, `WarehouseBinDto`, `CreateWarehouseBinRequest`, `UpdateWarehouseBinRequest`, `WarehouseBinValidators`, `WarehouseBinConfiguration`, `WarehouseBinReadRepository` and `WarehouseBinEndpoints`, with file names matching the type names.
2.3 WHEN any other C# type, file, property, method, parameter, local variable or Dapper result class uses an abbreviation THEN the system SHALL replace each abbreviation with its full English word using one agreed mapping applied consistently (for example `Whse`→`Warehouse`, `Vndr`→`Vendor`, `Desc`→`Description`, `Cd`→`Code`, `Num`→`Number`, `Ind`→`Indicator`, `Addr`→`Address`, `Acctng`→`Accounting`).
2.4 WHEN the API serializes DTOs and request models THEN the system SHALL emit camelCase JSON property names derived from the renamed C# properties (for example `warehouseId`, `warehouseDescription`).
2.5 WHEN the portal calls the API THEN the system SHALL use the renamed JSON property names in its models, forms, API services and spec files.
2.6 WHEN a renamed C# property or entity maps to an existing database object THEN the system SHALL map it explicitly to the unchanged table or column name so that no schema change is produced.
2.7 WHEN legacy menu keys, the setup catalog and OpenAPI metadata reference renamed entities THEN the system SHALL reference the new type names, while the REST route segments (for example `vendor-types`, `warehouse-bins`) stay as they are.
2.8 WHEN the solution and the portal are built and their tests run THEN the system SHALL compile with no references to the old names and SHALL pass all existing tests after test code is updated to the new names.

### Unchanged Behavior (Regression Prevention)

3.1 WHEN the database is queried or updated THEN the system SHALL CONTINUE TO use the existing table and column names (for example `dbo.whse_bin`, `whse_id`, `vndr_order_ind`).
3.2 WHEN the EF Core model is compared with the current model snapshot THEN the system SHALL CONTINUE TO produce no schema change, so no new migration is required for the rename.
3.3 WHEN existing migration files are applied THEN the system SHALL CONTINUE TO run them unmodified in behavior, with only C# type or property references updated where they fail to compile.
3.4 WHEN a client calls an existing setup endpoint THEN the system SHALL CONTINUE TO return the same data, status codes, validation messages, permission checks and row-version concurrency behavior, and the REST route paths SHALL CONTINUE TO be unchanged.
3.5 WHEN a field is persisted or read THEN the system SHALL CONTINUE TO preserve values, defaults, required rules and `char`/`varchar` handling for every renamed property.
3.6 WHEN names are already spelled out in full (for example `Warehouse`, `WarehouseDto`, `Country`) THEN the system SHALL CONTINUE TO keep them unchanged.
3.7 WHEN legacy-sourced strings appear, such as database object names inside raw SQL, legacy menu captions and user-facing text, THEN the system SHALL CONTINUE TO keep them as they are, except for C# aliases such as `AS WhseId` that must match renamed result classes.
3.8 WHEN files under `backup/` or generated folders (`bin`, `obj`) are present THEN the system SHALL CONTINUE TO leave them untouched.
