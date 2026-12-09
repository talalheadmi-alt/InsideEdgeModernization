# Bugfix Requirements Document

## Introduction

The shared data table used by the setup list pages (for example Office Codes) is hard to read. Header, rows, and card all share the same white surface. The row dividers are almost invisible. Every cell uses the same text color and weight, so rows look flat and noisy. The hover state is also barely visible. The fix applies to the shared data table component, so every setup list benefits.

## Bug Analysis

### Current Behavior (Defect)

The table has no visual hierarchy. Header and body are both white, row separators are nearly invisible, and all cell text looks the same.

1.1 WHEN a data table renders THEN the system shows the header row on the same white background as the body rows, so the header does not stand apart from the data.
1.2 WHEN a data table renders more than one row THEN the system separates rows with a divider that is almost invisible, so rows blend into one white plane.
1.3 WHEN a row contains several columns THEN the system renders every cell with the same text color and weight, so no column identifies the record and the row looks noisy.
1.4 WHEN the pointer is over a row THEN the system applies a hover tint that is nearly invisible, so the user cannot tell which row is targeted.
1.5 WHEN numeric values appear in a column THEN the system renders them with proportional digits, so numbers in neighboring rows do not line up.

### Expected Behavior (Correct)

The table has a clear header, visible but light row separators, one emphasized identifier column, quieter secondary cells, and a visible hover state, in both light and dark themes.

2.1 WHEN a data table renders THEN the system SHALL show the header row on a clearly visible gray background, including in light theme, with small, semibold, uppercase, letter-spaced labels in a darker text color, distinct from the body rows.
2.2 WHEN a data table renders more than one row THEN the system SHALL separate rows with a divider that is clearly visible against a white row in light theme and against the dark surface in dark theme.
2.3 WHEN a row is rendered THEN the system SHALL show the first column in a stronger color and weight than the remaining columns, and SHALL show remaining columns in a softer color.
2.4 WHEN the pointer is over a row THEN the system SHALL apply a clearly visible tinted hover background in both light and dark theme.
2.5 WHEN integer or decimal columns are rendered THEN the system SHALL use tabular (fixed-width) digits so values align across rows.
2.6 WHEN a data table renders THEN the system SHALL use row padding that is compact enough to show more rows without crowding the cell text.

### Unchanged Behavior (Regression Prevention)

3.1 WHEN a user clicks a sortable column header THEN the system SHALL CONTINUE TO cycle sort ascending, descending, then default, and expose the matching `aria-sort` value.
3.2 WHEN a flag or boolean cell is rendered THEN the system SHALL CONTINUE TO show the Yes/No badge.
3.3 WHEN a column has a custom cell template THEN the system SHALL CONTINUE TO render that template inside the cell.
3.4 WHEN a row is inactive THEN the system SHALL CONTINUE TO show it muted through the `rowClass` input, and the muted style SHALL remain visibly different from active rows.
3.5 WHEN the table is loading with no rows THEN the system SHALL CONTINUE TO show skeleton rows, and WHEN it has no rows after loading THEN the system SHALL CONTINUE TO show the empty-state text.
3.6 WHEN a row actions template is provided THEN the system SHALL CONTINUE TO render it in the last, narrow column.
3.7 WHEN the page uses right-to-left direction THEN the system SHALL CONTINUE TO align cells with logical properties.
3.8 WHEN the table content is wider than the container THEN the system SHALL CONTINUE TO scroll inside the table container with the sticky header.
