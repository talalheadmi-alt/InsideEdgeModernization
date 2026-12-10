# Portal (Angular 22, Tailwind v4)

Project-wide rules (approval gates, commands, legacy parity) are in the repository root `AGENTS.md`.

## Map
- `src/app/core/`: singletons. `auth/`, `http/` (interceptors, `api-problem.ts`), `config/`, `navigation/`, `setup/`, `services/` (theme, sidebar, dropdown, `LiveDirectionality`, `DialogService`, `ConfirmDialogService`, `ToastService`).
- `src/app/layout/`: app shell (`AppLayoutComponent`, sidebar, header, user dropdown).
- `src/app/pages/<feature>/`: one folder per feature; feature-only components go in `<feature>/components/`. Setup screens: `pages/setup/<route>/`, routes in `pages/setup/setup.routes.ts`.
- `src/app/shared/components/`: `ui/` (primitives on `@spartan-ng/brain`), `form/`, `common/` (`component-card`, `page-breadcrumb`). Move a component here only when a second feature needs it. Form helpers: `shared/utils/form-errors.ts`.
- `src/styles.css`: Tailwind v4 `@theme` tokens and global utilities (`custom-scrollbar`, `no-scrollbar`, chart and calendar overrides). There is no `tailwind.config.js`; don't create one.

**New setup entity:** before creating one, read and follow the repository root `.kiro/steering/frontend-entity-components.md`.

## Angular
- Standalone is the default: no `NgModule`, no `standalone: true`; list every dependency in `imports`.
- Control flow blocks only: `@if`/`@else`, `@for (x of xs; track x.id)` (always with `track`), `@switch`. Never `*ngIf`, `*ngFor`, `*ngSwitch`.
- Inputs and outputs: match the file. Most use typed `@Input()` with defaults and `@Output() x = new EventEmitter<T>()`.
- New page: add the route with a descriptive `title`, under `AppLayoutComponent` for app pages or at top level for auth and error pages. Wrap content in `<app-page-breadcrumb [pageTitle]="'…'">` and card sections in `<app-component-card [title]="'…'">`.
- Write English strings directly. Don't add translation libraries (`TranslatePipe`, i18n files).
- Icons: inline SVG sized with `w-*`/`h-*`, using `fill-current`/`stroke-current` so they inherit the text color.

## Styling
- Use theme tokens only, never hex colors or inline `style="…"`:
  - Colors: `brand`, `gray` (+ `gray-dark`), `blue-light`, `orange` (25–950), `success`, `error`, `warning`. `ink` and `gold-500` are for the landing page.
  - Type: `font-sans` (Inter), `text-title-sm/lg`, `text-heading-one…six`.
  - Shadows: `shadow-theme-xs…xl`, `shadow-focus-ring`, `shadow-datepicker`, `shadow-tooltip`.
  - Breakpoints: `2xsm` 375, `xsm` 425, `sm`, `md`, `lg`, `xl`, `2xl`, `3xl` 2000.
- Dark mode is the `.dark` class on `<html>`; give every styled element `dark:` variants. Surfaces: page, sidebar, header `dark:bg-gray-950`; cards, dialogs, popovers, inputs `dark:bg-gray-900`; borders `dark:border-gray-800`; hover `dark:hover:bg-white/[0.04]`. `gray` is neutral.
- The sidebar is dark in both themes (its `<aside>` has `dark`): style its children through `dark:` variants.

## RTL
- RTL is `dir="rtl"` on `<html>`, saved as `localStorage` `dir`, toggled in `UserDropdownComponent` and restored in `AppComponent`. Every component must work in RTL.
- Use logical utilities: `ms/me`, `ps/pe`, `start/end`, `border-s/e`, `rounded-s/e`, `text-start/end` (or paired `ltr:`/`rtl:` variants). Never bare `ml/mr/pl/pr/left/right/text-left/text-right`.
- Flip directional arrows, breadcrumb chevrons and pagination icons with `rtl:rotate-180` or `rtl:-scale-x-100`. Don't flip Flatpickr month arrows: they follow the timeline.
