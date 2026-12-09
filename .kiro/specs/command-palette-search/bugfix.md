# Bugfix Requirements Document

## Introduction

The portal header search (`app-menu-search`) is an inline text input. Typing in it opens a small dropdown list attached under the input. In Apex, when Customize is set to Top Nav, the header search is a trigger that opens a centered command palette: a modal panel over a dimmed page, with its own focused input ("Type a command or search...") and a "Pages" group listing the screens, one row per screen with an icon, and keyboard navigation.

Scope: the palette applies only when the Customize layout is Top Nav. The Sidebar layout keeps the current inline search. The palette searches the same data as today, the screens of the user's menu from `NavigationService`.

## Bug Analysis

### Current Behavior (Defect)

With Top Nav selected, clicking the header search focuses an inline input. Nothing opens until the user types, and results appear in a dropdown under the input, clipped to the input width, without a page group or icons and without dimming the page.

1.1 WHEN Top Nav is selected and the user clicks the header search THEN the system focuses an inline input and shows no panel until text is typed
1.2 WHEN Top Nav is selected and the user types a term THEN the system shows a results dropdown anchored under the header input instead of a centered palette over a dimmed page
1.3 WHEN Top Nav is selected and the user opens the search with an empty term THEN the system lists no screens, so the user cannot browse pages
1.4 WHEN Top Nav is selected and the user presses Ctrl/Cmd+K THEN the system only focuses the inline input and does not open a palette
1.5 WHEN Top Nav is selected and results are shown THEN the system renders plain label and path text rows without a "Pages" group heading or an icon per row

### Expected Behavior (Correct)

2.1 WHEN Top Nav is selected and the user clicks the header search THEN the system SHALL open a centered palette over a dimmed backdrop, with a focused input whose placeholder is "Type a command or search..."
2.2 WHEN the palette is open and the user types a term THEN the system SHALL filter the screens inside the palette using the existing menu search
2.3 WHEN the palette opens with an empty term THEN the system SHALL list the user's available screens under a "Pages" heading
2.4 WHEN Top Nav is selected and the user presses Ctrl/Cmd+K THEN the system SHALL open the palette, and SHALL close it if it is already open
2.5 WHEN a screen row is displayed THEN the system SHALL show an icon, the screen label and its folder path, and SHALL highlight the active row
2.6 WHEN the user presses ArrowDown or ArrowUp THEN the system SHALL move the highlight through the rows, wrapping at both ends, and SHALL keep the highlighted row scrolled into view
2.7 WHEN the user presses Enter or clicks a row THEN the system SHALL navigate to that screen and close the palette
2.8 WHEN the user presses Escape or clicks the backdrop THEN the system SHALL close the palette and SHALL clear the term
2.9 WHEN the term matches no screen THEN the system SHALL show a "No screens found." message
2.10 WHEN the palette is open THEN the system SHALL expose dialog and listbox roles with `aria-activedescendant`, keep focus in the input, and return focus to the header trigger on close
2.11 WHEN the palette is shown in light or dark theme or in RTL THEN the system SHALL use theme tokens, `dark:` variants and logical properties

### Unchanged Behavior (Regression Prevention)

3.1 WHEN the user searches in either layout THEN the system SHALL CONTINUE TO match screens by label and folder path using `NavigationService.search`
3.2 WHEN the user selects a screen THEN the system SHALL CONTINUE TO navigate with `Router.navigateByUrl` to that screen's URL
3.3 WHEN the header is rendered THEN the system SHALL CONTINUE TO show the search with the Ctrl K or ⌘ K hint on desktop widths, the theme toggle, the Customize button and the user menu
3.4 WHEN the user's menu has not loaded or has no screens THEN the system SHALL CONTINUE TO render the header without errors
3.5 WHEN the Sidebar layout is selected THEN the system SHALL CONTINUE TO show the inline search input with its dropdown and Ctrl/Cmd+K focusing the input
3.6 WHEN either layout is selected THEN the system SHALL CONTINUE TO lay out the header, sidebar and content as before
