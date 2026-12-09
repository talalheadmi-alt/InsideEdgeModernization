# Implementation Plan

## Overview

Tasks run in order: exploration test, preservation tests, fix, then regression checks.

## Tasks

- [ ] 1. Write the bug condition exploration test
  - Add `src/app/shared/utils/chart-colors.spec.ts` and a stylesheet computed-style spec (Karma/Jasmine).
  - Assert a `.border-gray-200` element outside `.dark` resolves to `#d4d4d4`, a `.border-gray-100` element resolves to `#e5e5e5`, and `chartGridColor(false)` is `#e5e5e5`.
  - Assert contrast of outlines against white is at least 1.4:1 and dividers at least 1.2:1.
  - Run on unfixed code. The test must FAIL, which confirms the bug.
  - _Requirements: 1.1, 1.2, 1.3, 1.4, 1.5, 2.1, 2.2, 2.3, 2.4, 2.5, 2.8_

- [ ] 2. Write preservation tests (before the fix)
  - Add computed-style specs for: a `.border-gray-200.dark:border-gray-800` element inside `.dark` keeps the dark value, sidebar elements inside `<aside class="dark">` keep dark borders, `border-gray-300` inputs and `border-brand-*` elements keep their color.
  - Add a spec that the dark chart grid value stays `#1E2640`.
  - Run on unfixed code. These tests must PASS.
  - _Requirements: 3.1, 3.2, 3.5, 3.7_

- [ ] 3. Implement the border fix
  - [ ] 3.1 Add the global light-only override rules to `src/styles.css`
    - Add the four unlayered `:not(.dark *)` rules for `border-gray-200`, `border-gray-100`, `divide-gray-200`, and `divide-gray-100`, with the explanatory comment.
    - _Requirements: 2.1, 2.2, 2.3, 2.6, 3.1, 3.4, 3.6, 3.7_
  - [ ] 3.2 Update the base border color in `@layer base`
    - Change the default to `gray-300` and add a `.dark *` default of `gray-800`.
    - _Requirements: 2.5, 3.1, 3.7_
  - [ ] 3.3 Add the chart grid color helper
    - Create `src/app/shared/utils/chart-colors.ts` with `CHART_GRID_LIGHT`, `CHART_GRID_DARK`, and `chartGridColor`.
    - _Requirements: 2.4, 2.6_
  - [ ] 3.4 Use the helper in both charts
    - Replace the hard-coded `#F3F4F6` in `monthly-sales-chart` and `statistics-chart`.
    - Subscribe `statistics-chart` to `ThemeService` so the grid color updates on toggle.
    - _Requirements: 2.4, 3.3_
  - [ ] 3.7 Strengthen data table rows in light theme
    - In `data-table.component.ts`, set `thead` to `border-gray-300 bg-gray-100`, `tbody` to `divide-gray-300`, and row hover to `hover:bg-gray-100`, keeping all `dark:` classes.
    - Add a computed-style spec for the header background, divider color, and hover color.
    - _Requirements: 1.6, 2.7, 3.1, 3.8_
  - [ ] 3.5 Verify the exploration test now passes
    - Re-run the task 1 specs. They must PASS.
    - _Requirements: 2.1, 2.2, 2.3, 2.4, 2.5, 2.8_
  - [ ] 3.6 Verify the preservation tests still pass
    - Re-run the task 2 specs. They must PASS.
    - _Requirements: 3.1, 3.2, 3.5, 3.7_

- [ ] 4. Checkpoint: run the full unit test suite and a production build
  - Run `npm test` (single run) and `npm run build` in `ui/portal`. Fix any failure before moving on.
  - _Requirements: 3.3, 3.4, 3.8_

- [ ] 5. Add chart theme toggle tests
  - Add component specs that toggling the theme updates `grid.borderColor` in `monthly-sales-chart` and `statistics-chart`.
  - _Requirements: 2.4, 3.3_

- [ ]* 6. Manual visual check
  - Compare light and dark theme on the dashboard, a setup list page (table and panel), a dialog, a dropdown, and the profile page, in LTR and RTL.
  - _Requirements: 2.1, 2.2, 2.3, 3.1, 3.6, 3.8_

## Notes

- Tests use Karma and Jasmine, as in the rest of the portal.
- Tasks 1 and 2 must run before any change to styles.css or the charts.
- Task 6 is optional.
