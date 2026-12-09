# Bugfix Design

## Overview

In Top Nav layout, the header search is an inline input with an attached dropdown. Apex opens a centered command palette over a dimmed page instead. The fix makes `MenuSearchComponent` render a trigger button in Top Nav that opens that palette, and leaves the Sidebar layout unchanged.

## Glossary

- **Palette**: the centered dialog with an input and a "Pages" list.
- **Trigger**: the header button that opens the palette.
- **Top Nav**: the Customize layout where `CustomizeService.isTopNav()` is true.

## Bug Details

### Bug Condition

The bug appears when Top Nav is selected and the user starts a search, by clicking the header search or pressing Ctrl/Cmd+K. The component only focuses an inline input and shows a dropdown under it after typing.

```
FUNCTION isBugCondition(X)
  INPUT: X of type SearchInteraction (layout, action)
  RETURN X.layout = 'topnav' AND X.action IN {click search, press Ctrl/Cmd+K}
END FUNCTION
```

### Examples

- Top Nav, click search: an inline input is focused and nothing else shows. Expected: a centered palette lists pages.
- Top Nav, press Ctrl+K: the inline input is focused. Expected: the palette opens, and a second press closes it.
- Top Nav, type "count": a dropdown under the input shows "Countries". Expected: the same match shown as an icon row inside the palette.

## Expected Behavior

### Expected Behavior Properties

For any interaction where `isBugCondition` holds, the system opens the palette with a focused input and a "Pages" list, filters with the existing menu search, navigates on Enter or click, and closes on Escape or backdrop click. This covers requirements 2.1 to 2.11.

```
FOR ALL X WHERE isBugCondition(X) DO
  result := search'(X)
  ASSERT palette is open AND input is focused AND rows come from NavigationService
END FOR
```

### Preservation Requirements

For any interaction where `isBugCondition` does not hold (Sidebar layout), behavior is identical to the current code: the inline input and dropdown, Ctrl/Cmd+K focusing the input, the same matching and the same navigation. The header composition and layout offsets are unchanged. This covers requirements 3.1 to 3.6.

```
FOR ALL X WHERE NOT isBugCondition(X) DO
  ASSERT search(X) = search'(X)
END FOR
```

## Hypothesized Root Cause

`MenuSearchComponent` has a single template, an inline combobox. It does not read `CustomizeService`, so Top Nav gets the same UI as the Sidebar layout. Its Ctrl/Cmd+K handler only calls `focus()`, and `results` is empty for an empty term, so there is nothing to browse.

## Fix Implementation

### Changes Required

`MenuSearchComponent` (`layout/header/menu-search/menu-search.component.ts`)

- Inject `CustomizeService` as `customize` and switch the template on `customize.isTopNav()`.
- Add `paletteOpen = signal(false)`, `openPalette()` and `closePalette()`. `closePalette()` clears `term` and `highlighted`, and restores focus to the trigger if it exists.
- Make `results` return `navigation.search(term)` for a non-empty term, `navigation.browse()` for an empty term in Top Nav, and an empty list otherwise (Sidebar keeps today's behavior).
- In `onShortcut`, toggle the palette in Top Nav and call `focus()` otherwise.
- Share `onKeydown` between both inputs. In palette mode Escape closes it, and after a highlight change the row is scrolled into view with `scrollIntoView({ block: 'nearest' })`.
- Add an effect that closes the palette when the layout changes away from Top Nav.

Palette template (Top Nav only, theme tokens, `dark:` variants, logical utilities, no new dependency):

- Backdrop `fixed inset-0 z-[60] bg-gray-900/50`, click closes.
- Panel with `role="dialog" aria-modal="true" aria-label="Search"`, `mx-auto mt-[12vh] w-full max-w-lg rounded-xl border bg-white shadow-theme-lg dark:border-gray-800 dark:bg-gray-900`.
- Input row with a search icon and a `role="combobox"` input with `aria-controls` and `aria-activedescendant`, placeholder "Type a command or search...".
- "Pages" heading and a `role="listbox"` of `role="option"` rows with a document icon, label and path, `custom-scrollbar max-h-80 overflow-y-auto`, and a "No screens found." empty state.
- Trigger: a button styled like the current input shell with "Search anything..." and the shortcut hint, `aria-haspopup="dialog"`.

`NavigationService` (`core/navigation/navigation.service.ts`)

- Add `browse(limit = 8): NavSearchResult[]` returning the first entries of `searchIndex()`.

```mermaid
flowchart LR
  Header[app-header] --> MS[MenuSearchComponent]
  MS -->|Sidebar| Inline[Inline input + dropdown]
  MS -->|Top Nav| Trigger[Trigger button]
  Trigger -->|click or Ctrl/Cmd+K| Palette[Palette overlay]
  Palette --> Nav[NavigationService.search / browse]
  Palette -->|Enter or click| Router[Router.navigateByUrl]
```

### Error Handling

- Menu not loaded or empty: the palette shows "No screens found." and the header renders without errors.
- Enter with no highlighted row does nothing.
- If the layout changes while the palette is open, the effect closes it and focus restore is skipped when the trigger is absent.

## Testing Strategy

### Fix Checking

An exploration test sets Top Nav, clicks the search and asserts a `role="dialog"` palette with a focused input and a "Pages" list. It fails on the current code. After the fix, example tests cover filtering, Ctrl/Cmd+K open and close, row content and `aria-selected`, ArrowDown/ArrowUp wrapping, Enter and click navigation, Escape and backdrop close with the term cleared, the empty state, and ARIA roles with focus restore.

### Preservation Checking

Tests written before the fix assert the Sidebar behavior (inline input, dropdown filtering, navigation, Ctrl+K focusing the input) and the header composition in both layouts. They pass on unfixed code and must still pass after it. `navigation.service.spec.ts` gains a `browse` test.

### Integration and Manual

Run the full suite with `ng test --watch=false`. Check light, dark and RTL manually in Top Nav, including that the palette covers the header.

Property-based tests are not used. The change is UI rendering and keyboard interaction on top of an already tested pure search function, so the example-based Karma/Jasmine tests above fit better.
