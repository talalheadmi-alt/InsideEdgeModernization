# Light Mode Border Clarity Bugfix Design

## Overview

Light-theme borders use `gray-200` (`#e5e5e5`) for card, panel, popover, and table outlines, and `gray-100` (`#f5f5f5`) for dividers. Cards are white and the page is `gray-50`, so the edges nearly disappear. Chart grids use `#F3F4F6`. Dark theme uses `gray-800` on `gray-900`/`gray-950`, which reads clearly.

Templates pair a light border with a `dark:` border (`border-gray-200 dark:border-gray-800`) in about 40 places. Editing each one would be noisy and easy to regress, so the fix uses one global light-only rule set plus one shared chart color helper.

Alternatives considered:

| Option | Result |
| --- | --- |
| Redefine `--color-gray-200` in `@theme` | Also darkens `bg-gray-200` skeletons and other fills. Rejected. |
| Edit every template | About 40 edits, easy to miss one, new templates regress. Rejected. |
| Global scoped rule (chosen) | One place, no template edits, dark theme untouched. The old class names stay, so a class name no longer matches the rendered color. A comment in the CSS explains this. |

## Glossary

- **Bug_Condition (C)**: The theme is light, and the element is outside any `.dark` container, and its border or divider color comes from `gray-100`, `gray-200`, the base border color, or a chart grid color of `#F3F4F6`.
- **Property (P)**: In that condition, the rendered border color is one step darker (`gray-100` to `gray-200`, `gray-200` to `gray-300`), and chart grid lines use `#e5e5e5`.
- **Preservation**: Every border outside the bug condition renders exactly as before: dark theme, the always-dark sidebar, `gray-300` and darker borders, and non-gray colors.
- **`.dark *` scope**: Any element that is a descendant of an element with the `dark` class. The `html` element has it in dark theme, and the sidebar `<aside>` has it in both themes.
- **Unlayered rule**: CSS outside every `@layer`. It wins over Tailwind's `utilities` layer.

## Bug Details

### Bug Condition

The bug appears when an element in light theme, outside any `.dark` container, gets its border from one of the light grays that are too close to white.

```pascal
FUNCTION isBugCondition(element)
  INPUT: element, an element with a resolved border or divider color
  OUTPUT: boolean

  RETURN NOT element.insideDarkScope
     AND ( element.borderUtility IN {border-gray-100, border-gray-200, divide-gray-100, divide-gray-200}
        OR (element.hasBorderWidth AND element.borderColorUnset)
        OR element.chartGridColor = '#F3F4F6' )
END FUNCTION
```

### Examples

- Setup list panel (`rounded-2xl border border-gray-200 bg-white`) on the `gray-50` page: edge is barely visible.
- `data-table` header (`border-b border-gray-100`) and body (`divide-y divide-gray-100`): rows blend together.
- `dialog-shell` header and footer dividers (`border-gray-100`): sections merge.
- Dashboard monthly-sales chart grid (`#F3F4F6`): plot area has no visible structure.
- Not affected: the sidebar user block (`border-gray-200 dark:border-gray-800` inside `<aside class="dark">`) stays dark, and an input with `border-gray-300` stays as is.

## Expected Behavior

### Preservation Requirements

- Dark theme borders, dividers, and chart grid lines stay at their current values (3.1).
- The sidebar keeps its dark borders in light theme (3.7).
- Inputs, selects, and outline buttons keep `gray-300` and their hover and focus states (3.2).
- Charts update on theme toggle without a reload (3.3).
- Sizes, padding, and radii do not change (3.4).
- Brand, success, warning, and error borders do not change (3.5).
- RTL logical border utilities keep working (3.6).
- The table header background, hover tint, and tabular digits from the table-row-readability fix stay (3.8).

### Fix Requirements

- Card, panel, popover, dialog, and table outlines render at least `gray-300` in light theme (2.1, 2.2).
- Row and section dividers render at least `gray-200` in light theme (2.2, 2.3).
- Chart grid lines render at least `gray-200` in light theme and return to the dark value in dark theme (2.4).
- The base border color is at least `gray-300` in light theme (2.5).
- The colors are defined in one global rule set and one helper (2.6).
- Contrast is at least 1.4:1 for outlines and 1.2:1 for dividers against white (2.8).

## Hypothesized Root Cause

1. **Light border steps are too light for the neutral scale.** The Apex-style neutral scale makes `gray-200` (`#e5e5e5`) about 1.26:1 against white. The earlier blue-tinted scale gave more visible borders, and the scale change made light borders weaker while dark ones stayed readable.
2. **Dividers use one step lighter again.** `gray-100` is about 1.1:1 against white, below the contrast of dark dividers.
3. **Chart grid colors are hard-coded.** `#F3F4F6` was kept from the old template and never updated with the scale. `statistics-chart` also has no theme subscription.
4. **Base border color is `gray-200` in light theme.** Elements with `border` and no color inherit it.

## Fix Implementation

### Changes Required

#### 1. Global override rules (`src/styles.css`)

Added after the `@layer base` block, outside any layer:

