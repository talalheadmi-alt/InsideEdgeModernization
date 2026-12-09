# Implementation Plan: Date Picker Behind Dialog

## Overview

Fix the date picker calendar rendering behind dialogs in the shared `DateInputComponent`. Tasks run in order: failing exploration test, preservation tests, fix, then regression checks.

## Tasks

- [x] 1. Write bug condition exploration test
  - **Property 1: Bug Condition** - Calendar opens above the dialog
  - In `form-controls.spec.ts`, open a dialog through `DialogService` containing `app-date-input`, open the calendar, and assert the calendar is inside `.cdk-overlay-pane` and is hit by `elementFromPoint` at its centre
  - Run on unfixed code; expected outcome: the test FAILS (calendar is a child of `body`), which confirms the bug
  - _Requirements: 1.1, 1.3_

- [x] 2. Write preservation tests (BEFORE implementing the fix)
  - **Property 2: Preservation** - Behaviour outside dialogs and value format
  - Observe on unfixed code: calendar parent is `body` outside a dialog; value is `yyyy-MM-ddT00:00:00` or `null`; min/max restrict dates; Escape and outside click close the calendar
  - Write tests for these observations and run on unfixed code; expected outcome: tests PASS
  - _Requirements: 3.1, 3.2, 3.3, 3.4_

- [ ] 3. Fix the date picker layering

  - [x] 3.1 Implement the fix in `DateInputComponent`
    - Append the calendar to the closest `.cdk-overlay-pane` when present, otherwise to `body`
    - Add the fixed-position `position` function with below/above placement, viewport clamping and `pointer-events: auto`
    - Reposition on scroll while open, remove listeners on close and destroy, remove the ineffective z-index code
    - _Bug_Condition: isBugCondition(X) where X.dateInput.element.closest('.cdk-overlay-pane') != null and X.calendarOpen_
    - _Expected_Behavior: calendar is inside the dialog pane, above it, visible and clickable (2.1, 2.2, 2.3, 2.4)_
    - _Preservation: outside-dialog behaviour, value format, min/max, close behaviour, dashboard static picker (3.1, 3.2, 3.3, 3.4, 3.5, 3.6)_
    - _Requirements: 2.1, 2.2, 2.3, 2.4, 3.1, 3.2, 3.3, 3.4, 3.5, 3.6_

  - [x] 3.2 Verify the bug condition exploration test now passes
    - **Property 1: Expected Behavior** - Calendar opens above the dialog
    - Re-run the test from task 1; do not write a new test
    - _Requirements: 2.1, 2.3_

  - [ ] 3.3 Verify the preservation tests still pass
    - **Property 2: Preservation** - Behaviour outside dialogs and value format
    - Re-run the tests from task 2
    - _Requirements: 3.1, 3.2, 3.3, 3.4_

  - [ ] 3.4 Add unit tests for the position function and scroll listener
    - In `form-controls.spec.ts`, test placement below the input, above when space below is short, and horizontal clamping to the viewport
    - Test that the capturing `scroll` listener is added on open and removed on close and on destroy
    - Test that the calendar stays attached to its input after the dialog body scrolls
    - _Requirements: 2.1, 2.4_

- [ ] 4. Checkpoint: ensure all tests pass
  - Run `npm run test:ci` in `ui/portal`; ask the user if questions arise

- [ ] 5. Run integration checks
  - Open New Payroll Schedules, pick Start Date, End Date and Pay Date from the calendar, fill Payroll Number and W-2 Year, and confirm Create succeeds; if it still fails, inspect the server problem details
  - Check one other setup dialog with a date field in light, dark and RTL
  - _Requirements: 1.2, 2.2, 2.3, 3.6_

## Notes

- The ineffective z-index in `onOpen` is removed because the top layer ignores z-index.
- No new dependencies and no changes to `styles.css` are planned.
