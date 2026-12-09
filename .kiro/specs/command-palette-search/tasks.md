# Implementation Plan

## Overview

Make the Top Nav header search open an Apex-style command palette. Tasks run in order: exploration test, preservation tests, fix, then verification.

## Tasks

- [ ] 1. Write the exploration test that fails on unfixed code
  - In `menu-search.component.spec.ts`, provide a `CustomizeService` set to Top Nav and assert that clicking the search opens a `role="dialog"` palette with a focused input and a "Pages" list
  - Run it and confirm it fails on the current inline implementation
  - _Requirements: 1.1, 1.3, 1.4, 2.1, 2.3, 2.4_

- [ ] 2. Write preservation tests that pass on unfixed code
  - [ ] 2.1 Cover Sidebar layout behavior
    - Assert the inline input, dropdown filtering, Enter and click navigation, and Ctrl+K focusing the input
    - _Requirements: 3.1, 3.2, 3.5_
  - [ ] 2.2 Cover header composition
    - In `app-header.component.spec.ts`, assert the search, theme toggle, Customize button and user menu render in both layouts
    - _Requirements: 3.3, 3.4, 3.6_

- [ ] 3. Implement the command palette
  - [ ] 3.1 Add `browse(limit)` to `NavigationService`
    - Return the first entries of the search index, with a unit test in `navigation.service.spec.ts`
    - _Requirements: 2.3, 3.4_
  - [ ] 3.2 Add palette state and behavior to `MenuSearchComponent`
    - Inject `CustomizeService`, add `paletteOpen`, `openPalette`, `closePalette`, empty-term results in Top Nav, Ctrl/Cmd+K toggle, Escape handling, scroll-into-view and an effect that closes the palette when the layout changes
    - _Requirements: 2.2, 2.4, 2.6, 2.7, 2.8, 3.1, 3.2_
  - [ ] 3.3 Add the Top Nav templates
    - Trigger button, dimmed backdrop, centered dialog, input, "Pages" heading, icon rows, empty state, ARIA roles and focus restore, using theme tokens, `dark:` variants and logical utilities, with the Sidebar template unchanged
    - _Requirements: 2.1, 2.5, 2.9, 2.10, 2.11, 3.3, 3.5_

- [ ] 4. Verify the fix
  - [ ] 4.1 Re-run the exploration test and confirm it passes
    - _Requirements: 2.1, 2.3, 2.4_
  - [ ] 4.2 Add palette example tests for filtering, highlight wrap, selection, close paths, empty state and ARIA
    - _Requirements: 2.2, 2.5, 2.6, 2.7, 2.8, 2.9, 2.10_
  - [ ] 4.3 Re-run the preservation tests and the full portal suite with `ng test --watch=false`
    - _Requirements: 3.1, 3.2, 3.3, 3.4, 3.5, 3.6_

- [ ] 5. Checkpoint
  - Ensure all tests pass, then check light, dark and RTL manually in Top Nav (2.11) and confirm with the user

## Notes

- The palette applies only in Top Nav. The Sidebar layout keeps the inline search.
- No new dependencies are added.
