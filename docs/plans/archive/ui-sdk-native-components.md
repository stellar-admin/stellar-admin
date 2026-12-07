# Native components on ui-sdk

Status: done (2026-12-07). Follow-up to the completed [remaining web components on ui-sdk](../ui-sdk-remaining-components.md) migration and the per-component ES module split. Covers the six native HTML/CSS components in `StellarAdmin.UI` where adopting `@ui-sdk/web` was evaluated: five migrated onto `@ui-sdk/web` (Accordion, Avatar, Segmented Control, Select and Progress) and one kept native after evaluation (Toggle & Toggle Group).

## Target end state

Agreed with Jerrie (2026-12-05): move Accordion, Avatar, Segmented Control, Select, Toggle / Toggle Group and Progress onto `@ui-sdk/web` (or add a ui-sdk Select companion alongside native `<select>`, to be decided in Stage 4), each emitting its own code-split ES module via `ModuleScript.AppendOnce` so pages only download JS for components they render. Keep Textarea and the remaining Tier 3 controls (Switch, Checkbox, Checkbox Group, Radio, Radio Group, Input, Input Group, Field, Label, Button, Pagination, Timeline and Separator) on native HTML and CSS.

## Progress tracker

| Stage | Component | Source | Approach | Status |
|---|---|---|---|---|
| 1 | Accordion | `TagHelpers/Accordion/`, `accordion.css` | Replace native `<details>`/`<summary>` with `@ui-sdk/web/accordion` | Done (2026-12-05) |
| 2 | Avatar | `TagHelpers/Avatar/`, `avatar.css` | Adopt `@ui-sdk/web/avatar` when `src` is present so broken/slow images show initials fallback | Done (2026-12-05) |
| 3 | Segmented Control | `TagHelpers/SegmentedControl/`, `segmented-control.css` | Replace hidden radios with `@ui-sdk/web/segmented-control` for sliding indicator and real `read-only` | Done (2026-12-06) |
| 4 | Select | `TagHelpers/NativeSelect/`, `TagHelpers/Select/`, `native-select.css`, `select.css` | Renamed native `<sa-select>` to `<sa-native-select>` (and admin `SelectEditor` to `NativeSelectEditor`); added composable `@ui-sdk/web/select` `<sa-select>` with `asp-items` shorthand | Done (2026-12-06) |
| 5 | Toggle & Toggle Group | `TagHelpers/Toggle/`, `TagHelpers/ToggleGroup/`, `toggle.css`, `toggle-group.css` | Keep native HTML/CSS (`@ui-sdk/web/toggle` is not form-associated and has no `read-only`) | Kept native (2026-12-07) |
| 6 | Progress | `TagHelpers/Progress/`, `progress.css` | Adopt `@ui-sdk/web/progress` to fix missing `progressbar` ARIA, add indeterminate state and support live client `.value` updates | Done (2026-12-07) |

## Stages

### Stage 1: Accordion (`<sa-accordion>`)

Replace the native `<details>` / `<summary>` implementation in `src/StellarAdmin.UI/TagHelpers/Accordion/` and `src/StellarAdmin.UI/Client/css/components/accordion.css` with `@ui-sdk/web/accordion` (`<ui-accordion>`, `<ui-accordion-item>`, `<ui-accordion-header>`, `<ui-accordion-trigger>`, `<ui-accordion-panel>`), registered as a `rolldown.config.js` entry (`accordion: "@ui-sdk/web/accordion"`).

- **Why switch:** HTML `<details>` has no native `disabled` attribute, so today `accordion.css` only sets `pointer-events: none` and keyboard users can still focus and toggle disabled items without `aria-disabled`. Moving to `@ui-sdk/web/accordion` fixes `disabled` on items, triggers, the root and `<fieldset disabled>`, adds smooth height animation via `--accordion-panel-height` and `data-starting-style` / `data-ending-style` (matching `<sa-collapsible>`), moves single-vs-multiple selection to the root, adds `collapsible="false"` and `.api` (`openAll()`, `closeAll()`), and keeps Find-in-page and hash deep-linking working via `hidden-until-found`.
- **Decisions to settle before coding:** Agree the Razor API for single vs. multiple mode (`multiple` on `<sa-accordion>` vs. keeping or retiring `<sa-accordion-item name="...">`), whether `value` on `<sa-accordion-item>` is optional with deterministic auto-generation, whether `collapsible` and `hidden-until-found` are exposed as attributes, and what heading element `<sa-accordion-item-title>` renders inside `<ui-accordion-header>` (e.g., `<h3>` or configurable heading level).
- **Callers to update:** `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_IndexDataGrid.cshtml` (row detail panels currently using `<sa-accordion-item name="...">`), `docs/DocsSamples/Pages/Accordion/`, `StellarAdmin.UI.Tests`, consumer skills and website docs/demos.

### Stage 2: Avatar (`<sa-avatar>`)

Adopt `@ui-sdk/web/avatar` (`<ui-avatar>`, `<img>`, `<ui-avatar-fallback>`) in `src/StellarAdmin.UI/TagHelpers/Avatar/AvatarTagHelper.cs` and `src/StellarAdmin.UI/Client/css/components/avatar.css`, registered as a `rolldown.config.js` entry (`avatar: "@ui-sdk/web/avatar"`).

- **Why switch:** Today `AvatarTagHelper` renders either `<img>` when `src` is set or `<span class="sa-avatar-fallback">` when `src` is absent. If an image URL 404s or loads slowly (for example in `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_ItemMedia.cshtml`), users see a broken image icon or empty circle instead of initials. `@ui-sdk/web/avatar` renders both the real `<img>` (preserving browser preloading, `srcset`, `loading="lazy"`) and `<ui-avatar-fallback>`, showing initials while loading and keeping them on error, with `data-loading-status` and `loadingstatuschange`.
- **Zero-JS fast path:** Emit `ModuleScript.AppendOnce(output, ViewContext, "avatar.js")` only when `Source != null` so initials-only avatars keep shipping 0 B of JS.
- **Decisions to settle before coding:** Confirm whether `<sa-avatar>` stays drop-in compatible with zero breaking API changes, whether to expose an optional `fallback-delay` attribute (matching `<ui-avatar-fallback delay="...">`), and how screen-reader text behaves when the fallback is shown so the person's `name` stays accessible in both loaded and fallback states.
- **Callers to verify:** `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_ItemMedia.cshtml`, `docs/DocsSamples/Pages/Avatar/`, `StellarAdmin.UI.Tests`, consumer skills and website docs/demos.

