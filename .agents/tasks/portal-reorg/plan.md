# Implementation Plan: reorganize ui/portal/src/app by file kind

Not decomposed into FEATs. The work is one mechanical move-and-rewrite pass, and a script does it in one run. The existing implement/review loop runs this plan.

All commands run from `c:\Users\talal\Desktop\Acuative\InsideEdge\InsideEdge\ui\portal`. The shell is cmd, so run `cd /d <path> && ...` in every command. Do not rely on a `cwd` argument, because it was unreliable during planning.

## Findings that drive the plan

- Every import is relative. There are no tsconfig `paths` and no `@app` alias. `angular.json` and the tsconfig files contain no `src/app` references. `src/main.ts` imports only `./app/app.config` and `./app/app.component`, and neither moves.
- Specifiers to rewrite:
  - `from '...'`, `import '...'`, `export ... from '...'`
  - dynamic `import('...')` in `setup.routes.ts` (about 100 lines, plus `app.routes.ts`)
  - `templateUrl: './x.html'`, `styleUrl`, `styleUrls`
- No `.spec.ts` files exist in the working tree. They still show as tracked in git, as deleted in the working tree. Do not restore them, and do not run `git add -A` or `git checkout`.
- Build command: `npm run build` (runs `ng build`; see `package.json`). There is no test step, because no specs exist.
- `pages/setup/tables/*` holds 62 folders. Each has exactly one `<name>.component.ts`, with no html and no services.

## Grouping rules

1. **Entity folder rule.** A folder under `pages/` that has an `*-api.service.ts` or `*.models.ts` alongside components is grouped. Subfolders:
   - `components/`: every `*.component.ts` and its `*.component.html`, together. This includes list, form dialogs, other popups and pickers.
   - `services/`: `*-api.service.ts`
   - `models/`: `*.models.ts`
   - `rules/`: `*.rules.ts`
   - Create only the subfolders that have files. Filenames and class names do not change.
2. **Flat rule.** A folder with only component files and no service, model or rules stays flat. Moving its files would only add a level. Flat folders:
   - `pages/setup/tables/*` (62 single-file folders)
   - `pages/setup/setup-table`
   - `pages/setup/components/setup-record-dialog`
   - `pages/auth-pages/*`, including `sign-in` with its `sign-in-errors.ts`
   - `pages/other-page/not-found`
   - `pages/dashboard/*`, which already has `components/` and `ecommerce/`
3. **Other file kinds.** Names for kinds the user left open:
   - `adapters/`: `pages/setup/setup-form.adapter.ts` and `setup-schema.adapter.ts`
   - `state/`: `pages/setup/setup-list-state.ts`
   - `shared/`: `pages/setup/automated-reports/automated-report.shared.ts`. This is a sibling of `client-inventory/` and `client-receiving/`.
   - `setup.routes.ts` stays at `pages/setup/`.
4. **`core/`, `layout/`, `shared/` and `testing/` are left as they are.**
   - `core/` is already split by domain (`auth`, `http`, `navigation`, `services`, `setup`, `config`).
   - `layout/` is already split into `header` and `shell`, with one folder per component.
   - `shared/` is already split into `components/{ui,form,common,maps,full-width-pages}`, `directive`, `pipe` and `utils`.
   - `testing/` has 3 helper files.
   - Moving these would rewrite hundreds of imports for no gain in clarity. Mention this in the final report.

## Move map (entity folders to group)

All paths are under `src/app/pages/`.

- `setup/`: warehouses, warehouse-bins, manufacturers, menus, operations, roles, vendors, client-shipping-markup, client-site-lookups, employee-login-activity, employee-phone-numbers, employee-skill-assignment, employee-role-details, role-permissions, role-employee-association
- `setup/automated-reports/`: client-inventory, client-receiving
- `profile/`:
  - `profile.component.*` and the subfolders `address/`, `danger/`, `personal-information/`, `security/` all go under `profile/components/`. The subfolder names are kept.
  - `profile-api.service.ts` goes to `profile/services/`.
  - `profile.models.ts` goes to `profile/models/`.

