# Implementation Plan: EF Core LINQ conversion of the setup data-access layer

Scope, decisions, safety net and DONE WHEN are in the task brief (workflow step prompt). This plan sequences the work and
fixes the conversion rules so no item is left to choose. DapperReadRepository.cs and LookupReader.cs stay unchanged (open
decision, no answer relayed). Nothing is committed, stashed, reset or reverted.

## Commands (all from c:\Users\talal\source\repos\InsideEdge; one build or test run at a time)

`K` = C:\Users\talal\AppData\Local\Temp\claude\s\070753684589\scratchpad\k

- Build: `%K%\t.cmd build` (summary in `%K%\sum-build.txt`, full log `%K%\out-build.txt`), or `dotnet build Acuative.InsideEdge.slnx`.
- Unit tests without database: `%K%\t.cmd unit "<filter>"` (output `%K%\out-unit.txt`).
- Database (parity) compare: `%K%\t.cmd db "<filter>"` (output `%K%\out-db.txt`).
- Database record (ONLY for tests whose code is not converted yet): `%K%\t.cmd record "<filter>"`.
- SQL baseline re-record: `%K%\t.cmd baseline "<filter>"`, then review `git diff -- tests/Acuative.InsideEdge.UnitTests/Infrastructure/Sql/Baselines`.
- Schema baseline: `cmd /c "set INSIDEEDGE_UPDATE_SCHEMA_BASELINE=1&& dotnet test tests\Acuative.InsideEdge.UnitTests --no-build --filter FullyQualifiedName~DatabaseModelBaselineTests"`.
- Integration: `%K%\t.cmd integ`. Full: `dotnet test Acuative.InsideEdge.slnx`.
- Filters: `FullyQualifiedName~Acuative.InsideEdge.UnitTests.Infrastructure.Sql.<Class>` (e.g. `...Sql.TruckQueries` matches the SqlTests and DatabaseTests of TruckQueries); `FullyQualifiedName~WriteParityDatabaseTests.Truck` for one write scenario.

## Conversion rules (decided; apply to every class)

