# Date Picker Behind Dialog Bugfix Design

## Overview

The date picker calendar opens behind popup dialogs, so users cannot pick a date (for example in New Payroll Schedules record). The fix is made once in the shared `DateInputComponent`, so every date field in the system is covered. No dependency is added, the form value format is unchanged, and the existing calendar theme CSS stays as is.

## Glossary

- **Bug_Condition (C)**: A `DateInputComponent` whose input is inside a CDK dialog overlay pane (`.cdk-overlay-pane`) and whose calendar is opened.
- **Property (P)**: The calendar is rendered in the same top layer as the dialog, above it, fully visible and clickable.
- **Preservation**: Behaviour for date inputs outside dialogs, the value format, min/max, close behaviour, and the dashboard static calendar.
- **Top layer**: The browser layer used by elements with the `popover` attribute. Content in it always paints above content outside it.
- **DateInputComponent**: `shared/components/form/date-input/date-input.component.ts`, a flatpickr wrapper used by `DynamicFormComponent`.

## Bug Details

### Bug Condition

Angular CDK 22 renders each overlay host as `div.cdk-overlay-popover` with `popover="manual"`, which puts the dialog in the top layer. Flatpickr appends its calendar to `document.body`, which is outside the top layer, so the calendar paints behind the dialog regardless of z-index.

```
FUNCTION isBugCondition(X)
  INPUT: X = { dateInput, calendarOpen }
  RETURN X.calendarOpen
     AND X.dateInput.element.closest('.cdk-overlay-pane') != null
END FUNCTION
```

### Examples

- New Payroll Schedules record: Start Date opened, calendar hidden behind the dialog footer, "Start Date is required" stays.
- Edit Payroll Schedules record: Pay Date calendar is cut off below the dialog (visible in the user's screenshot).
- Any setup dialog with a `date` or `dateTime` field behaves the same.
- Outside a dialog the calendar already works (not a bug case).

## Expected Behavior

### Preservation Requirements

- Outside a dialog the calendar opens below (or above when short of space) its input and is appended to `body`.
- The form value stays `yyyy-MM-ddT00:00:00` or `null`; the input shows `yyyy-mm-dd`.
- `minDate` and `maxDate` still restrict dates.
- Outside click and Escape still close the calendar.
- The dashboard statistics range picker (`static: true`) is unchanged.
- Light, dark and RTL styling from `styles.css` is unchanged.

## Hypothesized Root Cause

1. **Top layer stacking (confirmed)**: the CDK overlay host is a popover in the top layer; the body-appended calendar is below it. The current `onOpen` z-index of 100000 cannot change this.
2. **Position math**: flatpickr positions with page scroll offsets, which are wrong inside the fixed overlay host, so a calendar simply moved into the pane would be misplaced. A custom position function is required.
3. **Clipping**: `static: true` would put the calendar inside the dialog body, which clips it (`overflow-y: auto`, `overflow-hidden`).

## Fix Implementation

### Changes Required

File: `ui/portal/src/app/shared/components/form/date-input/date-input.component.ts`

1. In `ngAfterViewInit`, find `pane = input.closest('.cdk-overlay-pane')`. When it exists, pass `appendTo: pane` to flatpickr; otherwise keep the default.
2. When `pane` exists, pass a `position` function that sets `position: fixed`, viewport `top`/`left` from `getBoundingClientRect()`, places the calendar below or above the input, clamps it to the viewport, and sets `pointer-events: auto` (the popover host has `pointer-events: none`).
3. Add a capturing `scroll` listener on `window` while the calendar is open that calls the position function again; remove it in `onClose` and `ngOnDestroy`.
4. Remove the ineffective `calendarContainer.style.zIndex` assignment.
5. No changes to `DynamicFormComponent`, setup screens or `styles.css`.

Rejected alternatives: turning popovers off globally via `OVERLAY_DEFAULT_CONFIG` (changes layering of every overlay) and `static: true` (clipped by the dialog body).

## Testing Strategy

### Validation Approach

Two phases: show the bug on unfixed code, then confirm the fix and preservation. This is UI layering, so example-based Karma/Jasmine tests are used and property-based testing does not apply.

### Exploratory Bug Condition Checking

Open a dialog through `DialogService` with an `app-date-input`, open the calendar, and check the calendar's parent and `document.elementFromPoint` at its centre. On unfixed code the parent is `body` and the hit element is the dialog or backdrop. This confirms the top-layer root cause; if it does not, re-check hypotheses 2 and 3.

### Fix Checking

For every input where `isBugCondition` holds, the calendar is a descendant of the dialog's `.cdk-overlay-pane`, is hit by `elementFromPoint` at its centre, and stays attached to its input after the dialog body scrolls.

### Preservation Checking

Observe on unfixed code, then assert the same after the fix:

- Outside a dialog the calendar parent is `body`.
- Picking, typing and clearing give `yyyy-MM-ddT00:00:00` or `null`.
- Dates outside `minDate`/`maxDate` cannot be picked.
- Escape and outside click close the calendar.
- Existing `form-controls.spec.ts` cases still pass.

### Unit Tests

- Calendar parent inside and outside a dialog.
- Position function: below, above (low space), horizontal clamp.
- Scroll listener added on open and removed on close and destroy.

### Integration Tests

- New Payroll Schedules: pick Start Date, End Date and Pay Date, fill Payroll Number and W-2 Year, Create succeeds.
- Another setup dialog with a date field, in light, dark and RTL.