### Stage 3: Segmented Control (`<sa-segmented-control>`)

Replace the visually hidden native `<input type="radio">` implementation in `src/StellarAdmin.UI/TagHelpers/SegmentedControl/` and `src/StellarAdmin.UI/Client/css/components/segmented-control.css` with `@ui-sdk/web/segmented-control` (`<ui-segmented-control>`, `<ui-segmented-control-indicator>`, `<ui-segmented-control-item>`), registered as a `rolldown.config.js` entry.

- **Why switch:** Gains a sliding `<ui-segmented-control-indicator>` driven by ResizeObserver CSS variables (`--segmented-control-indicator-left/top/width/height`) with `data-activation-direction="none"` on first paint, real `read-only` via `ElementInternals` (dropping inline `onclick="return false"` from `ReadOnlyHandlers.Choice` so strict CSP works), native `name` / `required` / `form` / `reset` form participation, `orientation="vertical"`, `.api` and cancelable `valuechange`.
- **Decisions to settle before coding:** `ui-segmented-control` fires non-bubbling `valuechange` instead of a native bubbling `change` event and has no inner `input:checked`. Decide whether to add a thin `js/entries/segmented-control.js` wrapper that also dispatches a bubbling native `change` event (matching `ui-sa-icon-picker` and `ui-sa-collection-editor`) or update callers directly, and decide how `hx-include` works in `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_IndexPageList.cshtml` and `docs/DocsSamples/Pages/SegmentedControl/_ChangeEvent.cshtml`. Also confirm whether `orientation` (`Horizontal` / `Vertical`) should be added to `SegmentedControlTagHelper`.
- **Callers to update:** `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_IndexPageList.cshtml`, `EditorTemplates/Editors/SegmentedControl.cshtml`, `EditorTemplates/Compact/Editors/SegmentedControl.cshtml`, `docs/DocsSamples/Pages/SegmentedControl/`, `StellarAdmin.UI.Tests`, consumer skills and website docs/demos.

### Stage 4: Select (`<sa-select>` / `@ui-sdk/web/select`)

Introduce `@ui-sdk/web/select` (`<ui-select>`, `<ui-select-trigger>`, `<ui-select-value>`, `<ui-select-content>`, `<ui-select-item>`, `<ui-select-group>`, `<ui-select-group-label>`, `<ui-select-separator>`, `<ui-select-item-indicator>`, optional icons, clear button and search input) for fully themed dropdown selects.

