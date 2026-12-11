---
inclusion: fileMatch
fileMatchPattern: "ui/portal/src/app/pages/setup/**"
---

# Frontend: one dedicated component set per new entity

Any NEW entity added to the portal (`ui/portal`) gets its own full set of components. Do not route it
through the generic `<app-setup-table />` / `setup-record-dialog` / dynamic-form screens.

For a setup entity, put it in its own folder under `ui/portal/src/app/pages/setup/<route>/`, for example:

- `<route>-list.component.ts|html`: the list page (search, filters, sort, paging, row actions, permission-aware buttons).
- `<route>-form-dialog.component.ts|html`: the add/edit popup (typed reactive form, field validation matching the
  server validators and legacy rules, dropdowns, row-version concurrency handling, server problem-details errors).
- Extra popups the legacy screen had (for example a details or sub-records dialog), each as its own component.
- `<route>.models.ts`: typed DTO / request interfaces.
- `<route>-api.service.ts`: typed HTTP calls for the entity's endpoints and its lookups. Extend
  `PagedEntityApiService` (paged list) or `EntityApiService` (no list, or an unpaged one you add) from
  `core/http/entity-api.service.ts`, passing the types as `{ dto; key; create; update; created?; listItem?; query? }`.
  They give `get`/`create`/`update` (and the paged `list`). Add lookups, sub-records and `delete` (only where legacy
  had one) yourself. Override `listParams` for extra filters, set `listHandlesErrors` when the list shows its own
  errors, override `itemUrl` for a composite key, or override any call whose endpoint differs.
  Examples: `trucks-api.service.ts`, `warehouse-bins-api.service.ts`, `labor-codes-api.service.ts`.

Reuse the shared UI building blocks (`shared/components/ui/*`, `shared/components/form/*`, `DialogService`,
`ConfirmDialogService` and `ToastService` in `core/services/`, `core/http/api-problem.ts`,
`shared/utils/form-errors.ts`) and follow the existing styling.
Behaviour must match the legacy InsidEdge screen (fields, captions, required rules, defaults, dropdown filters,
no delete where legacy had none).
