# Login and setup data

## Configuration

Set the secrets with user-secrets in development (a vault in other environments). The API refuses to start
while `Authentication:Jwt:SigningKey` or the legacy password values are missing.

```powershell
cd src\Acuative.InsideEdge.WebApi
dotnet user-secrets set "Authentication:Jwt:SigningKey" "<random string of 32+ characters>"
dotnet user-secrets set "Authentication:LegacyPassword:Passphrase" "<passphrase from the legacy code>"
dotnet user-secrets set "Authentication:LegacyPassword:InitializationVector" "<base64 IV from RyEncryption.dll>"
dotnet user-secrets set "Smtp:Host" "<smtp relay>"
dotnet user-secrets set "Smtp:FromAddress" "<sender address>"
```

The legacy password values must match the old system exactly, otherwise no password will verify:

- **Passphrase**: the string passed to `RyEncrypt` in `TelSource.InsidEdge.BusinessTier\AssignPermissionProcess.cs`
  (`Encrypt`/`Decrypt`, around line 587). Only its first 8 characters are used.
- **IV**: the 8-byte `IV` field set in the `RyEncrypt` constructor of `Solution\Assemblies\RyEncryption.dll`.
  To read it in Windows PowerShell 5.1 (the DLL targets .NET Framework):

  ```powershell
  $asm  = [Reflection.Assembly]::LoadFrom("<old repo>\Solution\Assemblies\RyEncryption.dll")
  $type = $asm.GetType("RyEncryption.RyEncrypt")
  $flags = [Reflection.BindingFlags]"Public,NonPublic,Instance,Static"
  [Convert]::ToBase64String($type.GetField("IV", $flags).GetValue([Activator]::CreateInstance($type)))
  ```

Other settings (`appsettings.json`): `Authentication:ActiveDirectory` (domain `telsource.net`),
`Authentication:Login` (expiry prompts, lifetimes, lockout), `Authentication:Jwt` (lifetimes), `Database`.

## Database

The legacy tables are mapped with `ExcludeFromMigrations()` and are never changed. The only new table is
`auth.refresh_token` (migration `InitialAuthSchema`). Apply it with either:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project src\Acuative.InsideEdge.Infrastructure --startup-project src\Acuative.InsideEdge.WebApi
```

or have a DBA run `docs\sql\auth-schema.sql` (idempotent). Set `INSIDEEDGE_CONNECTION_STRING` for `database update`.

## Login API

| Endpoint | Purpose |
|---|---|
| `POST /api/auth/login` | `{ "mode": "InsidEdge" \| "Windows", "userName", "password" }` → access token (15 min), refresh token, user, password state |
| `POST /api/auth/refresh` | `{ "refreshToken" }` → new pair; each refresh token works once |
| `POST /api/auth/logout` | `{ "refreshToken" }` → ends that login |
| `POST /api/auth/change-password` | `{ "currentPassword", "newPassword", "confirmNewPassword" }` → new tokens |
| `POST /api/auth/forgot-password` | `{ "employeeId" }` → 202; emails a temporary password |
| `GET /api/me` | user, menu tree, operation permissions |

Same behaviour as the legacy client and app server:

- InsidEdge login: `employee.web_pw` / `temp_pw` in the legacy DES format, the same decision order, expiry
  prompts (13 days regular, 6 days temporary), forced change in the last hour, plain-text passwords must be reset.
- Windows login: LDAP bind against `telsource.net`, employee found by `emp_lan_id`.
- Password change: same complexity rule, `usp_employee_validate_password` (once a day, last 24 passwords),
  `usp_employee_i_u_password`, and the same `emp_login_activity` rows, so the WinForms screens and reports keep working.
- Permissions: `role_emp` → `role_oper_perm` → `operation` → `menu`, most permissive role wins, form level =
  the operation named like the menu.

Deliberate differences:

- Permissions are checked on the server for every request (the legacy checked them only in the client).
- A login with a forced password change gets a token that only allows `change-password`.
- After 5 failed logins in 15 minutes the account is refused for 15 minutes (configurable). The typed password
  is no longer stored on failure. Unknown users get the same message as wrong passwords.
- A missing employee row is a failed login (the legacy returned success).
- Forgot password uses the once-a-day rule (`usp_employee_validate_password 'F'`) and never reveals whether the
  employee exists. The temporary password comes from a cryptographic random generator.

Still legacy, to replace when the WinForms client is retired: DES passwords (move to a salted hash) and the
temporary password sent by email (move to a one-time reset link).

## Setup data API

All 63 tables of the legacy generic maintenance form, under `/api/setup/{route}`:

| Request | Behaviour |
|---|---|
| `GET /api/setup` | tables the user may open, with allowed operations |
| `GET /api/setup/{route}?page&pageSize&search&sortBy&desc&activeOnly&<field>=<value>` | paged list (Dapper) |
| `GET /api/setup/{route}/{key...}` | one record; composite keys are one path segment each |
| `POST /api/setup/{route}` | create (EF Core) |
| `PUT /api/setup/{route}/{key...}` | update; send the `rowVersion` you read; keys cannot change |
| `DELETE /api/setup/{route}/{key...}` | `If-Match: "<rowVersion>"`; sets `active_ind = 'N'`, or deletes for the `cc_rpt_*` tables |

Access uses the legacy menu permission of each table: View to read, Update to change. The audit columns
`last_update_userid` / `last_update_dt` are set automatically; `curr_timestamp` detects concurrent changes.

Left out: `adjustment` (no menu, unreachable in the legacy app) and `cc_ship_method` (no primary key; needs a
dedicated implementation).

### How it is built

- `GenericService<TEntity, TDto, TCreate, TUpdate>` (Application) validates the request and runs the use case.
  Create and update requests are checked by the FluentValidation validators in `Application/Setup/<Module>/Validators`: one
  `<Entity>Validators.cs` per table with its `Create<Entity>RequestValidator` and `Update<Entity>RequestValidator`,
  generated from the attributes on the request contracts (`[Required]`, `[StringLength]`, `[DecimalPrecision]` and
  the Y/N `[RegularExpression]`). The attributes still drive the setup form schema and OpenAPI;
  `SetupValidatorParityTests` fails when a validator and its attributes disagree. After changing a contract, run:

  ```powershell
  powershell -ExecutionPolicy Bypass -File tools\Generate-SetupValidators.ps1
  ```

- The messages the portal shows live in `Application/Common/Resources/ErrorMessages.resx`: the validation rules, the
  `validation.failed` summary, the record errors (`record.not_found`, `record.duplicate`, ...) and the State country
  check. A failed validation returns 400 with one message per field, named by the label the setup form shows, for
  example `"errors": { "carrierName": ["Carrier Name is required."] }`. To add a language, add
  `ErrorMessages.<culture>.resx` (for example `ErrorMessages.ar.resx`) with the same keys and enable request
  localization in the WebApi (`AddRequestLocalization` and `UseRequestLocalization`), so each request's culture picks
  the file.
- Writes: `IGenericRepository<TEntity>` + `IUnitOfWork` (EF Core). Reads: `IReadRepository<TEntity>` (Dapper,
  SQL generated from the EF model; values are always parameters).
- Entities, EF configurations, DTOs, the catalog and the endpoint mappings are generated from the legacy
  schema extract (the script then regenerates the validators too):

  ```powershell
  powershell -ExecutionPolicy Bypass -File tools\Generate-SetupCode.ps1 -EvidencePath "<old repo>\analysis\insidedge-business\evidence"
  ```

  To add a table, add a line to the `$tables` list in the script and run it again.
