# Bugfix Requirements Document

## Introduction

In light theme, the borders around cards, panels, tables, and charts are hard to see. Dark theme does not have this problem. White cards sit on a near-white page (`gray-50`), and the border color is a very light grey (`gray-200` for card edges, `gray-100` for table and dialog dividers). Chart grid lines use `#F3F4F6`, which is almost the same as white. In dark theme the borders (`gray-800`) are clearly visible against the `gray-900` card and `gray-950` page. The fix makes light-theme borders as clear as dark-theme borders, and leaves dark theme as it is.

## Bug Analysis

### Current Behavior (Defect)

In light theme, card and panel edges, table dividers, and chart grid lines have so little contrast with their white or near-white surroundings that the layout looks flat.

1.1 WHEN a card or panel (dashboard cards, the setup list panel, profile card, dialogs, popovers, dropdowns) renders in light theme THEN the system draws its border in `gray-200` on a white surface over a `gray-50` page, so the edge is barely visible.
1.2 WHEN a data table renders in light theme THEN the system draws the table outline in `gray-200`, and the header and row dividers in `gray-100`, so rows and header are hard to tell apart.
1.3 WHEN a section divider renders inside a card, dialog, or panel in light theme (for example the card header/body divider and the dialog header/footer dividers) THEN the system draws it in `gray-100`, so the sections look merged.
1.4 WHEN an ApexCharts chart renders in light theme THEN the system draws grid lines and axis borders in `#F3F4F6`, so the plot area has almost no visible structure.
1.5 WHEN the base border color applies to an element with no explicit border color in light theme THEN the system uses `gray-200`, which is too light on white.
1.6 WHEN a data table renders in light theme THEN the system shows a white header, `gray-100` row dividers, and a `gray-50/50` hover tint on white rows, so rows and header do not stand out the way they do in dark theme.
1.7 WHEN the same card, table, or chart renders in dark theme THEN the system shows clearly visible borders, so the two themes look inconsistent.

### Expected Behavior (Correct)

Light-theme borders have a clearly visible contrast against white and `gray-50` surfaces, comparable to the visible contrast of dark-theme borders.

2.1 WHEN a card or panel renders in light theme THEN the system SHALL draw its border in a darker neutral (at least `gray-300`) so the edge is clearly visible against the page and the card surface.
2.2 WHEN a data table renders in light theme THEN the system SHALL draw the table outline, the header divider, and the row dividers in a visible neutral, with the outline at least as strong as the card border and the row dividers at least `gray-200`.
2.3 WHEN a section divider renders inside a card, dialog, or panel in light theme THEN the system SHALL draw it in at least `gray-200`.
2.4 WHEN an ApexCharts chart renders in light theme THEN the system SHALL draw grid lines and axis borders in a visible neutral (at least `gray-200`), and SHALL switch them back to the existing dark value when the theme changes to dark.
2.5 WHEN the base border color applies to an element with no explicit border color in light theme THEN the system SHALL use a border color at least `gray-300`.
2.6 WHEN a light-theme border color is chosen THEN the system SHALL define it once as a shared theme token or global rule, so cards, tables, dialogs, and charts stay consistent without per-component hex values.
2.7 WHEN a data table renders in light theme THEN the system SHALL draw row dividers and the header divider in `gray-300`, show the header on a `gray-100` background, and show a visible `gray-100` row hover tint, so rows read as clearly as in dark theme.
2.8 WHEN light-theme border contrast is measured THEN the system SHALL give card and table outlines a contrast ratio of at least 1.4:1 against a white surface, and row and section dividers a ratio of at least 1.2:1, so each is at least as visible as its dark-theme counterpart (`gray-800` on `gray-900` is about 1.18:1).

### Unchanged Behavior (Regression Prevention)

3.1 WHEN the theme is dark THEN the system SHALL CONTINUE TO render every border, divider, and chart grid line with the current dark values (`gray-800`, `white/5`, `#1E2640`).
3.2 WHEN a form input, select, or outline button renders in light theme THEN the system SHALL CONTINUE TO use its existing `gray-300` border, and its hover and focus states SHALL remain unchanged.
3.3 WHEN a chart is re-rendered after a theme toggle THEN the system SHALL CONTINUE TO update the chart without a page reload.
3.4 WHEN the layout renders THEN the system SHALL CONTINUE TO use the same sizes, padding, and radii, since a border change SHALL NOT shift layout.
3.5 WHEN an element uses a brand, success, warning, or error border color THEN the system SHALL CONTINUE TO render that color unchanged.
3.6 WHEN the page uses right-to-left direction THEN the system SHALL CONTINUE TO draw borders with logical properties (`border-s`, `border-e`).
3.7 WHEN the sidebar renders (dark in both themes) THEN the system SHALL CONTINUE TO use its dark border values.
3.8 WHEN the table-row-readability fix is in place THEN the system SHALL CONTINUE TO show the header background, hover tint, and tabular digits it defines.
