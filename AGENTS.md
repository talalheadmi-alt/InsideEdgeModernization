# InsideEdge Modernization

Rewrite of the legacy InsidEdge WinForms app. The legacy app keeps running against the same SQL Server database.

## Layout
- `src/`: .NET 11 API. `Domain`, `Application` (contracts, services, FluentValidation validators), `Infrastructure` (EF Core, SQL Server), `WebApi` (Minimal API endpoints), `Worker`, `SharedKernel`, `Caching`, `Logging`, `Integrations`.
- `tests/`: xUnit. `UnitTests`; `IntegrationTests` (`WebApplicationFactory`, fakes, no real database).
- `ui/portal/`: Angular 22 + Tailwind v4 portal. Its rules are in `ui/portal/AGENTS.md`.
- `tools/`: PowerShell generators and helpers. `.kiro/specs/`: specs. `docs/`: plans and setup notes.

## Backend layout
Setup code is grouped by business module, with the same module names in every layer (Administration, AutomatedReports, Clients, Employees, Geography, Inventory, Labor, Payroll, Products, ReferenceCodes, Scheduling, Security, Shipping, Sites, Telecom, Vendors). Namespaces follow folders. `FolderStructureTests` enforces this.
- Domain: `Domain/Setup/<Module>/` entities. `SetupEntity` stays in `Domain/Setup`.
- Application: `Setup/<Module>/` holds `Contracts/` (DTOs, Create/Update requests, `<Feature>Contracts.cs`), `Services/` (services, their interfaces, rules), `Validators/`, `Persistence/` (the module's `I*Queries` / `I*Store` interfaces) and `<Screen>ScreenRegistration.cs` at the root. `ScrollingReports/` and `Utilities/` use the same sub-folders. `Setup/Catalog`, `Lookups`, `Metadata` and `Shared` serve every module. `Interfaces/Persistence` holds only generic plumbing (`IReadRepository`, `IUnitOfWork`, ...).
- Infrastructure: `Persistence/Setup/<Module>/` holds `Configurations/` (EF), `Queries/` (`<Feature>Queries`: screen lookups, checks and writes behind an `I*Queries` / `I*Store`), `Repositories/` (`<Entity>ReadRepository`: the generic grid read of one table) and `<Screen>PersistenceRegistration.cs`. A read repository that only adds display names derives from `EnrichedReadRepository<TEntity, TRow>` and implements `EnrichAsync`. Legacy tables shared by many screens stay in `Persistence/Tables` and `Configurations/Tables`.
- WebApi: `Endpoints/Setup/<Module>/`.
- One class per file for services, queries and repositories. A new screen goes in an existing module unless none fits.

## Commands
- API: `dotnet build Acuative.InsideEdge.slnx` · `dotnet test Acuative.InsideEdge.slnx`
- Portal (from `ui/portal`): `npm start` · `npm run build` · `npm run test:ci`
- Before reporting a change done, build it and run the tests that cover it.

## Approval gates: stop and ask first
- **Database.** No schema, table, column, index, stored procedure, data or EF migration change in any database. Legacy tables and procedures never change. If a change seems to need one, stop and ask. Approved new tables go in the `auth` schema; legacy tables are mapped with `ExcludeFromMigrations()`.
- Tests and parity runs never write to a shared or production database.
- New NuGet or npm packages.
- Behaviour that would differ from the legacy screen.

## Rules
- Secrets come only from user-secrets (development) or a vault, never from `appsettings*.json` or code.
- Match legacy InsidEdge behaviour: fields, captions, required rules, defaults, dropdown filters, messages, sort order.
- Reuse existing code and patterns: read a sibling feature before adding one. Add no abstraction the task does not need.
- Add or update xUnit tests (`tests/`) for changed API behaviour. Portal: don't add `*.spec.ts` files to the repository; write one only to check a change, run it, then delete it.
- Generated code: `tools/Generate-SetupCode.ps1` regenerates setup entities, EF configurations, contracts and LegacyMenus on every run. Each table's module is its `G` column there. `tools/Generate-SetupValidators.ps1` overwrites `Application/Setup/<Module>/Validators/<Entity>Validators.cs` (except hand-written ones it lists); rerun it after editing a contract instead of editing validators by hand. Read a script's `.SYNOPSIS` before touching its output.
- Screen messages: add them to `tools/messages/<route>.txt` and run `tools/Add-ErrorMessages.ps1`. Never hand-edit `ErrorMessages.resx` or `ErrorMessages.Designer.cs` for them.

## Specs
Specs live in `.kiro/specs/<name>/` (`bugfix.md`, `design.md`, `tasks.md`); copy an existing one's format. Write one when the user asks or the change spans several screens or layers; otherwise implement directly.

## Working style
- Read only the files the task needs; no repository-wide scans. Don't delegate to sub-agents what a few tool calls can do. Don't write plan or summary documents unless asked.
- Open these only when the task needs them (never by default):
  - `docs/implementation-plan.md`: login and legacy database facts.
  - `docs/login-and-setup-data.md`: secrets, configuration, setup data.
  - `docs/maintain-parity-plan.md`: Maintain screen parity plan, legacy source location.
  - `.agents/tasks/<task>/`: working notes per task (large). Open only the current task's files.


## Token and Context Optimization

- Minimize token usage without compromising quality, security,
  correctness, testing, or documentation.
- Read only files and documentation relevant to the current task,
  including all mandatory governance requirements.
- Search for relevant symbols and references before reading files.
- Prefer targeted file reads over full repository scans.
- Reuse existing context; avoid unnecessary repeated reads.
- Use existing implementations, utilities, and patterns.
- Do not duplicate requirements, specifications, or documentation.
- Reference existing documents instead of reproducing their contents.
- Use concise plans with actionable steps and acceptance criteria.
- Ask questions only for blocking decisions.
- Avoid unnecessary agents, MCP calls, and parallel workflows.
- Limit command output to relevant results and errors.
- Run targeted tests during development and all required checks
  before completion.
- Update only affected documentation.
- Keep responses concise and action-oriented.
- Do not reduce mandatory validation or bypass approval gates
  to save tokens.

## Completion Report

Report only:
- Changes implemented.
- Tests and validation results.
- Documentation updated.
- Outstanding issues or required decisions.