- **Why adopt:** Native `<select>` popups are OS-rendered and mostly unstyleable. `@ui-sdk/web/select` provides themed popups and option rows, icons in both items and the trigger, multiple selection, clear button, search/filtering, async options, virtualization, `presentation="auto"` (bottom sheet on mobile touch), real `read-only` (no `ReadOnlyHandlers.ApplyToSelect` inline handlers) and `ElementInternals` form participation (`name`, `required`, `reset`, `form`, `auto-complete`).
- **Decisions to settle before coding:** This is the biggest API decision in the plan. Agree one of two paths with Jerrie before writing code:
  1. **Keep native `<sa-select>` and add a companion component** (or rename native `<sa-select>` to `<sa-native-select>` and make `<sa-select>` the composable ui-sdk component, matching shadcn/ui's `Native Select` + `Select` split).
  2. **Compatibility & admin panel integration:** Check how `asp-for`, `asp-items`, `SelectListGroup`, `CheckboxGroupModelBinderProvider` (for `multiple`), bubbling `change` events, `stellar-admin-panel.js` (`admin-dependent-field`, `focusRow` selectors and inline table editing in `Compact/Editors/Select.cshtml`) and `EditorTemplates/Editors/Select.cshtml` should work.
- **Bundle note:** `@ui-sdk/web/select` shares `ui-sdk-runtime`, `ui-sdk-popups`, `ui-sdk-lists` and `ui-sdk-sheet` chunks already emitted by `rolldown.config.js`, so pages with menus, popovers or dialogs pay only the select-specific delta.

### Stage 5: Toggle & Toggle Group (`<sa-toggle>`, `<sa-toggle-group>`)

Move `src/StellarAdmin.UI/TagHelpers/Toggle/` and `src/StellarAdmin.UI/TagHelpers/ToggleGroup/` onto `@ui-sdk/web/toggle` (`<ui-toggle>`, `<ui-toggle-icon>`, `<ui-toggle-group>`).

- **Why switch:** Today both tag helpers hide native `<input type="checkbox">` / `<input type="radio">` inside `<label>`, so screen readers announce them as checkboxes or radio buttons rather than `button` with `aria-pressed`, multi-select groups lack roving tabindex and arrow-key navigation, single-select groups cannot be deselected once picked, and `readonly` relies on inline `onclick="return false"`. `@ui-sdk/web/toggle` provides proper `aria-pressed` button semantics, single-tab-stop arrow navigation (`orientation`, `loop`), `deselectable`, `focusable-when-disabled`, `.api` and cancelable `pressedchange` / `valuechange`.
- **Key constraint to solve in design:** Per `@ui-sdk/web/docs/components/toggle.md`, `ui-toggle` and `ui-toggle-group` are **not form-associated** and have **no `read-only` option**, whereas StellarAdmin's `<sa-toggle>` and `<sa-toggle-group>` inherit `FieldInputBaseTagHelper` and are used as model-bound form editors (including `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/EditorTemplates/Editors/ToggleGroup.cshtml` with `asp-for`, `readonly` and `CheckboxGroupModelBinderProvider`).
- **Decisions to settle before coding:** Agree whether to build a thin `js/entries/toggle.js` wrapper (or small `@ui-sdk/core` primitive composing `toggle`/`toggleGroup`) that keeps hidden `<input>` elements in sync when `name` / `asp-for` is set (preserving ASP.NET Core `bool` and collection model binding, form `reset`, `read-only` and bubbling `change`), or whether to separate non-form action toggles from form-bound choice controls.

### Stage 6: Progress (`<sa-progress>`)

Adopt `@ui-sdk/web/progress` (`<ui-progress>`, `<ui-progress-label>`, `<ui-progress-value>`, `<ui-progress-track>`, `<ui-progress-indicator>`) in `src/StellarAdmin.UI/TagHelpers/Progress/` and `src/StellarAdmin.UI/Client/css/components/progress.css`, registered as a `rolldown.config.js` entry (`progress: "@ui-sdk/web/progress"`).

- **Why switch:** Currently `ProgressTagHelper` emits plain `<div>`s with no `role="progressbar"`, no `aria-valuenow` / `aria-valuemin` / `aria-valuemax`, no `aria-labelledby` linking `<sa-progress-label>`, and no indeterminate state (`value == null` defaults to `0`). `@ui-sdk/web/progress` fixes all of those ARIA semantics, adds indeterminate (`data-indeterminate`), `data-progressing` and `data-complete` states, supports `Intl.NumberFormat` / `locale` formatting on `<ui-progress-value>`, and lets client code update `el.value` directly without recalculating inline widths or percentage text.
- **SSR & first-paint check:** Keep server-rendered initial `style` / formatted value or matching ARIA on first paint so static server-rendered bars (such as `src/StellarAdmin/Areas/StellarAdmin/Views/Home/_SetupChecklist.cshtml`) render accurately before the module upgrades without layout jump.
- **Decisions to settle before coding:** Confirm nullable `Value` semantics (omitting `value` renders indeterminate instead of `0%`), whether `<sa-progress-value>` keeps custom text overrides like `"3 of 5"` alongside auto-formatted percentages, and indeterminate indicator animation CSS (with `prefers-reduced-motion: reduce`).

## Out of scope / keep native

Agreed with Jerrie (2026-12-05) to keep on native HTML and CSS:

- **Toggle & Toggle Group (`<sa-toggle>`, `<sa-toggle-group>`):** Re-evaluated in Stage 5 (2026-12-07) and kept on native checkboxes/radios. `@ui-sdk/web/toggle` is not form-associated and has no `read-only` option, whereas StellarAdmin's toggle controls must participate natively in forms (`asp-for`, `FormData`, `form`, `<fieldset disabled>`, `form.reset()`, `CheckboxHiddenInput`, `CheckboxGroupModelBinderProvider`, Admin Panel `ToggleGroupEditor`, and bubbling `change` events for htmx and dependent fields).
- **Textarea (`<sa-textarea>`):** Already uses native `<textarea>` with CSS `field-sizing: content` (and `field-sizing: fixed` when `rows` is set). `@ui-sdk/web/textarea` only adds a JS resize fallback for browsers without `field-sizing: content`, which is too little value for loading JS on every textarea.
- **Switch (`<sa-switch>`):** Native `<input type="checkbox" role="switch">` with `CheckboxHiddenInput` already provides proper ARIA, zero-JS `bool` binding, and bubbling `change`.
- **Checkbox & Checkbox Group (`<sa-input type="checkbox">`, `<sa-checkbox-group>`):** Native checkboxes preserve zero-JS form submission, `CheckboxHiddenInput`, `CheckboxGroupModelBinderProvider` and native `change` events. Revisit only if a declarative parent "Select all" checkbox becomes a requested feature.
- **Radio & Radio Group (`<sa-input type="radio">`, `<sa-radio-group>`):** Native radio groups already provide roving tabindex, arrow-key selection and form reset with zero JS.
- **Input & Input Group (`<sa-input>`, `<sa-input-group>`):** Plain `<input>` needs no JS wrapper. Revisit only if an opt-in `<sa-input-clear>` sub-part is desired later.
- **Field & Label (`<sa-field>`, `<sa-label>`):** `FieldInputBaseTagHelper` already wires `id`, `for`, `aria-describedby`, `aria-invalid` and ASP.NET Core `ModelState` on the server with zero JS.
- **Button (`<sa-button>`):** Native `<button>` is ideal for submits, links and htmx triggers (`hx-disabled-elt`).
- **Pagination (`<sa-pagination>`):** Server-rendered `<a>` links fit Razor and htmx better than client-side `<template>` rendering.
- **Timeline (`<sa-timeline>`):** Presentational `<ol role="list">` does not need keyboard roving focus.
- **Separator (`<sa-separator>`):** Static ARIA already emitted by `SeparatorRenderingHelper`.

Note on `ReadOnlyHandlers.cs`: Stages 3 and 4 remove inline `onclick` / `onmousedown` / `onkeydown` handlers from Segmented Control and custom Select. For the native form controls kept above (Switch, Checkbox, Radio, Toggle / Toggle Group, native Select), if strict CSP without `'unsafe-inline'` becomes a requirement later, handle it separately with a small opt-in `readonly-guard.js` module emitted only when `readonly` is present.

## Checklist per completed stage

Follow the same pass discipline established in [ui-sdk-remaining-components](../ui-sdk-remaining-components.md):

1. Verify the exact `0.1.0-beta.13` API in `src/StellarAdmin.UI/Client/node_modules/@ui-sdk/web/custom-elements.json` and the package `docs/`, and agree any breaking Razor/JS API changes with Jerrie before editing.
2. Add the entry to `src/StellarAdmin.UI/Client/rolldown.config.js` (wrapping shared logic in `js/entries/` if needed so no entry imports another entry), update tag helpers (`ModuleScript.AppendOnce`), component CSS (including first-paint display rules) and `PublicAPI.Unshipped.txt` where public C# APIs change.
3. Update `StellarAdmin.UI.Tests`, `StellarAdmin.IntegrationTests` (where applicable), `docs/DocsSamples` and any admin panel callers under `src/StellarAdmin/`.
4. Run `npm run build`, `npm run check`, `npm run fmt:check`, `dotnet test` and browser verification on DocsSamples (and AdminPlayground where used), including dark mode, keyboard navigation and reduced motion.
5. Regenerate consumer skills (`skills generate` / `skills check`) and update the corresponding website docs and demos in `../website`.
6. Record decisions, per-component module size impact, verification results and anything not checked in the Progress log below.

## Progress log

### Stage 1: Accordion (2026-12-05)

`<sa-accordion>` now renders ui-sdk's Accordion (`@ui-sdk/web/accordion`) via its own code-split ES module (`accordion.js`), replacing native `<details>` and `<summary>`.

Decisions:

- Renamed `<sa-accordion-item-title>` and `<sa-accordion-item-content>` to `<sa-accordion-trigger>` and `<sa-accordion-panel>` to match `@ui-sdk/web/accordion` and `<sa-collapsible>`. Folded `<ui-accordion-header>` and the heading element (`<h3>` by default, configurable via `heading-level` on `<sa-accordion>`) inside `<sa-accordion-trigger>` so Razor usage stays four tags without per-item header boilerplate.
- Moved single-vs-multiple selection to `multiple` (`bool?`, default `false`) on `<sa-accordion>` and retired HTML `<details name="...">`. Exposed `collapsible`, `default-value`, `disabled`, `keep-mounted`, `hidden-until-found` and `heading-level` on `<sa-accordion>`, `value`, `open` and `disabled` on `<sa-accordion-item>`, `icon` and `disabled` on `<sa-accordion-trigger>`, and per-panel `keep-mounted` and `hidden-until-found` overrides on `<sa-accordion-panel>`.
- Kept deterministic sequential values (`item-1`, `item-2`, …) when `value` is omitted on `<sa-accordion-item>` so `<sa-accordion-item open="true">` works without specifying explicit values and emits matching `default-value` and SSR `data-open`/`aria-expanded`/`hidden` state on first paint.
- Added `keep-mounted="true"` on the admin panel's row-detail accordion (`_IndexDataGrid.cshtml`) and updated on-demand panel triggers from `toggle once from:"closest details"` to `openchange[detail.value] once from:"closest ui-accordion-item"`.

Changes:

- Client (`rolldown.config.js`, `accordion.css`): added `accordion: "@ui-sdk/web/accordion"` entry (`wwwroot/js/accordion.js`: 7.50 kB minified, sharing existing `disclosure`, `panel` and `ui-sdk-runtime` chunks). Updated `accordion.css` with first-paint display rules (`display: block` on items/panels, `display: contents` on `ui-accordion-header` and `ui-accordion-trigger`), `:not(:last-of-type)` dividers so the appended module `<script>` never leaves a stray bottom border, `--accordion-panel-height` animation with `data-starting-style` / `data-ending-style`, `data-open` / `data-disabled` styling, scoped `:has(> ui-accordion-header .sa-accordion-trigger-media)` indentation, and reduced-motion transitions.
- Tag helpers & API (`src/StellarAdmin.UI/TagHelpers/Accordion/`, `PublicAPI.Unshipped.txt`): added `AccordionContext` and `AccordionItemContext`, updated `AccordionTagHelper` (`ModuleScript.AppendOnce(..., "accordion.js")`) and `AccordionItemTagHelper`, replaced `AccordionItemTitleTagHelper` and `AccordionItemContentTagHelper` with `AccordionTriggerTagHelper` and `AccordionPanelTagHelper` (clearing accordion contexts while rendering panel children so nested accordions stay isolated), and updated `PublicAPI.Unshipped.txt`.
- Callers, samples & specs: updated `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_IndexDataGrid.cshtml`, `docs/DocsSamples/Pages/Accordion/` (replaced `_Single.cshtml` with `_Multiple.cshtml`, added `_Collapsible.cshtml`), `docs/DocsSamples/Pages/Showcase/GalleryParts/_Overlays.cshtml`, `tests/StellarAdmin.ScenarioTesting.Tests/Specs/RowDetails/` (`row-details-panels-accordion.spec.yaml`, `row-details-panels-accordion-single.spec.yaml`, `row-details-problems.spec.yaml`) and `tools/StellarAdmin.Cli/Docs/Screenshots/RowDetails/row-details-accordion.spec.yaml`.
- Tests & skills: replaced `AccordionItemTitleTagHelperTests` with 19 TUnit tests across `AccordionTagHelperTests`, `AccordionItemTagHelperTests`, `AccordionTriggerTagHelperTests` and `AccordionPanelTagHelperTests`. Updated `tools/StellarAdmin.Cli/Skills/skills.examples.json`, `skills/stellar-admin-ui/references/javascript.md`, and regenerated consumer skills.

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin` Release build, `DocsSamples` Release build, `StellarAdmin.UI.Tests` 990/990, `StellarAdmin.UI.IntegrationTests` 19/19 and `StellarAdmin.IntegrationTests` 805/805 pass. Touched C# files formatted with CSharpier.
- Scenario specs in Chromium: `row-details-panels-accordion`, `row-details-panels-accordion-single` and `row-details-problems` pass (22/23 total in `StellarAdmin.ScenarioTesting.Tests`, with the unrelated pre-existing `row-details-handler` `[data-slot='sidebar']` count failure untouched).
- Headless Chromium on DocsSamples `/Accordion` (light and dark screenshots inspected by eye): single and multiple selection, `api.openAll()` / `api.closeAll()`, initial `open`, cancelable `openchange`, keyboard-focusable `disabled` item with `aria-disabled="true"` ignoring click/Enter, `collapsible="false"` keeping full opacity with `aria-disabled="true"` and refusing collapse, contained variant icon indentation, zero stray last-item border, and `0s` transitions under `prefers-reduced-motion: reduce`.
- Skills: `skills generate` and `skills check` pass.
- Website (`../website`): exported demos and snippets with `docs generate demos` (adding `accordion-multiple`, `accordion-collapsible`, updated `accordion-*`, `showcase-overlays`, and the new fingerprinted CSS/JS assets including `accordion.q60enofx32.js`, and removing `accordion-single`), rewrote `content/docs/ui/components/accordion.mdx` (`uiSdk: accordion`, Usage tree, Built on ui-sdk, updated examples, JavaScript API, Accessibility and API Reference), and added `<sa-accordion>` to `content/docs/ui/javascript.mdx`. `oxlint` (0 warnings/errors), `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass (`oxfmt --check` reported only the 3 pre-existing untouched files).

Not checked: browser Find-in-page with `hidden-until-found`, RTL layout, screen reader output and live visual review of the built website page.

### Stage 2: Avatar (2026-12-05)

`<sa-avatar>` now renders ui-sdk's Avatar (`@ui-sdk/web/avatar`) via its own code-split ES module (`avatar.js`) whenever `src` is non-empty, while keeping initials-only avatars as plain `<span>` elements with zero JavaScript.

Decisions:

- Kept `<sa-avatar>` drop-in compatible as a single tag (alongside `<sa-avatar-badge>`, `<sa-avatar-group>` and `<sa-avatar-group-count>`) and chose Option B: render `<ui-avatar>` + direct-child `<img>` + `<ui-avatar-fallback>` and emit `avatar.js` only when `!string.IsNullOrWhiteSpace(Source)`, while keeping initials-only avatars (including empty/whitespace `src`) as plain `<span>` + `<span class="sa-avatar-fallback">` with zero JS and zero upgrade overhead on mixed pages.
- Added optional `fallback-delay` (`int?`, mapped to `<ui-avatar-fallback delay="...">` when `> 0` and `src` is set) and skipped forwarding image-specific attributes for now.
- When `Name` is non-empty, rendered `<span aria-hidden="true">{initials}</span><span class="sr-only">{name}</span>` inside the fallback so screen readers announce the same name whether the image loads, is omitted or fails; when only `Initials` is set, kept plain fallback text.

Changes:

- Client (`rolldown.config.js`, `avatar.css`): added `avatar: "@ui-sdk/web/avatar"` entry (`wwwroot/js/avatar.js`: 2.55 kB minified, sharing `ui-sdk-runtime`). Added pre-upgrade first-paint rules (`ui-avatar:not(:defined) > .sa-avatar-image` overlaid invisibly so initials render cleanly while the image starts fetching, and `ui-avatar:not(:defined) > .sa-avatar-fallback[delay]` hidden until upgrade) plus explicit `.sa-avatar-fallback[hidden] { display: none; }`.
- Tag helpers & API (`src/StellarAdmin.UI/TagHelpers/Avatar/AvatarTagHelper.cs`, `PublicAPI.Unshipped.txt`): added `FallbackDelay` and `ViewContext` properties, conditional `<ui-avatar>` / `<span>` output, `ModuleScript.AppendOnce(..., "avatar.js")` gated on non-empty `Source`, accessible fallback markup, and `alt` defaulting to `""` when `Name` is omitted.
- Callers, samples & skills: simplified null/empty `src` branching in `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_SidebarUserMenu.cshtml` and `_ItemMedia.cshtml`, added `docs/DocsSamples/Pages/Avatar/_Fallback.cshtml` (wired into `Index.cshtml`), added `"Avatar/_Fallback"` to `tools/StellarAdmin.Cli/Skills/skills.examples.json`, added `<sa-avatar src="…">` to `skills/stellar-admin-ui/references/javascript.md`, and regenerated consumer skills.
- Tests: expanded `tests/StellarAdmin.UI.Tests/TagHelpers/Avatar/AvatarTagHelperTests.cs` (19 tests covering Option B `<span>` vs. `<ui-avatar>`, empty/whitespace `src`, `fallback-delay`, encoding, `sr-only` name, and single-per-request module script emission) and updated fallback assertions in `tests/StellarAdmin.IntegrationTests/Sidebar/UserMenuTests.cs`, `Resources/LookupSheetEditorTests.cs` and `Resources/ChoiceEditorTests.cs`.

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin` Release build, `DocsSamples` Release build, `StellarAdmin.UI.Tests` 999/999, `StellarAdmin.UI.IntegrationTests` 19/19 and `StellarAdmin.IntegrationTests` 805/805 pass. Touched C# files formatted with CSharpier.
- Headless Chromium on DocsSamples `/Avatar` (light and dark screenshots inspected by eye): 46 `<ui-avatar>` image avatars (44 loaded at 32×32px hiding fallback, 2 broken `/avatars/missing.jpg` images in `error` state displaying `AL` + `.sr-only` `Ada Lovelace` and `IB` fallbacks), 11 plain `<span>` initials-only avatars across sizes/badges with no `<img>`, single deduplicated `avatar.js` module script, `fallback-delay="300"` loading cleanly, and dynamic `src` swap firing non-bubbling `loadingstatuschange` (`image-load` / `image-error`).
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Website (`../website`): exported demos and snippets with `docs generate demos` (adding `avatar-fallback` and fingerprinted `avatar.*.js`), updated `content/docs/ui/components/avatar.mdx` (`uiSdk: avatar`, `## Built on ui-sdk`, `### Fallback` demo, `## JavaScript API`, updated `## Accessibility` and `## API Reference`) and `content/docs/ui/javascript.mdx`. `oxlint` (0 warnings/errors), `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: slow-network `fallback-delay` timing race, screen reader output and live visual review of the built website page.

### Stage 3: Segmented Control (2026-12-06)

`<sa-segmented-control>` now renders ui-sdk's Segmented Control (`@ui-sdk/web/segmented-control`) via its own code-split ES module (`segmented-control.js`), replacing visually hidden native `<input type="radio">` elements and inline read-only handlers.

Decisions:

- Chose Option B (pure `@ui-sdk/web/segmented-control` without a bubbling native `change` wrapper, matching `<sa-slider>` and `<sa-tabs>`): listeners use non-bubbling cancelable `valuechange` (`event.detail.value`), and admin panel callers (`_IndexPageList.cshtml`, `_LookupSheet.cshtml`, `stellar-admin-panel.js`), DocsSamples (`_ChangeEvent.cshtml`, `appearance.js`), and ComponentPlayground (`EditorStates.cshtml`) were updated to listen for `valuechange`.
- Made `name` and `asp-for` optional on `<sa-segmented-control>` (matching `<sa-slider>`) so client-only switchers do not need dummy field names, while form-bound controls participate in forms via `ElementInternals`.
- Kept existing `<sa-segmented-control>` and `<sa-segmented-control-item>` Razor APIs drop-in compatible, automatically emitting `<ui-segmented-control-indicator>` inside `<ui-segmented-control>`, and added `orientation` (`SegmentedControlOrientation`: `Horizontal` / `Vertical`), `loop` (`bool?`), `form` (`FormName`), and `SegmentedControlClassNames.Indicator`.

Changes:

- Client (`rolldown.config.js`, `segmented-control.css`): added `"segmented-control": "@ui-sdk/web/segmented-control"` entry (`wwwroot/js/segmented-control.js`: 7.90 kB minified, sharing `indicator`, `roving-focus` and `ui-sdk-runtime` chunks). Updated `segmented-control.css` with sliding `<ui-segmented-control-indicator>` positioning via `--segmented-control-indicator-top/left/width/height`, `data-activation-direction="none"` no-transition first paint, pre-upgrade `:not(:defined) > .sa-segmented-control-item[data-checked]` styling, hiding the indicator when no item is checked (avoiding a 2×2 px border dot on unselected controls), vertical orientation layout, disabled indicator opacity, and reduced-motion `0s` transitions.
- Tag helpers & API (`src/StellarAdmin.UI/TagHelpers/SegmentedControl/`, `PublicAPI.Unshipped.txt`): added `SegmentedControlOrientation`, added `Indicator` to `SegmentedControlClassNames`, updated `SegmentedControlTagHelper` (`<ui-segmented-control>`, `<ui-segmented-control-indicator>`, `FormName`, `Loop`, `Orientation`, `read-only` without `ReadOnlyHandlers.Choice`, `LabelGroup` `aria-labelledby` wiring, and `ModuleScript.AppendOnce(..., "segmented-control.js")`), updated `SegmentedControlItemTagHelper` (`<ui-segmented-control-item>`, preserving `IHtmlGenerator` bound/ModelState selection resolution and `Selected` override semantics), and updated `PublicAPI.Unshipped.txt`.
- Admin panel & samples: updated `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_IndexPageList.cshtml` (`hx-trigger="valuechange delay:0ms"` without `hx-include="find input:checked"` so htmx 4 reads the committed `name`/`value` directly from `<ui-segmented-control>`), `_LookupSheet.cshtml` (`data-lookup="view"` on `<sa-segmented-control>` without dummy `name`), `src/StellarAdmin/Client/js/stellar-admin-panel.js` (`AdminLookupPicker`, `focusRow`, `postedValues` null guard, `displayedValue` checked-item text, and capture-phase `valuechange` dependent-field refresh), `docs/DocsSamples/Pages/SegmentedControl/` (updated `_ChangeEvent.cshtml` to `valuechange`, added `_Vertical.cshtml`, wired into `Index.cshtml`), `docs/DocsSamples/wwwroot/js/appearance.js`, `sandbox/ComponentPlayground/Pages/Demo/EditorStates.cshtml`, `tools/StellarAdmin.Cli/Skills/skills.examples.json`, `skills/stellar-admin-ui/references/javascript.md`, and regenerated consumer skills.
- Tests: expanded `tests/StellarAdmin.UI.Tests/TagHelpers/SegmentedControl/SegmentedControlTagHelperTests.cs` and `SegmentedControlItemTagHelperTests.cs` (covering `ClassNames.Indicator`, `read-only` without inline `onclick`, `disabled` precedence, client-only omitted `name`, vertical/`loop`/`form`/`required`, `aria-labelledby`, single-per-request `segmented-control.js` emission, `ModelState` precedence, and disabled items) and updated `FieldInputBaseTagHelperTests.Accessibility.cs`, `ChoiceEditorTests.cs`, `FieldStateTests.cs`, `GridEditorTests.cs`, `MultiLookupSheetEditorTests.cs` and `ResourceIndexDataLayoutsTests.cs`.

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass; `npm run build` and `oxfmt` on `js/stellar-admin-panel.js` in `src/StellarAdmin/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin` Release build, `DocsSamples` Release build, `StellarAdmin.UI.Tests` 1006/1006, `StellarAdmin.UI.IntegrationTests` 19/19 and `StellarAdmin.IntegrationTests` 805/805 pass. Touched C# files formatted with CSharpier.
- Headless Chromium on DocsSamples `/SegmentedControl` (light and dark screenshots inspected by eye): single deduplicated `segmented-control.js`, exact 0 px indicator alignment on initial paint (`data-activation-direction="none"`), horizontal slide (`right`) and vertical slide (`down`), zero-size hidden indicator on unselected validation control, `valuechange` demo updating output, arrow-key navigation skipping disabled items and wrapping, disabled control ignoring clicks with 0 tab stops, read-only control staying focusable while rejecting clicks, `FormData` submission and form reset restoring `default-value`, sidebar dark-mode switcher toggling dark mode cleanly, and `0s` transitions under `prefers-reduced-motion: reduce`.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Website (`../website`): exported demos and snippets with `docs generate demos` (adding `segmented-control-vertical` and fingerprinted `segmented-control.4mf6k3y7bs.js`), updated `content/docs/ui/components/segmented-control.mdx` (`uiSdk: segmented-control`, `## Built on ui-sdk`, `### Vertical` demo, `## JavaScript API`, updated `## Accessibility`, `## Part classes` and `## API Reference`) and `content/docs/ui/javascript.mdx`. `oxlint` (0 warnings/errors), `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: interactive AdminPlayground browser checks for layout switcher (`_IndexPageList.cshtml`), lookup sheet view toggle (`_LookupSheet.cshtml`) and dependent-field refresh, screen reader output, and live visual review of the built website page.

### Stage 4: Select (2026-12-06)

Renamed the native select component to `<sa-native-select>` (and the admin panel's `SelectEditor` to `NativeSelectEditor`) and implemented the new composable `<sa-select>` on `@ui-sdk/web/select` (`select.js`).

Decisions:

- Split native and custom select into `<sa-native-select>` (`NativeSelectTagHelper`, `NativeSelectSize`, `NativeSelectClassNames`, `native-select.css`) and `<sa-select>` (`SelectTagHelper` + composable sub-parts, `SelectSize`, `SelectClassNames`, `select.css`), keeping zero-JavaScript native `<select>` available alongside the themed popup/sheet select.
- Renamed admin panel `SelectEditor` / `UseSelectEditor()` to `NativeSelectEditor` / `UseNativeSelectEditor()` targeting `<sa-native-select>` (`EditorTemplates/Editors/NativeSelect.cshtml`, `Compact/Editors/NativeSelect.cshtml`, `EditorTemplateFinder.cs`, `EditorClassNamesMapper.ForNativeSelect`); an admin `SelectEditor` targeting the new `<sa-select>` will be added as a follow-up. Kept `CollectionEditorRenderer` on `<sa-native-select>`.
- Supported both full composition (`<sa-select-trigger>`, `<sa-select-value>`, `<sa-select-value-icon>`, `<sa-select-clear>`, `<sa-select-content>`, `<sa-select-input>`, `<sa-select-list>`, `<sa-select-empty>`, `<sa-select-status>`, `<sa-select-select-all>`, `<sa-select-group title="...">`, `<sa-select-item>`, `<sa-select-item-icon>`, `<sa-select-item-text>`, `<sa-select-separator>`, `<sa-select-arrow>`) and `asp-items` shorthand (auto-rendering trigger, optional `clearable` button, popup content, and `SelectListGroup` groupings) on `<sa-select>`.
- Registered `select: "@ui-sdk/web/select"` directly in `rolldown.config.js` with pure ui-sdk events (`valuechange`, `openchange`, `openchangecomplete`, `querychange`, `highlight`, `loadmore`, `dismissattempt`), matching Stage 3.

Changes:

- Client (`rolldown.config.js`, `native-select.css`, `select.css`, `button-group.css`): added `select: "@ui-sdk/web/select"` entry (`wwwroot/js/select.js`: 27.57 kB minified, sharing `ui-sdk-runtime`, `ui-sdk-popups`, `ui-sdk-lists`, `ui-sdk-sheet`, `sheet-presentation`, `typeahead`, `list` chunks). Renamed `select.css` to `native-select.css`, added token-driven `select.css` (recessed trigger matching inputs, focus/invalid rings, hidden chevron on `read-only`, clear button beside trigger, pinned search input over scrollable list, match `<mark>` styling, item icons & alignment, select-all check/mixed indicators, popup arrow, bottom-sheet presentation with drag handle and touch row heights, and reduced-motion `0s` transitions), and added `ui-select` / `ui-select-trigger` support to `button-group.css`.
- Tag helpers & API (`src/StellarAdmin.UI/TagHelpers/NativeSelect/`, `src/StellarAdmin.UI/TagHelpers/Select/`, `src/StellarAdmin/Resources/Editors/NativeSelectEditor.cs`, `PublicAPI.Unshipped.txt` in both packages): moved native select to `NativeSelect*`, implemented `SelectTagHelper` (`FieldInputBaseTagHelper<SelectClassNames>`, `ChoiceGroupValue` enum/collection resolution matching integer/name enum values, `CheckboxGroupModelBinderProvider` presence marker for `multiple`, trigger-targeted `LabelForId` / `aria-describedby` / `aria-invalid`, `ModuleScript.AppendOnce(..., "select.js")`), and all 16 sub-part TagHelpers and enums (`SelectAlign`, `SelectFilter`, `SelectModal`, `SelectPresentation`, `SelectSide`, `SelectSize`, `SelectStatus`).
- Callers, samples & skills: updated `CollectionEditorRenderer.cs`, admin editor templates and tests (`NativeSelectEditor` / `UseNativeSelectEditor`), ComponentPlayground, AdminPlayground, ScenarioTesting.Host, moved `docs/DocsSamples/Pages/Select/` to `NativeSelect/`, created 14 new `docs/DocsSamples/Pages/Select/` demos, updated `DocsStatic.cshtml.cs`, `DemoNavigation.cs`, `tools/StellarAdmin.Cli/Skills/skills.examples.json`, `skills/stellar-admin-ui/references/javascript.md`, `skills/stellar-admin-ui/references/forms.md`, `skills/stellar-admin/`, and regenerated consumer skills.
- Tests: moved `NativeSelectTagHelperTests` (`ClassNames`, `ReadOnly`), added `SelectTagHelperTests` (shorthand `asp-items` + `SelectListGroup` + disabled group, enum integer-value matching, collection `multiple` + presence marker, `clearable` + states, full composed sub-parts + `SelectClassNames`, `select.js` emission), added both `"native-select"` and `"select"` to `FieldInputBaseTagHelperTests`, and aligned `TagHelperRenderer.RenderChildAsync` with Razor child rendering.

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin` Release build, `DocsSamples` Release build, `StellarAdmin.UI.Tests` 1016/1016, `StellarAdmin.UI.IntegrationTests` 19/19, `StellarAdmin.Tests` 404/404, `StellarAdmin.IntegrationTests` 805/805 and `StellarAdmin.EntityFrameworkCore.IntegrationTests` 184/184 pass. Touched C# files formatted with CSharpier.
- Headless Chromium on DocsSamples `/NativeSelect` and `/Select` (light and dark screenshots inspected by eye): `/NativeSelect` renders 13 native `<select>` controls with 0 `select.js` scripts; `/Select` loads 1 deduplicated `select.*.js` module, shows placeholder/model-bound enum (`Premium Economy` / wire value `"1"`), validation `aria-invalid="true"`, trigger icon mirroring, search filtering with `<mark>` match highlights and empty state, clear button resetting to `null` and hiding itself, multiple selection with `select-all` (`mixed` → `true`) and `max-labels="2"` (`"English, Japanese, and 3 more"`), disabled control and disabled item enforcement, read-only hiding chevron and rejecting option clicks while posting `"business"` in `FormData`, bottom-sheet `data-presentation="sheet"`, `valuechange` demo updating output, and `0s` transitions under `prefers-reduced-motion: reduce`.
- Skills: `skills generate` and `skills check` (70/70 up to date) pass.
- Website (`../website`): exported demos and snippets with `docs generate demos` (adding `native-select-*`, new `select-*`, and fingerprinted `select.oyuvu612br.js`), added `content/docs/ui/components/native-select.mdx` and `meta.json` entry, rewrote `content/docs/ui/components/select.mdx` (`uiSdk: select`, `## Built on ui-sdk`, `## JavaScript API`, `## Accessibility`, `## Part classes`, `## API Reference`), added `<sa-select>` to `content/docs/ui/javascript.mdx`, and updated admin/UI pages referencing `UseNativeSelectEditor` / `<sa-native-select>`. `oxlint` (0 warnings/errors), `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: screen reader output, virtualized/async `loadmore` client integration, and live visual review of the built website pages.

### Stage 5: Toggle & Toggle Group — Kept native (2026-12-07)

Agreed with Jerrie (2026-12-07) to keep `<sa-toggle>` and `<sa-toggle-group>` on their existing native HTML/CSS implementation rather than migrating to `@ui-sdk/web/toggle`.

Reasoning:

- **Not form-associated and no `read-only`:** Unlike `@ui-sdk/web/segmented-control` and `@ui-sdk/web/select` (both form-associated via `ElementInternals` with native `read-only`), `@ui-sdk/web/toggle` explicitly does not participate in forms and has no `read-only` mode (its own documentation recommends Checkbox or Radio for form choices). In StellarAdmin, `<sa-toggle>` and `<sa-toggle-group>` are first-class form controls and back the Admin Panel's `ToggleGroupEditor`.
- **Custom sync glue and edge-case risk:** Maintaining form association on top of `@ui-sdk/web/toggle` would require owning custom hidden-input synchronization, `form="..."`, `<fieldset disabled>`, `form.reset()`, `read-only` event cancellation, empty-string values (`""` used by nullable boolean choices in `ToggleGroupEditor`) and comma-containing values against `ui-toggle-group`'s comma-separated `default-value`, and would still risk hidden inputs drifting out of sync when callers mutate `el.pressed` or `el.value` directly (which commits quietly without firing events).
- **Zero-JS and native events preserved:** The existing implementation works with 0 B of JavaScript and provides native `FormData`, `form.reset()`, `CheckboxHiddenInput`, `CheckboxGroupModelBinderProvider`, and bubbling `change` events (used by htmx `hx-trigger="change"` and `stellar-admin-panel.js` dependent fields) — the same reasons Switch, Checkbox Group and Radio Group were kept native.
- **Limited upside:** Roving arrow-key focus in multi-select groups and `deselectable` in single-select groups are toolbar conveniences rather than compelling wins for form controls, and inline `ReadOnlyHandlers` are already deferred to a shared opt-in `readonly-guard.js` across all native form controls if strict CSP is ever required.

### Stage 6: Progress (2026-12-07)

`<sa-progress>` now renders ui-sdk's Progress (`@ui-sdk/web/progress`) via its own code-split ES module (`progress.js`), adding automatic `progressbar` ARIA, indeterminate state, locale/format support and live client `.value` updates.

Decisions:

- Kept the three-tag Razor API (`<sa-progress>`, `<sa-progress-label>`, `<sa-progress-value>`) drop-in compatible, automatically emitting `<ui-progress-track>` and `<ui-progress-indicator>` inside `<ui-progress>`, and pre-rendering first-paint ARIA (`role="progressbar"`, `aria-valuemin`/`max`/`now`), state attributes (`data-indeterminate`/`data-progressing`/`data-complete`), `--progress-value` and indicator `width` so static server-rendered bars (such as `_SetupChecklist.cshtml`) paint cleanly before upgrade.
- Changed omitting `value` (`Value == null`) from defaulting to `0%` to rendering an indeterminate bar (`data-indeterminate`, no `value` or `aria-valuenow`), while keeping `ArgumentOutOfRangeException` validation when `Min >= Max` or when a non-null `Value` falls outside `[Min, Max]`.
- Added `data-text` alongside the server-formatted percentage on empty `<sa-progress-value />` so first paint displays immediately and `@ui-sdk/web/progress` keeps updating the readout when `value`, `locale` or `format` changes client-side (including clearing on `value = null`), while omitting `data-text` when custom content is supplied (such as `"2 of 5"` in `_SetupChecklist.cshtml` and `Checklist/_Expandable.cshtml`) so ui-sdk preserves custom text untouched.
- Added optional `locale` (`string?`) on `ProgressTagHelper`, leaving `format` and `getValueLabel` as JavaScript element properties.

Changes:

- Client (`rolldown.config.js`, `progress.css`): added `progress: "@ui-sdk/web/progress"` entry (`wwwroot/js/progress.js`: 2.96 kB minified, sharing `default-text`, `format`, `inline-style` and `ui-sdk-runtime` chunks). Updated `progress.css` with custom-element display rules, an RTL-aware sweeping animation on `.sa-progress-indicator[data-indeterminate]`, and reduced-motion rules (`0s` width transitions on determinate bars and a static full-width translucent fill on indeterminate bars).
- Tag helpers & API (`src/StellarAdmin.UI/TagHelpers/Progress/`, `PublicAPI.Unshipped.txt`): added `ProgressContext`, updated `ProgressTagHelper` (`<ui-progress>`, `Locale`, `ViewContext`, indeterminate `Value == null`, style merging, first-paint state/ARIA, `ModuleScript.AppendOnce(..., "progress.js")`), `ProgressLabelTagHelper` (`<ui-progress-label>`) and `ProgressValueTagHelper` (`<ui-progress-value>` with `data-text` SSR hydration vs. custom-content preservation), and updated `PublicAPI.Unshipped.txt`.
- Samples, tests & skills: added `docs/DocsSamples/Pages/Progress/_Indeterminate.cshtml` and `_LiveUpdate.cshtml` (wired into `Index.cshtml`), added 16 TUnit tests across `tests/StellarAdmin.UI.Tests/TagHelpers/Progress/` (`ProgressTagHelperTests`, `ProgressLabelTagHelperTests`, `ProgressValueTagHelperTests`), updated `tools/StellarAdmin.Cli/Skills/skills.examples.json` and `skills/stellar-admin-ui/references/javascript.md`, and regenerated consumer skills.

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin` Release build, `DocsSamples` Release build, `StellarAdmin.UI.Tests` 1032/1032, `StellarAdmin.UI.IntegrationTests` 19/19 and `StellarAdmin.IntegrationTests` 805/805 pass. Touched C# files formatted with CSharpier.
- Headless Chromium on DocsSamples `/Progress` and `/Checklist` (light and dark screenshots inspected by eye): single deduplicated `progress.e56d8md8pf.js` module, all 13 bars on `/Progress` carry `role="progressbar"`, indeterminate bar omits `aria-valuenow`, links `aria-labelledby`, and animates `sa-progress-indeterminate`, live update demo advances `20%` → `40%` → `100%` (`data-complete`) → `null` (`data-indeterminate`, empty readout/width) → `0%`, `prefers-reduced-motion: reduce` switches determinate transition to `0s` and indeterminate indicator to static full-width `0.45` opacity, and `/Checklist` preserves custom `"2 of 5"` value text with `aria-labelledby` wired.
- Skills: `skills generate` and `skills check` (70/70 up to date) pass.
- Website (`../website`): exported demos and snippets with `docs generate demos` (adding `progress-indeterminate`, `progress-live-update` and fingerprinted `progress.e56d8md8pf.js`), updated `content/docs/ui/components/progress.mdx` (`uiSdk: progress`, `## Built on ui-sdk`, `### Indeterminate`, `## JavaScript API` with `### Live updates`, `format` and `getValueLabel`, updated `## Accessibility` and `## API Reference`) and `content/docs/ui/javascript.mdx`. `oxlint` (0 warnings/errors), `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: RTL indeterminate sweep visual check, screen reader output and live visual review of the built website page.
