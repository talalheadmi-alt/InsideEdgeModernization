# Implementation Plan

## Overview

Fix the unreadable table rows in the shared data table by restyling its template. Tasks run in order: exploration test, preservation tests, fix, then regression checks.

## Tasks

- [ ] 1. Write exploration test that fails on unfixed code
  - [ ] 1.1 Add a spec case in `data-table.component.spec.ts` that asserts the header is tinted, the body divider is not `divide-gray-100`, and only the first body cell has `font-medium`
    - Run it and confirm it fails on the current template
    - _Requirements: 1.1, 1.2, 1.3_

- [ ] 2. Write preservation tests that pass on unfixed code
  - [ ] 2.1 Add spec cases for the Yes/No badge, an inactive `rowClass` row, and the absence of physical directional classes
    - Run them and confirm they pass before the fix
    - _Requirements: 3.2, 3.4, 3.7_
  - [ ] 2.2 Confirm the existing cases for sorting and `aria-sort`, custom cell templates, skeleton and empty states, and row actions pass unchanged
    - _Requirements: 3.1, 3.3, 3.5, 3.6, 3.8_

- [ ] 3. Implement the table styling fix in `data-table.component.ts`
  - [ ] 3.1 Update header styling
    - `thead` as `bg-gray-100 dark:bg-white/[0.04]`, `border-gray-300` bottom border, `th` as `text-theme-xs font-semibold uppercase tracking-wide text-gray-700`
    - _Requirements: 2.1_
  - [ ] 3.2 Update row styling
    - `divide-gray-200 dark:divide-gray-800`, `hover:bg-brand-50 dark:hover:bg-white/[0.04]` with `transition-colors`, default row color `text-gray-700 dark:text-gray-400` on `tr`
    - _Requirements: 2.2, 2.4_
  - [ ] 3.3 Update cell styling
    - `py-3` padding on data, skeleton, and empty cells, `font-medium` and strong color on the first cell (strong color only when `rowClass(row)` is empty), `tabular-nums` for `integer` and `decimal` columns
    - _Requirements: 2.3, 2.5, 2.6_
  - [ ] 3.4 Run the exploration test from 1.1 and confirm it now passes
    - _Requirements: 2.1, 2.2, 2.3_
  - [ ] 3.5 Add fix-checking cases for the hover class, `tabular-nums`, and `py-3`
    - _Requirements: 2.4, 2.5, 2.6_
  - [ ] 3.6 Run the preservation tests from 2.1 and 2.2 and confirm they still pass
    - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6, 3.7, 3.8_

- [ ] 4. Checkpoint: run the full test suite
  - Run `ng test --watch=false` in `ui/portal`, and ask the user if questions arise
  - _Requirements: 3.1, 3.5_

- [ ] 5. Run regression and integration checks
  - [ ] 5.1 Run `ng build` in `ui/portal` to confirm the template compiles
    - _Requirements: 3.8_
  - [ ]* 5.2 Open Office Codes in light and dark themes and compare header contrast, dividers, and hover with the reported screenshot
    - _Requirements: 2.1, 2.2, 2.4_

## Notes

- Only `data-table.component.ts` and its spec change. Setup pages pick up the fix automatically.
- No new dependencies are needed.
