# Bugfix Design: Table Row Readability

## Overview

The shared `DataTableComponent` (`ui/portal/src/app/shared/components/ui/data-table/data-table.component.ts`) renders all setup lists, including Office Codes. Its template styles the header, rows, and cells with near-identical colors, so rows read as one flat, noisy white plane. The fix changes Tailwind classes in that template only. No inputs, outputs, data flow, or other components change.

Key decisions:

- Fix in the shared component so every setup list is corrected at once.
- Use existing theme tokens (`gray`, `text-theme-xs`) and dark variants, as AGENTS.md requires. No new dependencies and no new colors.
- Use hover and divider contrast instead of zebra striping. Stripes add visual noise, and the report is about noise.
- Keep the card and the outer table border unchanged to limit scope.

## Glossary

- **Data table**: the shared `DataTableComponent` that renders setup lists.
- **First column**: the leftmost data column, used as the record identifier.
- **Inactive row**: a row whose `rowClass` returns a muted style.

## Bug Details

The bug appears whenever the data table renders. Header and body share one white surface, dividers and hover are almost invisible, and all cells have the same color and weight. It is most visible on Office Codes (requirements 1.1 to 1.5).

## Expected Behavior

The table shows a tinted header, visible dividers and hover, an emphasized first column with softer secondary cells, aligned numbers, and compact rows, in light and dark themes (requirements 2.1 to 2.6). Sorting, badges, custom cells, loading and empty states, row actions, RTL, and scrolling stay unchanged (requirements 3.1 to 3.8).

## Hypothesized Root Cause

| Clause | Current class in the template | Problem |
|---|---|---|
| 1.1 | `thead` uses `bg-white dark:bg-gray-900` | Same surface as the body. |
| 1.2 | `border-gray-100`, `divide-gray-100`, dark `divide-white/5` | #f5f5f5 on white has almost no contrast in light mode. |
| 1.3 | Every `td` uses `text-gray-700 dark:text-gray-300` | No emphasis on the identifier column. |
| 1.4 | `hover:bg-gray-50/50`, `dark:hover:bg-white/2` | 50% of a very light gray is invisible. |
| 1.5 | No `tabular-nums` | Digits do not align. |
| 2.6 | `py-4` on cells | Rows are tall, so fewer rows fit. |

## Fix Implementation

All changes are in the component's inline template.

```mermaid
flowchart LR
  A[thead] -->|tinted bg, uppercase semibold labels| B[Header distinct]
  C[tbody] -->|visible dividers, hover tint| D[Rows separated]
  E[td] -->|first col strong, others soft, tabular-nums| F[Less noise]
```

Template changes:

The neutral gray scale in `styles.css` is very pale in light mode (`gray-50` is #fafafa, `gray-100` is #f5f5f5, `gray-200` is #e5e5e5), so light mode needs the stronger steps below to be clearly visible.

1. `thead`: `bg-gray-100 dark:bg-white/[0.04]`, `border-b border-gray-300 dark:border-gray-800`.
2. `th`: `text-theme-xs font-semibold uppercase tracking-wide text-gray-700 dark:text-gray-400`. Sort button hover color stays.
3. `tbody`: `divide-y divide-gray-200 dark:divide-gray-800`.
4. `tr`: `hover:bg-brand-50 dark:hover:bg-white/[0.04]` with `transition-colors`, so the hovered row has a visible blue tint in light mode. The `[class]="rowClass(row)"` binding stays, and the `[class.opacity-60]` binding stays.
5. `td`: padding `py-3`. The first cell in each row gets `font-medium text-gray-900 dark:text-white/90`, bound on `$first` from `@for` (see item 8 for inactive rows).
6. `td` for `integer` and `decimal` kinds: add `tabular-nums`.
7. Skeleton and empty-state cells use the same `py-3` padding so the loading layout does not jump.
8. Inactive rows: `rowClass` returns `text-gray-400 dark:text-gray-500`, and a cell color class would override it. Move the default color from `td` to `tr` (`text-gray-700 dark:text-gray-400`) so cells inherit it. When `rowClass(row)` is non-empty, the `tr` uses that value instead of the default. The first cell always adds `font-medium`, and adds `text-gray-900 dark:text-white/90` only when `rowClass(row)` is empty.

Components and interfaces: no change to `DataTableColumn`, `DataTableSort`, inputs, outputs, `DataTableCellDirective`, or `formatCell`. `SetupTableComponent` is unchanged. There are no data model changes.

Error handling: no new error paths. Loading and empty states keep their markup and only receive the matching padding.

## Testing Strategy

Property-based testing does not fit. This is a visual styling change, so tests are example-based component tests (Karma and Jasmine, `data-table.component.spec.ts`) plus a manual visual check.

- Exploration test (fails before the fix): assert `thead` does not have `bg-white`, the `tbody` divider class is not `divide-gray-100`, and the first body cell has `font-medium` while the second does not. Validates 1.1 to 1.3.
- Fix checking: assert the header has a tinted background class and uppercase semibold `th`, rows carry the hover class, decimal cells carry `tabular-nums`, and cells use `py-3`. Validates 2.1 to 2.6.
- Preservation (pass before and after): existing spec cases for formatting, row actions, sorting cycle with `aria-sort`, custom cell template, skeleton and empty state. Add checks that the flag cell still shows the Yes badge, an inactive `rowClass` row does not get the strong first-cell color, and that no physical directional classes (`text-left`, `pl-`, `pr-`) were added. Validates 3.1 to 3.8.
- Manual check: open Office Codes in light mode first, then dark, and confirm the header band, row dividers, and hover tint are clearly visible at normal viewing distance.