```css
/* Light theme only. Elements inside .dark (dark theme and the sidebar) keep their dark: variants.
   The class names are unchanged, so border-gray-200 renders as gray-300 here. */
.border-gray-200:not(.dark *) { border-color: var(--color-gray-300); }
.border-gray-100:not(.dark *) { border-color: var(--color-gray-200); }
.divide-gray-200:not(.dark *) > :not(:last-child) { border-color: var(--color-gray-300); }
.divide-gray-100:not(.dark *) > :not(:last-child) { border-color: var(--color-gray-200); }
```

Side variants (`border-b`, `border-t`, `border-s`, `border-e`) take their color from `border-color`, so they need no separate rule. State utilities such as `hover:border-gray-200` and important variants such as `border-gray-200!` are out of scope.

The override applies only outside `.dark`, and `dark:` variants apply only inside it, so the two never fight for the same element.

#### 2. Base border color (`@layer base`)

Change the default `border-color` for `*` from `var(--color-gray-200, currentColor)` to `var(--color-gray-300, currentColor)`, and add `.dark *` with `var(--color-gray-800, currentColor)` so dark theme and the sidebar keep a dark default.

#### 3. Chart grid color helper (`src/app/shared/utils/chart-colors.ts`)

```ts
export const CHART_GRID_LIGHT = '#e5e5e5'; // gray-200
export const CHART_GRID_DARK = '#1E2640';  // existing dark value

export function chartGridColor(isDark: boolean): string {
  return isDark ? CHART_GRID_DARK : CHART_GRID_LIGHT;
}
```

`monthly-sales-chart` and `statistics-chart` replace the hard-coded `#F3F4F6` with `chartGridColor(isDark)`. `monthly-sales-chart` already updates its grid on theme change. `statistics-chart` subscribes to `ThemeService` the same way and updates `grid.borderColor` on toggle.

#### 4. Data table (`data-table.component.ts`)

The global rules only lift row dividers to `gray-200` (about 1.26:1 on white), which is still faint for table rows. The `data-table` template gets explicit light classes:

- `thead`: `border-gray-300 bg-gray-100`, keeping `dark:border-gray-800 dark:bg-gray-900`.
- `tbody`: `divide-gray-300`, keeping `dark:divide-white/5`.
- Row hover: `hover:bg-gray-100`, keeping `dark:hover:bg-white/2`.

Because these use `gray-300`, the global rules do not touch them. This overlaps the table-row-readability spec (header background, hover tint). Whichever lands first sets these classes, and the other must keep them.

#### 5. Dialog and panel components

No template edits. `dialog-shell`, `component-card`, the select popover, the setup list panel, and the dashboard cards all use the covered classes. The setup search box already uses `gray-300` and stays as is.

### Error Handling

- The helper treats anything except `true` as light, so a missing theme value falls back to the visible light color.
- The overrides use only tokens that exist in `@theme`. If a token were missing, the declaration would be dropped and the original border would remain.

## Testing Strategy

Property-based testing does not fit this fix. The change is styling, configuration, and a two-value pure function, so example tests and a visual check cover it.

### Exploratory Bug Condition Checking

Write these before the fix and expect them to fail on unfixed code:

- Computed-style test (Karma): render a `.border-gray-200` element outside any `.dark` container and assert its color is `#d4d4d4`. It resolves to `#e5e5e5` on unfixed code.
- Contrast test: `gray-200` on white is at least 1.4:1. It is about 1.26:1 on unfixed code.
- Unit test: `chartGridColor(false)` is not `#F3F4F6`, and both charts' initial light grid color is `#e5e5e5`.

### Fix Checking

- The same tests pass after the fix.
- Divider check: `.border-gray-100` outside `.dark` resolves to `#e5e5e5`, and a `divide-gray-100` child resolves to `#e5e5e5`.
- Chart check: toggling the theme updates `grid.borderColor` in both charts.
- Contrast check: outlines at least 1.4:1, dividers at least 1.2:1 against white, and each at least the dark ratio.

### Preservation Checking

Run these on unfixed code first, and expect them to pass both before and after:

- Computed style of a `.border-gray-200.dark\:border-gray-800` element inside `.dark` is the dark value.
- Sidebar elements inside `<aside class="dark">` keep the dark border in light theme.
- `border-gray-300` inputs and `border-brand-*` elements keep their color.
- Existing unit tests and a production build pass.
- Manual visual check in light and dark theme and in RTL on the dashboard, a setup list page (table and panel), a dialog, a dropdown, and the profile page.

## Requirement Coverage

| Clause | Addressed by |
| --- | --- |
| 1.1, 2.1 | Global rule for `border-gray-200` |
| 1.2, 2.2 | Global rules for `border-gray-200`, `border-gray-100`, `divide-gray-100` |
| 1.3, 2.3 | Global rule for `border-gray-100` |
| 1.4, 2.4 | `chartGridColor` helper and theme subscription |
| 1.5, 2.5 | Base border color change |
| 1.6, 2.7 | Explicit table classes in `data-table` |
| 1.7, 2.6 | One rule set and one helper |
| 2.8 | Contrast tests |
| 3.1, 3.7 | `:not(.dark *)` scope and the dark base color |
| 3.2, 3.5 | Rules match only `gray-100` and `gray-200` utilities |
| 3.3 | Theme subscription updates chart options |
| 3.4, 3.6 | Only `border-color` changes |
| 3.8 | No change to table markup |