R1 Reads become LINQ over mapped entities, projected into the existing DTOs, no tracking. Mapping of constructs:
RTRIM(x) -> `x.TrimEnd()`; ISNULL(x, '') -> `x ?? ""`; NULLIF(RTRIM(x), '') -> conditional on `x.TrimEnd() == ""`;
CONVERT(varchar(11), id) -> `id.ToString()`; `LIKE @p ESCAPE '\'` -> `EF.Functions.Like(col, pattern, "\\")` with the class's
existing EscapeLike; OUTER APPLY TOP (1) ... ORDER BY -> correlated `.Where().OrderBy().Select().FirstOrDefault()`;
OFFSET/FETCH -> Skip/Take after the same total order; COUNT(*) > 0 -> AnyAsync; `IN @ids` -> `ids.Contains(x)`; the sort
dictionaries of column strings -> dictionaries of key selectors applied with OrderBy/ThenBy, same defaults and tie-breakers;
TOP (@take) ORDER BY CASE -> `OrderBy(c => c.ClientId == clientId ? 0 : 1).ThenBy(..).Take(take)`; dbo.f_concat -> a mapped
`[DbFunction("f_concat", "dbo")]` static method; the LoginActivity CROSS APPLY (VALUES) unpivot -> `Concat` (UNION ALL) of one
projection per VALUES row, then the same order and paging. A SQL string concatenation that yields NULL when a part is NULL
(`ISNULL(' - ' + RTRIM(u.last) + ', ' + RTRIM(u.first), '')`) is written as an explicit `u == null ? "" : ...` conditional,
because EF wraps nullable concatenation parts in COALESCE. Keep each RTRIM/no-RTRIM exactly as the current SQL has it.
R2 UPDATE/DELETE become `ExecuteUpdateAsync`/`ExecuteDeleteAsync` with the same WHERE (row version as `e.RowVersion == rowVersion`),
the same SET list, `DateTime.Now` inside SetProperty where the SQL writes GETDATE() (EF sends GETDATE()), the user id passed to the
method, and the returned row count used exactly as the current code uses Dapper's.
R3 INSERT becomes `Add` + `SaveChangesAsync` through one helper (`LegacyInsert.AddAndSaveAsync`, item 4) that detaches the entry
after success or failure, so a failed insert is never retried by a later SaveChanges. New entity classes do NOT implement
IAuditableEntity (AuditInterceptor must not overwrite the passed user id and dates). A column the current INSERT leaves out is
not mapped, or is mapped with `HasDefaultValueSql(<default from meta.json>)` and left unset (nullable CLR type when 0/'' is a
real value). A column written with GETDATE() is converted only when its database default is getdate() (map
`HasDefaultValueSql("getdate()")`, leave unset); otherwise that INSERT stays SQL (R4). Every table EF writes that has an enabled
trigger declares `table.HasTrigger("<name>")`. An identity is read from the entity after the save (replaces SCOPE_IDENTITY).
NULLIF(@x, 0)/NULLIF(@x, '') -> null set in C#. Where the current method translates SqlException numbers (Translate), add the
same translation for DbUpdateException with `SqlServerErrors.IsDuplicateKey`/`IsConstraintViolation`.
R4 Stays SQL, as a `private const string` in the class with a one-line reason comment, run through IDapperContext as today:
every stored-procedure call (unchanged byte for byte); LaborRates SaveRate (UPDLOCK, HOLDLOCK upsert); Trucks InsertMaintenance
and UpdateMaintenance (locked MaintenanceTime read and database-clock key); EmployeeSalesQuotas UpdateCommissionPayable (OUTPUT INTO
count under the employee trigger); AutomatedReports SelectAppLookup (TRY_CAST); ProductQueries' `WITH (UPDLOCK, HOLDLOCK)` check;
any INSERT ruled out by R3; any other statement whose LINQ form fails its parity test after one fix attempt. Each one is recorded
in the FEAT findings with its reason (feeds the final report).
R5 Parameters: map every column with its exact HasColumnType/HasMaxLength/IsUnicode(false)/IsFixedLength so EF sends varchar/char
parameters like the current DbString ones. Stored-procedure parameter code is not touched.
R6 Each converted class takes `AppDbContext` in its constructor (and keeps `IDapperContext` only if R4 SQL remains). DI
registrations resolve by constructor; update only test factories (`new X(db.Dapper, db.Context)`, SqlTests through the
`RunAsync(scenario, (dapper, context) => ...)` overload).

## Items

- [ ] 1. Make the unit test project build and put every database test class in LocalDatabaseCollection.
      Fix compile errors in WriteParityDatabaseTests.cs / LocalDatabase.cs without changing scenario semantics; run
      `node %K%\collection.js` (or add `[Collection(LocalDatabaseCollection.Name)]` by hand) on the 13 *DatabaseTests classes.
      Files: tests\...\Infrastructure\Sql\WriteParityDatabaseTests.cs, LocalDatabase.cs, the 13 *QueriesDatabaseTests.cs
      Verify: `t.cmd build` 0 errors 0 warnings; `t.cmd db "FullyQualifiedName~Acuative.InsideEdge.UnitTests.Infrastructure.Sql&FullyQualifiedName!~WriteParity"` passes 58 of 58 (unchanged recordings).

- [ ] 2. Record the write snapshots from the current (unconverted) code and prove they are stable.
      `t.cmd record "FullyQualifiedName~WriteParityDatabaseTests"`, then `t.cmd db` with the same filter must pass. A scenario that
      differs between two runs is made stable in the test (not in production code) and re-recorded. Copy the new
      `%LOCALAPPDATA%\InsideEdge\parity-snapshots\*Writes.json` to scratchpad\phase0\snapshots. Never record the 13 existing read tests.
      Files: none in src (test fixes only if unstable)
      Verify: second `t.cmd db "FullyQualifiedName~WriteParityDatabaseTests"` passes 5 of 5.

