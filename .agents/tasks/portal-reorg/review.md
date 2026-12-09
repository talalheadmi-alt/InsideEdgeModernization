# Review: portal reorg

Verdict: APPROVED, no blockers.

Evidence:
- 128 renames are staged. The git status shows no untracked source files under ui/portal/src.
- The non-rename edits I read were path-only: app.routes.ts (ProfileComponent import) and setup-record-dialog.component.ts (adapter imports).
- No *.spec.ts files remain under ui/portal/src/app. The spec deletions in status were requested in the original task and none were restored.
- The coder recorded a successful `npm run build` with no unresolved modules. It also recorded greps showing no stale adapter, state or shared paths and no files outside their subfolders.
- package.json and package-lock.json show added exceljs, jspdf and jspdf-autotable dependencies. The reorg didn't need these. shared/components/ui/export-menu/export-documents.ts, which the reorg did not touch, uses them, so they come from separate work already in the tree. They are not a reorg behavior change. They should not be bundled into the reorg commit.
- Class names and styling are unchanged, and the diffs show only path edits.
- The flat folders (tables/*, auth-pages, dashboard) and the untouched core, layout, shared and testing folders are consistent with the "few files may stay flat" allowance.