Warehouses result (the user's reference layout):
```
warehouses/components/{sub-warehouses-dialog,warehouse-form-dialog,warehouses-list}.component.{ts,html}
warehouses/services/warehouses-api.service.ts
warehouses/models/warehouses.models.ts
warehouses/rules/warehouse-form.rules.ts
```

## Steps

- [ ] 1. Write the reorg script at `c:\Users\talal\Desktop\Acuative\InsideEdge\InsideEdge\.agents\tasks\portal-reorg\reorg.mjs`. It lives outside the repo tree. Use Node (v24 is installed) with built-ins only, and run it from `ui/portal`.
      - Build the file list from the working tree (`fs`, recursive walk of `src/app`), not from `git ls-files`, so deleted specs are never included. Skip any `*.spec.ts`.
      - Compute `moveMap` (old path to new path) from the rules and move map above. Classify by filename: `*.component.ts|html` go to `components/`, `*-api.service.ts` to `services/`, `*.models.ts` to `models/`, `*.rules.ts` to `rules/`. Files in the setup-level adapters/state/shared list use their special folders.
      - Rewrite step, run before any move:
        - Parse every `.ts` file under `src` with a regex over string specifiers beginning with `./` or `../`. The regex covers `from '..'`, `import '..'`, `import('..')`, `templateUrl:`, `styleUrl:` and `styleUrls: [..]`. Multi-line `import { } from` statements are covered, because the match is on the string literal.
        - Resolve each specifier against the file's OLD directory and try, in order: exact, `.ts`, `.d.ts`, `/index.ts`.
        - Map the resolved target through `moveMap`.
        - Compute the new relative path from the file's NEW directory with forward slashes. Prefix `./` when it does not start with `.`. Keep the original extension style: no extension for ts imports, and the full extension for html/css.
      - Dry-run flag `--dry`: print the moves and the rewrites, and change nothing.
      - Real run:
        - Apply rewrites in place.
        - Run `git mv` for each move with `child_process.execFileSync('git', ['mv', old, new])`, creating target directories first.
        - Do not commit.
      Files: `.agents/tasks/portal-reorg/reorg.mjs`
      Verify: `cd /d <ui/portal> && node ..\..\.agents\tasks\portal-reorg\reorg.mjs --dry` lists about 150 moves, shows no unresolved specifier, and leaves `git status` unchanged.

- [ ] 2. Run it for real: `node ..\..\.agents\tasks\portal-reorg\reorg.mjs`. Then confirm `git status --short ui/portal` shows renames (`R`) and modifications, and that no `.spec.ts` file exists under `src` (`dir /s /b src\*.spec.ts` returns nothing).
      Files: all moved files under `src/app/pages/setup/*`, `src/app/pages/setup/automated-reports/*`, `src/app/pages/profile/*`, plus `setup.routes.ts`, `app.routes.ts` and any importer of a moved file (other pages, `testing/*.ts`, `core/*`).
      Verify: the script exits 0 and prints counts of moved files and rewritten specifiers.

- [ ] 3. Build: `cd /d <ui/portal> && npm run build`. If it fails on an unresolved import, the script missed a specifier form. Fix that specifier by hand or extend the script. The script's rewrite step must not be re-run after the move, so fix remaining paths by hand.
      Verify: the build exits 0 with no TS2307 "cannot find module" errors and no NG template-url errors.

- [ ] 4. Check for stale paths and stray files:
      - `findstr /s /r /c:"/warehouses-list.component" /c:"/warehouses-api.service" src\app` and the same for each moved suffix. A match is only valid if the line's path contains `components/`, `services/`, `models/` or `rules/`.
      - A simpler and more complete check is that step 3 passes, since `ng build` fails on any bad relative path.
      - Confirm that `src/app/pages/setup/*` has no leftover loose `*.component.*`, `*-api.service.ts`, `*.models.ts` or `*.rules.ts` outside the flat exceptions. Run `dir /s /b src\app\pages\setup\*.models.ts` and check each path contains `\models\`.
      - Confirm that `ui/portal/src` contains no `*.spec.ts` file.
      - Confirm that `git status` outside `ui/portal` shows no changes, apart from files under `.agents/`.
      Verify: no stale paths, no specs, and `npm run build` still passes.

- [ ] 5. Final report to the user:
      - the folder tree summary for `pages/` (a `dir /s /b /ad` listing up to the entity level is enough)
      - the entities left flat, with the reason (rule 2)
      - the names chosen for other kinds: `adapters/`, `state/`, `shared/`
      - that `core`, `layout`, `shared` and `testing` were left in place, with the reason
      - that nothing was committed and the changes are in the working tree
      Verify: the report matches the actual `git status` and `dir` output.

## Digest

- Files touched: every non-spec file listed in the Move map, plus each file importing one of them. This includes `src/app/pages/setup/setup.routes.ts`, `src/app/app.routes.ts` and `src/app/testing/*.ts` if they import moved files.
- Block to change in `setup.routes.ts`: the `loadComponent: () => import('./<entity>/<x>-list.component')` lines 168–276 get a `components/` segment. The `./tables/...` lines 80–157 do not change.
- Block to change in components: `templateUrl: './x.component.html'` is unchanged, because the html moves next to its ts.
- Imports of the form `'../setup-list-state'` and `'../../../core/...'` change depth (+1 `../` for files that move into a subfolder).
- Tests: none. There are no specs, and none may be created or left behind.
- Verified while planning:
  - All imports are relative.
  - There are no path aliases in `tsconfig*.json` or `angular.json`.
  - `package.json` scripts are `start: ng serve` and `build: ng build`.
  - Node v24.21.0 is available.
  - The working tree has 0 spec files.
  - The build was not run, because nothing has moved yet.