- [ ] 3. Add read and write database tests for VendorQueries, SecurityQueries, EmployeeQueries, ProductQueries,
      ZipCodeAssignmentQueries and SiteQueries, record them from the current code, and prove them stable.
      One `<Class>DatabaseTests.cs` per class (reads: every public read method, inputs picked by plain lookups, list sort keys
      and filters like TruckQueriesDatabaseTests) and one write test per class in a new `InlineWriteParityDatabaseTests.cs`
      (every non-procedure write, with stale-version, duplicate-key and "again" scenarios, rows read back with
      ReadRowsAsync, outcomes with AddOutcomeAsync, like WriteParityDatabaseTests). All in LocalDatabaseCollection.
      Files: tests\...\Infrastructure\Sql\{Vendor,Security,Employee,Product,ZipCodeAssignment,Site}QueriesDatabaseTests.cs, InlineWriteParityDatabaseTests.cs
      Verify: `t.cmd record` with a filter naming only the new classes, then `t.cmd db` same filter passes; back up the new snapshots.

- [ ] 4. Add the EF mappings, the f_concat function, the insert helper and the empty migration.
      For each legacy table/view used by the statements in scope (scratchpad\k\sql\*.txt and the six classes' inline SQL)
      that no configuration maps yet: entity in Persistence\Legacy\Legacy<Name>.cs, configuration in
      Configurations\Legacy\Legacy<Name>Configuration.cs, pattern of LegacyEmployeePhone (ExcludeFromMigrations, exact column
      types from scratchpad\map\meta.json, keys, identity, curr_timestamp as IsRowVersion, defaults and HasTrigger per R3).
      Tables already mapped by generated Domain\Setup entities (cc_ship_method, ship_method, vendor, warehouse, emp_type, carrier, ...)
      are used as they are: no second entity type on the same table, no edit to generated files. dbo.employee: add the needed
      columns (and RowVersion) to LegacyEmployee/LegacyEmployeeConfiguration. Keyless tables get the logical key the current
      WHERE uses (precedent CcShipMethodConfiguration). Register f_concat with `modelBuilder.HasDbFunction` in AppDbContext.
      Add `Persistence\LegacyInsert.cs` (R3 helper). Then `dotnet ef migrations add LegacyQueryMappings --project src\Acuative.InsideEdge.Infrastructure --startup-project src\Acuative.InsideEdge.Infrastructure --output-dir Persistence\Migrations`;
      if its id sorts before 20261208141059, rename files, `[Migration]` id and class to `20261208150000_LegacyQueryMappings`
      (class `_20261208150000_LegacyQueryMappings`, like the precedent). Up and Down must be empty; never `database update`.
      Regenerate DatabaseSchemaBaseline.txt. Names checked against .kiro\specs\backend-naming-cleanup\abbreviation-map.md.
      Files: src\Acuative.InsideEdge.Infrastructure\Persistence\Legacy\*.cs, Configurations\Legacy\*.cs, AppDbContext.cs, LegacyInsert.cs, Migrations\*LegacyQueryMappings*.cs, Migrations\AppDbContextModelSnapshot.cs, tests\...\Infrastructure\DatabaseSchemaBaseline.txt
      Verify: build 0/0; `t.cmd unit "FullyQualifiedName~DatabaseModelBaselineTests"` passes; `t.cmd db "FullyQualifiedName~Acuative.InsideEdge.UnitTests.Infrastructure.Sql"` still passes (no class changed yet); NamingGuardTests list has no new name.

- [ ] 5. Convert the read-only .sql classes (depends on 4): AutomatedReportQueries (SelectAppLookup stays SQL, R4), ClientNames
      (LoadAsync takes AppDbContext; update its callers), ClientSiteLookupQueries, EmployeeSearchQueries, LaborCodeQueries,
      WarehouseQueries, EmployeePhoneQueries, EmployeeSkillQueries, LoginActivityQueries. Per class: convert, delete its
      Persistence\Sql\<Folder> files, update test factories, build, `t.cmd db` for the class (must pass against the original
      recordings), `t.cmd baseline` then `t.cmd unit` for its SqlTests and review the baseline diff (varchar/char parameter types,
      same filters and order). Names/ folder goes with ClientNames.
      Files: the 9 classes in Persistence\Repositories\Setup, CcShipMethodReadRepository.cs (ClientNames call only), Sql\{AutomatedReports,ClientSiteLookups,EmployeeSearch,LaborCodes,Warehouses,EmployeePhones,EmployeeSkills,LoginActivity,Names}, their *SqlTests/*DatabaseTests and Baselines
      Verify: build 0/0; `t.cmd db` per class passes; their SqlTests pass.

- [ ] 6. Convert the .sql classes with writes (depends on 4, 2): CcShipMethodQueries + CcShipMethodReadRepository (own statements
      only; it keeps inheriting DapperReadRepository), EmployeeSalesQuotaQueries (UpdateCommissionPayable stays SQL), LaborRateQueries
      (SaveRate stays SQL; CopyRates per R2/R3, or SQL if cc_labor_rates.last_update_dt has no getdate default), ShiftTemplateQueries,
      TruckQueries (InsertMaintenance/UpdateMaintenance stay SQL). Then delete Persistence\Sql (all remaining .sql and SqlScripts.cs),
      the None/EmbeddedResource items in the Infrastructure csproj, and SqlScriptsTests.cs. If the ShiftTemplate "sort by employee
      id" scenario stops failing with SQL error 169, leave the recording unchanged and record it as a finding for the user.
      Files: the 6 classes, Acuative.InsideEdge.Infrastructure.csproj, Persistence\Sql\**, tests\...\Sql\SqlScriptsTests.cs, their tests and Baselines
      Verify: build 0/0; `t.cmd db` per class and `t.cmd db "FullyQualifiedName~WriteParityDatabaseTests"` pass; SqlTests pass.

- [ ] 7. Convert the inline SQL of VendorQueries, SecurityQueries and EmployeeQueries (depends on 3, 4). Procedure calls stay.
      Files: those 3 classes, their DatabaseTests factories
      Verify: build 0/0; `t.cmd db` for the 3 read classes and their InlineWriteParity scenarios pass.

- [ ] 8. Convert the inline SQL of ProductQueries, ZipCodeAssignmentQueries and SiteQueries (depends on 3, 4). usp_i_u_product,
      usp_site, usp_site_comments and the UPDLOCK check stay SQL.
      Files: those 3 classes, their DatabaseTests factories
      Verify: build 0/0; `t.cmd db` for the 3 classes and their InlineWriteParity scenarios pass.

- [ ] 9. Integration and report: `dotnet build Acuative.InsideEdge.slnx` (0/0), `dotnet test Acuative.InsideEdge.slnx`
      (only NamingGuardTests fails, no new name), `t.cmd db "FullyQualifiedName~Acuative.InsideEdge.UnitTests.Infrastructure.Sql"`
      all pass, DONE WHEN 5 checked (no .sql, no SqlScripts, only R4 SQL plus the two open-decision files). Write the Completion
      Report (AGENTS.md format) with the remaining SQL and reasons, behaviour differences, the ShiftTemplate 169 outcome and the
      open DapperReadRepository/LookupReader decision.
      Files: .agents\tasks\ef-linq-conversion\report.md
      Verify: the commands above.

## Digest

- `tests\Acuative.InsideEdge.UnitTests\Infrastructure\Sql\LocalDatabase.cs` (246 lines, read): `LocalDatabaseFactAttribute`,
  `LocalDatabaseCollection` (`[CollectionDefinition(Name, DisableParallelization = true)]`, Name "Local database"),
  `LocalDatabase.OpenAsync()` (AppDbContext with UseSqlServer only, no interceptor; ReadCommitted transaction rolled back on dispose),
  `Context`, `Dapper`, `QueryAsync<T>`, `ExecuteAsync`, `ReadRowsAsync` (rowversion -> "rowversion", dates within 15 min -> "recent"),
  `ResultSnapshot` (`Add`, `AddAsync` keeps SqlError number, `AddOutcomeAsync` maps SqlException/DbUpdateException to
  "DatabaseError"+number and app exceptions to type+message, `Verify` records with INSIDEEDGE_PARITY_RECORD=1).
- `tests\...\Sql\WriteParityDatabaseTests.cs` (286 lines, read): `[Collection(LocalDatabaseCollection.Name)]`; factories
  `CcShipMethods(db) => new(db.Dapper, db.Context)`, `SalesQuotas/LaborRates/ShiftTemplates/Trucks(db) => new(db.Dapper)`;
  snapshots CcShipMethodWrites, EmployeeSalesQuotaWrites, LaborRateWrites, ShiftTemplateWrites, TruckMaintenanceWrites. Never built.
- `tests\...\Sql\TruckQueriesDatabaseTests.cs` (read): no `[Collection]` yet; `new TruckQueries(db.Dapper)`; snapshot "TruckQueries".
  The other 12 *DatabaseTests follow the same shape (not opened).
- `tests\...\Sql\SqlBaseline.cs` (read): `RunAsync(scenario, Func<IDapperContext, Task>, results)` and
  `RunAsync(scenario, Func<IDapperContext, AppDbContext, Task>, results)`; EF SQL goes to the same recording connection; EF reads
  results by ordinal, so result rows of a scenario must follow the EF projection order. `TruckQueriesSqlTests.Queries(d) => new(d)`.
- `tests\...\Sql\SqlScriptsTests.cs` (read): tests SqlScripts.Names/Get/Fill/StripComments only; delete in item 6. `SqlText.cs` stays (used by SqlBaseline).
- `src\...\Persistence\Repositories\Setup\TruckQueries.cs` (302 lines, read): `TruckQueries(IDapperContext dapper) : ITruckQueries, ITruckStore`;
  `Statements` class of SqlScripts.Get; `SortColumns`; `GetPageAsync` builds WHERE/ORDER BY strings with `.Fill`; `SaveTruckAsync`
  (usp_Trucks_Save) and `AssignEmployeeAsync` (usp_Trucks_AssignedTo) stay; `InsertMaintenanceAsync`/`UpdateMaintenanceAsync` stay SQL;
  `DeleteMaintenanceAsync` -> ExecuteDeleteAsync (0 rows -> ConcurrencyConflictException); `Translate` catches SqlException 2601/2627/547
  (also "<n>:" message prefix). Registered in Persistence\Registration\TruckPersistenceRegistration.cs (`AddScoped<TruckQueries>()`).
- `src\...\Setup\CcShipMethodQueries.cs` (88 lines, read): `(IDapperContext dapper, AppDbContext context)`; ShipMethodExists and
  GetShipMethods already LINQ; key match `ISNULL(contract_cd,'') = @contractCd`, insert writes NULL for "" and the passed
  user/date (no GETDATE). Entity CcShipMethod (Domain\Setup, generated config CcShipMethodConfiguration, key ClientId+ContractCd+ShipCd).
- `src\...\Setup\CcShipMethodReadRepository.cs` (117 lines, read): derives from `DapperReadRepository<CcShipMethod>`;
  `GetByKeyAsync` (SelectMarkup), `EnrichAsync` (ClientNames.LoadAsync(Dapper, ...), SelectClientContracts `IN @ids`).
- SQL texts (read): scratchpad\k\sql\LaborRates.txt, Trucks.txt, EmployeeSalesQuotas.txt, ShiftTemplates.txt (R4 cases above come from these).
- `src\...\Persistence\UnitOfWork.cs` (read): `ExecuteInTransactionAsync` runs the operation inside the execution strategy and calls
  `SaveChangesAsync` after it; maps DbUpdateConcurrencyException/duplicate/constraint via `SqlServerErrors`.
- `src\...\Persistence\Legacy\LegacyEmployeePhone.cs` + `Configurations\Legacy\LegacyEmployeePhoneConfiguration.cs` (read): mapping pattern.
  `LegacyEmployee` (read) maps employee with 14 columns, no RowVersion, not IAuditableEntity.
- `src\...\Persistence\AppDbContext.cs` (read): `OnModelCreating` applies configurations from the assembly; add HasDbFunction here.
- `src\...\Persistence\Migrations\20261208141059_PortalLegacyMappings.cs` (read): empty Up/Down, class `_20261208141059_PortalLegacyMappings`;
  latest migration id 20261208141059. Design-time factory: Persistence\AppDbContextFactory.cs.
- `src\Acuative.InsideEdge.Infrastructure\Acuative.InsideEdge.Infrastructure.csproj` lines 15-17: comment, `<None Remove="Persistence\Sql\**\*.sql" />`,
  `<EmbeddedResource Include="Persistence\Sql\**\*.sql" LogicalName=... />` — delete in item 6.
- Verified by me: file contents above. Not verified by me: build and test runs (the shell stopped responding during planning);
  the last recorded state from the brief is unit 886 passed / 13 skipped / 1 failed (NamingGuardTests), integration 542/542, and
  58 of 58 Infrastructure.Sql tests with the database variable set. The unit test project may not compile until item 1.
