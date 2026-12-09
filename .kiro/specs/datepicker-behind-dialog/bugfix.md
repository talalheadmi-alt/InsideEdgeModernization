# Bugfix Requirements Document

## Introduction

In the portal, the date picker calendar opens behind the popup dialog instead of on top of it. This happens in every dialog that has a date field, for example New/Edit Payroll Schedules record (Pay Date, Start Date, End Date). The user cannot see or click the calendar, so required date fields stay empty and a Payroll Schedule cannot be created. The fix must apply to every date picker in the system, and the calendar must keep the existing theme styling (light and dark).

## Bug Analysis

### Current Behavior (Defect)

1.1 WHEN a user opens a date picker (`app-date-input`) that is inside a dialog THEN the system renders the calendar behind the dialog and its backdrop, so it is partly or fully hidden.

1.2 WHEN the calendar is hidden behind the dialog THEN the system leaves the date field empty or unconfirmed, shows "Start Date is required", and the user cannot create the record (for example a Payroll Schedule).

1.3 WHEN any other form built from the shared date field (dynamic form `date` and `dateTime` fields) is shown in a dialog THEN the system shows the same hidden calendar.

### Expected Behavior (Correct)

2.1 WHEN a user opens a date picker inside a dialog THEN the system SHALL show the calendar above the dialog and backdrop, fully visible and clickable, positioned next to its input.

2.2 WHEN a user picks a date from the calendar inside a dialog THEN the system SHALL set the form value, clear the required error, and allow the record to be saved.

2.3 WHEN any `app-date-input` is used inside any dialog THEN the system SHALL apply the same correct layering without per-screen changes.

2.4 WHEN the calendar is open in a dialog and the dialog body scrolls or the window resizes THEN the system SHALL keep the calendar attached to its input.

### Unchanged Behavior (Regression Prevention)

3.1 WHEN a date picker is used outside a dialog THEN the system SHALL CONTINUE TO open the calendar below (or above, when space is short) its input.

3.2 WHEN a date is picked, typed or cleared THEN the system SHALL CONTINUE TO write `yyyy-MM-ddT00:00:00` or `null` to the form control and show `yyyy-mm-dd` in the input.

3.3 WHEN `minDate` or `maxDate` is set THEN the system SHALL CONTINUE TO restrict selectable dates.

3.4 WHEN the user clicks outside the calendar or presses Escape THEN the system SHALL CONTINUE TO close the calendar, and Escape in a dialog SHALL CONTINUE TO close only the calendar first.

3.5 WHEN the dashboard statistics chart range picker (static flatpickr) is used THEN the system SHALL CONTINUE TO work unchanged.

3.6 WHEN the theme is light or dark, or the layout is RTL, THEN the system SHALL CONTINUE TO apply the existing calendar styling.
