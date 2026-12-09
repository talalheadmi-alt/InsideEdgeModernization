# Implementation plan: Login + Setup Data

Working notes. Source of legacy facts: research of the old InsidEdge code
(`AssignPermissionProcess.cs`, `GenericMaintanceForm.cs`, `GenericFormComponent.cs`)
and the schema extract in `analysis\insidedge-business\evidence\`.

## Constraints
- The old WinForms app keeps running against the same database. Legacy tables and
  stored procedures must not change. New tables go in a new schema (`auth`).
- Legacy tables are mapped in EF Core with `ExcludeFromMigrations()`.
- Secrets (JWT key, legacy DES passphrase/IV, SMTP) come from user-secrets / vault.

## Login (same behaviour as legacy, safer implementation)
Legacy facts:
- Two modes: "InsidEdge Login" (emp_id + password) and "Windows Login"
  (LAN id + AD password, LDAP bind to `telsource.net`, mapped by `employee.emp_lan_id`).
- User lookup: `employee` with `active_ind='Y'`.
- Passwords: `employee.web_pw` / `temp_pw`, single DES (CBC, PKCS7), key = UTF-8 of the
  first 8 chars of a passphrase hard-coded at AssignPermissionProcess.cs:587, IV inside
  RyEncryption.dll. Deterministic, so verification = encrypt typed password and compare.
- Procs: `usp_employee_get_password`, `usp_employee_i_u_password` (flags N/F/C/O),
  `usp_employee_validate_password` (F/C: once per day, last 24 passwords),
  `usp_employee_i_emp_login_activity`, `usp_validate_suspicious_activity`,
  `usp_employee_get_lastlogin`.
- Expiry prompt codes: N, T{n}/W{n}, T0/W0, CT/CW (forced change), E (expired), NE (plaintext).
- Permissions: role_emp -> role_oper_perm -> operation -> menu; U/V/N, most permissive wins.
  Form permission = operation whose name equals the menu name.

New design:
- `POST /api/auth/login` (mode, userName, password) -> JWT access token (15 min) +
  rotating refresh token (stored hashed in `auth.refresh_token`, reuse detection).
- `POST /api/auth/refresh`, `POST /api/auth/logout`, `POST /api/auth/change-password`,
  `POST /api/auth/forgot-password`, `GET /api/me` (user, menus, operation permissions).
- Server-side authorization: permission requirement (menu/operation, View/Update),
  permissions cached 5 minutes.
- Fixes: generic error messages, lockout after repeated failures, no typed password stored
  on failure, missing user = failure, constant-time compares, rate limiting.

## Setup data (generic repository + generic service)
- 63 tables maintained by the legacy generic form (65 minus `adjustment` (no menu) and
  `cc_ship_method` (no primary key)).
- Entities + EF configurations + DTOs generated from `columns.csv` / `primary-keys.csv`.
- Writes: EF Core generic repository + unit of work, `curr_timestamp` as rowversion,
  audit columns `last_update_userid` / `last_update_dt` set automatically.
- Reads: Dapper, SQL generated from the EF model (paging, search, sort, filters).
- One generic service `GenericService<TEntity, TDto>`; endpoints mapped per catalog entry:
  `GET/POST /api/setup/{route}`, `GET/PUT/DELETE /api/setup/{route}/{**key}`.
- Delete = set `active_ind='N'` where the table has it; hard delete only for `cc_rpt_*`.

## Legacy activity rows (emp_login_activity), flags = changed, forgot, success, error
- Successful login: N, N, Y, N (web_pw_history '').
- Failed login: N, N, N, Y, comments "Invalid Employee ID and Password" (new code stores no password).
- Password changed: Y, N, N, N, web_pw_history = new cipher (used by the 24-password history check).
- Change failed: Y, N, N, Y, comments = reason.
- Forgot password: N, Y, N, N.

## Steps
1. [x] Shared kernel: Error types, paging.
2. [x] Domain: base types, identity types, password policies.
3. [x] Application: interfaces, generic service, auth + permission services (builds clean).
4. [x] Infrastructure: EF context, generic + Dapper repositories, UoW, identity services.
5. [x] Generate setup entities/configurations/DTOs/catalog (tools/Generate-SetupCode.ps1, 63 tables).
6. [x] WebApi: auth, permissions, endpoints, problem details (solution builds clean).
7. [x] Tests (44 passing), EF migration InitialAuthSchema + docs/sql/auth-schema.sql, docs/login-and-setup-data.md.
   Smoke test: API starts, OpenAPI lists 133 paths, protected endpoints return 401 without a token.
