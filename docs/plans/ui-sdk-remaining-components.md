# Remaining web components on ui-sdk

Status: complete (2026-12-05). Follow-up to the closed [ui-sdk trial](archive/ui-sdk-trial.md), which migrated Menu, Menubar, Command, Slider, Tabs, Dialog, Alert Dialog, Sheet, Toast, Input OTP, Collapsible and Carousel. All 12 stages (Stages 1 to 11 plus Stage 8b: Message Scroller, Icon Picker, Image Upload, Sidebar, Collection Editor, Rich Text Editor toolbar/link popover and host, Popover, Tooltip, per-component ES modules, Table, and Questionnaire) are complete, including consumer skills, website docs and demos, reaching zero `sel-*` elements in `StellarAdmin.UI`.

## Target end state

Agreed with Jerrie (2026-12-04): zero remaining `sel-*` custom elements in `StellarAdmin.UI`, and Popover and Tooltip moved onto `@ui-sdk/web/popover` and `@ui-sdk/web/tooltip`. Completing stages 7 to 11 removes the `interestfor` dependency, `interest-fallback.js`, `AnchorPlacement.cs` and CSS Anchor Positioning `.anchored-*` rules, leaving every interactive overlay and web component in `StellarAdmin.UI` on one consistent ui-sdk model.

## Prerequisite

Done (2026-12-03): ran `npm ci` in `src/StellarAdmin.UI/Client/` so the installed `node_modules/@ui-sdk/web` and `node_modules/@ui-sdk/core` (`0.1.0-beta.13`) match the lockfile after the `ui-sdk-rework` merge. Verify exact tags, attributes, events and behaviors against `node_modules/@ui-sdk/web/custom-elements.json` and the package `docs/` before starting each stage.

## Progress tracker

| Stage | Component | Source | Approach | Status |
|---|---|---|---|---|
| 1 | Message Scroller | `sel-message-scroller.js` | Replace with `@ui-sdk/web/scroll-area` (`stick-to-end`) | Done (2026-12-03) |
| 2 | Icon Picker | `ui-sa-icon-picker.js` | Standalone `@ui-sdk/core` primitive (`createPopup`/`popoverPreset` + `createRovingFocus`) | Done (2026-12-03) |
| 3 | Image Upload | `ui-sa-image-upload.js` | `@ui-sdk/core` primitive wrapping `@ui-sdk/web/file-input` + XHR upload and staging layer | Done (2026-12-03) |
| 4 | Sidebar | `ui-sa-sidebar.js` | `@ui-sdk/core` primitive (`bindLayer` + `createCookieStorage`) for mobile modal drawer a11y and SSR state persistence | Done (2026-12-03) |
| 5 | Collection Editor | `ui-sa-collection-editor.js` | Two composable `@ui-sdk/core` primitives (`<ui-sa-list-editor>` and `<ui-sa-dictionary-editor>`) backed by one shared factory (`bindDrag` + `createAutoScroll` + `announce` + `keepFocus`) | Done (2026-12-03) |
| 6 | Rich Text Editor (toolbar & link) | `rich-text-editor/rich-text-editor.js` | Keep ProseKit, adopt `@ui-sdk/web/toolbar`, `@ui-sdk/web/toggle` and `@ui-sdk/web/popover` for the toolbar and link editor | Done (2026-12-04) |
| 7 | Popover | `TagHelpers/Popover/`, `popover.css` | Replace native `popover` + `popovertarget`/`interestfor` + CSS Anchor Positioning with composable `@ui-sdk/web/popover` parts | Done (2026-12-04) |
| 8 | Tooltip | `TagHelpers/Tooltip/`, `tooltip.css`, `interest-fallback.js` | Replace native `popover="hint"` + `interestfor` + polyfill with composable `@ui-sdk/web/tooltip` parts, update internal callers, and remove `interestfor` and `.anchored-*` CSS | Done (2026-12-04) |
| 8b | Per-component ES modules | `rolldown.config.js`, `ModuleScript.cs`, interactive TagHelpers | Retire monolithic `stellar-admin.js`; emit 22 component entries under `wwwroot/js/` with shared hashed chunks under `wwwroot/js/chunks/` and auto-emit `<script type="module">` per component | Done (2026-12-04) |
| 9 | Table | `ui-sa-table.js` + `ui-sa-table/*.js` | Convert `<sel-table>` to `<ui-sa-table>` via `@ui-sdk/core` (`createSelection`, `animateIn`/`animateOut`, focus recovery) while keeping htmx `data-key` memory, layout measurements and inline-edit column locking | Done (2026-12-04) |
| 10 | Questionnaire | `ui-sa-questionnaire.js` | Convert `<sel-questionnaire>` to `<ui-sa-questionnaire>` via `@ui-sdk/core` (`isComposing`, `matchesShortcut`, `.api`, `valuechange`, `agent.actions`) while keeping native `<input>` form controls | Done (2026-12-05) |
| 11 | Rich Text Editor (host) | `rich-text-editor/rich-text-editor.js` | Convert `<sel-rich-text-editor>` host to `<ui-sa-rich-text-editor>` over a shared `@ui-sdk/core` chunk, adopting `formatShortcut`/`ariaKeyshortcuts` and adding `.api`, `value` and `agent.actions` | Done (2026-12-05) |

## Stages

### Stage 1: Message Scroller (`sel-message-scroller`)

Replace `sel-message-scroller.js` (300 LOC) with `@ui-sdk/web/scroll-area` (`ui-scroll-area`, `ui-scroll-area-viewport`, `ui-scroll-area-content`). `ui-scroll-area` provides `stick-to-end`, exposes `data-sticking`, `data-at-start` and `data-at-end` on the root, and exposes `scrollToEnd()` and `scrollToStart()` on `.api`.

- Drive `<sa-message-scroller-button>` visibility from `ui-scroll-area[data-at-end]` and `[data-at-start]` in `message-scroller.css` instead of toggling `data-active` from JavaScript.
- Check `0.1.0-beta.13` before coding: confirm whether `ui-scroll-area` ships a scroll-to-end button part, how `initial-position="end"` with `auto-scroll="false"` behaves, and how `stick-to-end` behaves with `content-visibility: auto` items and htmx swaps replacing the transcript.
- Decide whether to drop native Invoker Commands (`command="--scroll-to-*"`) on `<sa-message-scroller-button>` in favor of ui-sdk's button part or a thin click handler calling `.api`.

### Stage 2: Icon Picker (`sel-icon-picker`)

Split `sel-icon-picker.js` (517 LOC) into a hybrid built on `@ui-sdk/web/popover` and `@ui-sdk/core`. Do not force the 2D icon grid into `ui-combobox` or `ui-listbox`, which are 1D lists and do not fit lazy JSON icon loading, SVG sanitization, 240-cell `IntersectionObserver` batching or the hover/focus name status bar.

- Replace the native `popovertarget` overlay and manual focus-return in `IconPickerTagHelper` with `ui-popover`, `ui-popover-trigger` and `ui-popover-content` (`initial-focus` on the search box, cross-browser positioning and flipping, Escape and outside-press dismissal, focus return to the trigger).
- Move 2D grid navigation onto `@ui-sdk/core`'s `createRovingFocus` with a flowing-grid `move` handler, fixing RTL arrow navigation and aligning the grid ARIA roles.
- Keep lazy template/JSON loading, `sanitizeSvg()`, ranked keyword search and batch rendering in a slimmer custom primitive or wrapper.
- Evaluate whether the inline layout's 25-line radio-deselect handler stays as is or moves to `@ui-sdk/web/toggle-group`.

### Stage 3: Image Upload (`sel-image-upload`)

Compose `@ui-sdk/web/file-input` (`ui-file-input`, `ui-file-input-dropzone`, `ui-file-input-trigger`) inside the image upload control to replace the ~150 lines of manual drag-and-drop, keyboard dropzone activation and `accept`/`max-file-size` checking, while gaining clipboard paste and `data-drag-reject` states.

- Keep the ASP.NET Core upload and staging layer (~250 LOC): immediate XHR upload with progress, antiforgery token injection, abort/cancel, staged replace/remove/undo against the original server value, the `uploading` getter (checked by `stellar-admin-panel.js` on inline table saves) and the four layouts (`dropzone`, `compact`, `attachment`, `cell`).
- Do not set `name` on `ui-file-input`. The control must continue posting only the returned string value through its hidden input, not a raw multipart file.
- Verify how `ui-file-input`'s `beforevaluechange`, `valuechange` and `reject` events work in `0.1.0-beta.13` across all four layouts, including disabled and read-only states.

### Stage 4: Sidebar (`sel-sidebar`)

Rebuild `sel-sidebar.js` (113 LOC) as a small `@ui-sdk/core` primitive (`definePrimitive` and `createParts`) rather than wrapping the sidebar in `ui-dialog` or `ui-drawer`. `SidebarTagHelper` renders the desktop panel and mobile drawer in one DOM element so server-rendered navigation is never duplicated, and the desktop `offcanvas` and `icon` rail states are non-modal.

- Keep the two independent states (`open` on desktop `>= 48rem`, `openMobile` on mobile `< 48rem`) and `data-state`/`data-mobile`/`data-collapsible` reflection.
- Attach ui-sdk's dismiss, focus-trap, focus-return and scroll-lock behaviors only when `isMobile && openMobile`, fixing the current mobile drawer's missing Escape handling, focus management and scroll lock.
- Replace `command="--toggle-sidebar"` and `commandfor` on `<sa-sidebar-trigger>` (and the mobile backdrop button) with a trigger part supporting `for`, making trigger composition consistent with Dialog, Sheet, Menu and Collapsible.

### Stage 5: Collection Editor (`sel-collection-editor`)

Run a short spike before committing to changes in `sel-collection-editor.js` (1,066 LOC). Roughly 750 lines are ASP.NET Core MVC model binding and form semantics (`Items[i]`/`Items[i].Key`/`.Value` renumbering, blank-row removal on submit, `ElementInternals` `min-items` validity, duplicate and dictionary validation, key-select deduplication, multi-line and `key=value` paste), which belong in custom code.

- Spike `@ui-sdk/core`'s `createReorder` and `announce` against the ~260-line hand-rolled pointer/keyboard drag subsystem (lines 769–991), which currently emits no screen-reader announcements when rows move.
- Verify two hard constraints in the spike: whether `createParts` supports `static formAssociated = true` and `ElementInternals` (required for disabled `<fieldset>` inheritance and `min-items` validity), and whether `createReorder` preserves live `<input>` and `<select>` values and focus inside dynamically cloned `<template>` rows.
- If the spike reveals friction with form controls or `formAssociated`, keep the drag code and adopt `announce()` from `@ui-sdk/core` for accessible move feedback.

### Stage 6: Rich Text Editor (`sel-rich-text-editor`)

Keep `sel-rich-text-editor` on ProseKit in its separate lazy-loaded bundle (`wwwroot/rich-text-editor.js`). The ProseMirror editing surface, slash menu (`prosekit-autocomplete-*`), table handles, selection bubble and image resizing are tightly tied to ProseMirror transactions and cursor coordinates. The block-type menu already uses `ui-menu` and `ui-menu-radio-group`.

- Wrap the formatting toolbar (`<div role="toolbar">` in `RichTextEditorTagHelper`) in `@ui-sdk/web/toolbar` (`ui-toolbar`) so the entire toolbar is one Tab stop with WAI-ARIA arrow navigation instead of 15+ separate Tab stops.
- Once `@ui-sdk/web/popover` is in `stellar-admin.js` (from stage 2), optionally move the link editor from native `popover` to `ui-popover`, preserving the `mousedown` `preventDefault` behavior that keeps ProseMirror's text selection intact.

### Stage 7: Popover (`<sa-popover>`)

Replace the native `popover` + `popovertarget` / `interestfor` + CSS Anchor Positioning implementation in `src/StellarAdmin.UI/TagHelpers/Popover/` and `popover.css` with `@ui-sdk/web/popover`, which is already imported in `stellar-admin.js` from stage 6.

- Agree the composable Razor API before editing (breaking change from single-element `<sa-popover id="...">` + `popovertarget`): `<sa-popover>` (`<ui-popover>`, supporting `open`, `modal`, `dismissible`, `open-on-hover`, `delay`, `close-delay`, `presentation`), `<sa-popover-trigger>` (`<ui-popover-trigger>`, inline or external via `for`), `<sa-popover-content>` (`<ui-popover-content>`, with `side`, `align`, `side-offset`, `align-offset`, `collision-padding`, `anchor`), `<sa-popover-header>`, `<sa-popover-title>` (`<ui-popover-title>`), `<sa-popover-description>` (`<ui-popover-description>`), `<sa-popover-close>` (`<ui-popover-close>`), and optional `<sa-popover-arrow>`.
- Decide whether hover popovers (`docs/DocsSamples/Pages/Popover/_Hover.cshtml`) stay on `<sa-popover open-on-hover="true">` or split out into a separate `<sa-hover-card>` (`@ui-sdk/web/hover-card`).
- Replace `popover.css`'s `:popover-open` / `@starting-style` / `position-try-fallbacks` rules with ui-sdk `data-starting-style` / `data-ending-style` transitions and first-paint `display: contents` on trigger/close wrappers.
- Update `Popover` DocsSamples, Showcase gallery usages (`_Overlays.cshtml`, `_InputGroups.cshtml`, `_ButtonGroups.cshtml`), `PublicAPI.Unshipped.txt`, unit tests, consumer skills (`conventions.md`, `javascript.md`, `components/popover.md`) and website docs/demos.

### Stage 8: Tooltip (`<sa-tooltip>`)

Replace the native `popover="hint"` + `interestfor` + polyfill implementation in `src/StellarAdmin.UI/TagHelpers/Tooltip/` and `tooltip.css` with `@ui-sdk/web/tooltip` (`<ui-tooltip>`, `<ui-tooltip-trigger>`, `<ui-tooltip-content>`, optional `<ui-tooltip-arrow>` and `<ui-tooltip-shortcut>`).

- Agree the composable Razor API before editing (breaking change from single-element `<sa-tooltip id="...">` + `interestfor`): `<sa-tooltip>` (`delay`, `close-delay`, `disabled`, `toggleable`, `close-on-press`, `type`, `shortcut`), `<sa-tooltip-trigger>` (inline or external via `for`), `<sa-tooltip-content>` (`side`, `align`, `side-offset`, `align-offset`, `collision-padding`, `anchor`), and optional `<sa-tooltip-arrow>` / `<sa-tooltip-shortcut>`.
- Verify how `<ui-tooltip-trigger>` binds non-button form controls from `Tooltip/_Elements.cshtml` (`<sa-input>`, `<sa-textarea>`, `<sa-select>`, radio, checkbox) and `<sa-toggle>` (`<label><input type="checkbox">`) so every supported trigger element works on hover and keyboard focus.
- Update internal callers that emit `interestfor` + `<sa-tooltip>`: `RichTextEditorTagHelper.cs` (toolbar and selection bubble buttons, verifying trigger nesting with `<ui-toolbar-button>`, `<ui-toggle>`, `<ui-menu-trigger>` and `<ui-popover-trigger>` or using a shared `<ui-tooltip>`) and `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_IndexDataGrid.cshtml` (row action and inline-edit icon buttons).
- Update `Tooltip` DocsSamples, Showcase gallery usages (`_Overlays.cshtml`, `_Actions.cshtml`), `PublicAPI.Unshipped.txt`, unit tests, consumer skills and website docs/demos.
- Remove the retired web-platform plumbing once both Popover and Tooltip are migrated: drop `interestfor` from `src/StellarAdmin.UI/Client/package.json` and `stellar-admin.js`, delete `src/StellarAdmin.UI/Client/js/interest-fallback.js`, delete `docs/DocsSamples/wwwroot/js/interestfor.min.js` (if unused), delete `src/StellarAdmin.UI/TagHelpers/AnchorPlacement.cs`, remove `.anchored-*` and `[popover][data-anchor-side]` rules from `src/StellarAdmin.UI/Client/css/structure.css`, and clean up the stale `<sel-slider>` row in `skills/stellar-admin-ui/references/javascript.md`.

### Stage 9: Table (`<sel-table>` → `<ui-sa-table>`)

Convert `sel-table.js` and `sel-table/*.js` (933 LOC) into a `@ui-sdk/core` primitive (`<ui-sa-table>` via `definePrimitive` and `createParts`). Because HTML `<table>` and `<tbody>` forbid custom elements around `<tr>`, `<ui-sa-table>` remains a single outer wrapper element around the native `<table>`.

- **Selection (`selection.js`):** Back row selection with `@ui-sdk/core`'s `createSelection` to add Shift+click range selection, uniform `.api` methods (`getSelectedValues()`, `selectAll()`, `clearSelection()`) and `agent.actions`, while keeping native checkboxes as the zero-JS form-posting source of truth and retaining the `MutationObserver` `data-key` memory for htmx row swaps and checkbox-less `tr[data-editing]` rows. Keep `selectedValues` and bubbling `rowselectionchange` (or agree any event change with Jerrie).
- **Row details (`row-details.js`):** Replace the manual `getAnimations()` / `Promise.allSettled` collapse wait with `animateIn` / `animateOut` (gaining timeout safety and clean mid-close cancellation), add focus return to the toggle when a detail row closes around focus, and evaluate `hidden="until-found"` via `bindFindable`. Keep `colspan` sizing, `ResizeObserver` CSS variables (`--sa-table-row-detail-width` and inset variables), `data-row-click` filtering, `data-key` swap restoration, and bubbling `rowdetailexpand` / `rowdetailcollapse` events on the detail `<tr>` so `hx-trigger="rowdetailexpand once"` keeps working.
- **Inline editing (`editing.js`):** Keep column-width locking (`table-layout: fixed`) and cached display-row cancel restoration (`cloneNode(true)` + `htmx.process()`) inside the primitive's editing module (`createInlineEdit` is for single-input text rename, not server-swapped htmx form rows).
- Update `TableTagHelper.cs`, `DataGridTagHelper.cs`, `table.css`, `stellar-admin-panel.js` (if it references `sel-table`), tests, consumer skills and website docs/demos. This also prepares `<ui-sa-table>` for `createGridFocus` / `createRovingFocus` in [grid-keyboard-navigation](grid-keyboard-navigation.md).

### Stage 10: Questionnaire (`<sel-questionnaire>` → `<ui-sa-questionnaire>`)

Convert `sel-questionnaire.js` (384 LOC) into a `@ui-sdk/core` primitive (`<ui-sa-questionnaire>` via `definePrimitive` and `createParts`) while keeping native `<fieldset>`, `<input type="radio">`, `<input type="checkbox">` and `<input type="text">` controls so zero-JS progressive enhancement and ASP.NET Core `asp-for` model binding continue unchanged.

- Adopt `isComposing(event)` and `matchesShortcut` from `@ui-sdk/core` in place of the hand-rolled IME and shortcut checks.
- Add `Home`/`End` navigation alongside the existing mixed radio/checkbox/empty-text Up/Down arrow bridge (keep the bridge custom rather than replacing native radio groups with `createRovingFocus`, which would conflict with native radio tabindex and form submission).
- Keep the `data-replaces-choices` `form=""` mutual-exclusion behavior that ensures only one of choices vs. free-text posts and validates without losing typed text.
- Expose a consistent `.api` (`getValue()`, `select()`, `clear()`, `focus()`), cancelable `valuechange` events and `agent.actions`.
- Update `QuestionnaireTagHelper.cs`, tests, consumer skills and website docs/demos.

### Stage 11: Rich Text Editor host (`<sel-rich-text-editor>` → `<ui-sa-rich-text-editor>`)

Convert the outer `<sel-rich-text-editor>` host in `src/StellarAdmin.UI/Client/js/rich-text-editor/rich-text-editor.js` into a `@ui-sdk/core` primitive (`<ui-sa-rich-text-editor>` via `definePrimitive` and `createParts`), completing the move to zero `sel-*` elements.

- Shared-core bundling constraint is already solved by Stage 8b: `rich-text-editor` is now an entry in the single code-split Rolldown build and shares `ui-sdk-runtime` and popup chunks automatically while keeping ProseKit lazy-loaded only on pages with an editor.
- Replace `#showMacShortcuts()`'s manual `navigator.platform` check and `Ctrl+` string replacement with `@ui-sdk/core`'s `formatShortcut()` and `ariaKeyshortcuts()`.
- Keep ProseKit for the editing surface and ProseMirror-bound widgets (`prosekit-inline-popover-*`, `prosekit-autocomplete-*`, `prosekit-table-handle-*`, `prosekit-resizable-*`).
- Expose live `value`, `.api` (`getValue()`, `setValue()`, `focus()`, `openLinkPopover()`, `pickImage()`), cancelable `valuechange` and `agent.actions`.
- Update `RichTextEditorTagHelper.cs`, tests, consumer skills and website docs/demos.

## Out of scope / keep custom

- **Admin panel custom elements (`src/StellarAdmin/Client/js/stellar-admin-panel.js`)**: `admin-remote-sheet`, `admin-create-sheet`, `admin-lookup-picker`, `admin-lookup-created`, `admin-lookup-sheet-editor`, `admin-multi-lookup-sheet-editor` and `admin-dependent-field` are admin-panel and htmx orchestration layered on top of `ui-dialog` and `ui-command`. Keep custom.
- **Image script (`src/StellarAdmin.UI/Client/js/image.js`)**: the lightbox already uses `ui-dialog`. Its small hover preview (`popover="manual"` + viewport clamping) stays outside this plan unless `<sa-image>` is revisited separately.

## Checklist per completed stage

Follow the same pass discipline used in the trial:

1. Check the exact `0.1.0-beta.13` API in `node_modules/@ui-sdk/web/custom-elements.json` and package docs, and agree any breaking Razor/JS API changes with Jerrie before editing.
2. Update tag helpers, client JS, component CSS and `PublicAPI.Unshipped.txt` (where public C# types or attributes change).
3. Update `StellarAdmin.UI.Tests`, `StellarAdmin.IntegrationTests` (where applicable), DocsSamples and any admin panel callers.
4. Run `npm run build`, `npm run check`, `npm run fmt:check`, `dotnet test` and browser verification on DocsSamples (and AdminPlayground where used).
5. Regenerate consumer skills (`skills generate` / `skills check`) and update the corresponding website docs and demos in `../website`.
6. Record decisions, bundle size impact, verification results and anything not checked in the Progress log below.

## Progress log

### Stage 1: Message Scroller (2026-12-03)

`<sa-message-scroller>` now renders ui-sdk's Scroll Area (`@ui-sdk/web/scroll-area`) and `sel-message-scroller.js` (300 LOC) is removed. Decisions approved by Jerrie (2026-12-03):

- Replace `auto-scroll` and `initial-position` (and `MessageScrollerPosition`) with `stick-to-end` (`bool?`, default `true`), emitting `stick-to-end` on `<ui-scroll-area>` with zero custom JS.
- Build `<sa-message-scroller-button>` directly on `<ui-scroll-area-scroll-to-end>` wrapping a native button (same pattern as `<sa-carousel-next>`), adding `for` and dropping `direction` and `MessageScrollerDirection`. Empty renders the secondary icon button with `aria-label="Scroll to end"` (moving an author's `aria-label` onto the button). Non-empty wraps the author's button.
- Keep native scrollbars by omitting `<ui-scroll-area-scrollbar>` and `<ui-scroll-area-thumb>`.

Changes:

- Tag helpers (`src/StellarAdmin.UI/TagHelpers/MessageScroller/`): `<sa-message-scroller>` renders `<ui-scroll-area>`, `<sa-message-scroller-viewport>` renders `<ui-scroll-area-viewport>` (dropping hardcoded `tabindex="0"` so ui-sdk manages focusability only when overflowing without focusable children), `<sa-message-scroller-content>` renders `<ui-scroll-area-content>`, and `<sa-message-scroller-button>` renders `<ui-scroll-area-scroll-to-end>`. `MessageScrollerPosition.cs` and `MessageScrollerDirection.cs` are deleted and `PublicAPI.Unshipped.txt` is updated.
- Client: removed `sel-message-scroller.js`, imported `@ui-sdk/web/scroll-area` in `stellar-admin.js`, and updated `message-scroller.css` to set `display: block`/`display: contents` for first paint, style visibility from `ui-scroll-area-scroll-to-end`'s `data-visible` on the inner button, scope the floating position and surface styling to direct children of `.sa-message-scroller`, and drop `[data-pending-scroll]` and `[data-direction]`.
- DocsSamples (`docs/DocsSamples/Pages/MessageScroller/`): replaced `_InitialPosition.cshtml` with `_StartAtTop.cshtml` (`stick-to-end="false"`) and `_Directions.cshtml` with `_Controls.cshtml` (external `<sa-message-scroller-button for>` and a Back to top button calling `api.scrollToStart()`). Updated `skills.examples.json`, `skills/stellar-admin-ui/references/javascript.md`, and regenerated `skills/stellar-admin-ui/references/components/message-scroller.md`.
- Tests: added 13 TUnit tests under `tests/StellarAdmin.UI.Tests/TagHelpers/MessageScroller/`.
- Bundle size: `stellar-admin.js` is 392,295 B minified (129,458 B gzipped) after replacing `sel-message-scroller.js` with `@ui-sdk/web/scroll-area`.

Verified:

- Client: `npm run build`, `npm run check`, and `npm run fmt:check` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `DocsSamples` build, `StellarAdmin.UI.Tests` 924/924, and `StellarAdmin.UI.IntegrationTests` 19/19 pass. Touched C# files formatted with CSharpier.
- Skills: `skills generate` and `skills check` pass.
- Headless Chromium on DocsSamples `/MessageScroller` (5/5 checks plus screenshots checked by eye): Intro starts at bottom with button hidden and inert, scrolling up reveals the centered button and clicking returns to bottom with sticking resumed, Start at Top starts at `scrollTop = 0` with button visible, Controls' Back to top calls `api.scrollToStart()` and the external `for` button jumps back to end, and New Messages follows appended items while sticking and stays put when scrolled up. Overflowing viewports get `tabindex="0"` and the non-overflowing viewport gets none.
- Website (`../website`, committed as `9a521332`): `message-scroller.mdx` rewritten to match `carousel.mdx` (two-sentence intro paragraph, `uiSdk: scroll-area` frontmatter, Composition tree, Built on ui-sdk section, Start at top, Controls outside the scroller, New messages, JavaScript API, Accessibility, API reference), and `javascript.mdx`'s Message Scroller row updated. `docs generate demos` exported the 4 Message Scroller demos and snippets plus the 3 new hashed assets they reference, and the unrelated regenerated demos were restored to `HEAD`. `oxlint` (0 warnings/errors), `pnpm types:check`, and `pnpm build` (including prerender) pass. `oxfmt --check` reported 3 pre-existing formatting issues in untouched files.

Not checked: right-to-left layout, real touch/trackpad scrolling, keyboard-only focus move to viewport, screen reader output, and live visual review of the built website page.

### Stage 2: Icon Picker (2026-12-03)

`<sa-icon-picker>` now renders a standalone multi-part `@ui-sdk/core` primitive (`<ui-sa-icon-picker>` and its part tags) and `sel-icon-picker.js` (517 LOC) is removed. Decisions approved by Jerrie (2026-12-03):

- Build Icon Picker as a standalone `@ui-sdk/core` primitive (`definePrimitive` + `createParts`) using the `ui-sa-*` prefix for StellarAdmin's own ui-sdk primitives (`<ui-sa-icon-picker>`, `<ui-sa-icon-picker-trigger>`, `<ui-sa-icon-picker-value>`, `<ui-sa-icon-picker-content>`, `<ui-sa-icon-picker-search>`, `<ui-sa-icon-picker-scroll>`, `<ui-sa-icon-picker-grid>`, `<ui-sa-icon-picker-name>`, `<ui-sa-icon-picker-count>`, `<ui-sa-icon-picker-clear>`).
- Own the popup inside the primitive via `createPopup` (`popoverPreset`), `popupTrigger` and `popupContent` rather than nesting a separate `<ui-popover>`, with zero `.sa-*` CSS classes hardcoded in JS.
- Keep `layout="inline"` on native radio tiles inside a toggle group for zero-JS progressive enhancement, wired into the primitive's `value`, `api` and `valuechange`.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/web-components/ui-sa-icon-picker.js`, `stellar-admin.js`, `icon-picker.css`, `src/StellarAdmin/Client/css/client.css`): removed `sel-icon-picker.js`, added `ui-sa-icon-picker.js` exposing `sanitizeSvg`, `iconPicker` and `iconPickerParts`, with live `value`/`open` properties, `icons` property, `api` (`getValue`, `setValue`, `clear`, `isOpen`, `setOpen`, `open`, `close`, `toggle`, `focus`, `search`), cancelable `valuechange`/`openchange` events, `agent` metadata, `createRovingFocus` RTL-aware 2D grid navigation over `<div role="row" style="display: contents">` + `<button role="gridcell">`, 240-cell `IntersectionObserver` batching, and Escape-clears-search-before-closing. Updated `icon-picker.css` to style `<ui-sa-icon-picker-content>` via `data-starting-style`/`data-ending-style`, add first-paint `display: contents` on wrapper parts, and style `[data-slot="icon-picker-cell"]`, `[data-slot="icon-picker-empty"]` and `[data-slot="icon-picker-missing"]`. Updated `.sa-icon-picker-cell-trigger` in `client.css` and rebuilt `stellar-admin-panel.css`.
- Tag helpers & tests: updated `IconPickerTagHelper.cs` (no public C# API changes) to render `<ui-sa-icon-picker>` and its part tags with primitive attributes (`default-value`, `placeholder`, `icons-url`, `layout`, `required`, `disabled`, `read-only`) and SSR `data-slot="icon-picker-input"` hidden input. Updated `IconPickerTagHelperTests.cs` and `IconEditorTests.cs`.
- Consumer skills: added `<sa-icon-picker>` (`<ui-sa-icon-picker>`) to `skills/stellar-admin-ui/references/javascript.md` and ran `skills generate` and `skills check`.
- Bundle size: `stellar-admin.js` is 406,807 B minified (134,128 B gzipped), up from 392,295 B (129,458 B gzipped) after adding `popoverPreset` and the multi-part `ui-sa-icon-picker` primitive.

Verified:

- Client: `npm run build`, `npm run check`, and `npm run fmt:check` in `src/StellarAdmin.UI/Client/`, plus `npm run build:css` in `src/StellarAdmin/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `DocsSamples` build, `StellarAdmin.UI.Tests` 924/924, `StellarAdmin.IntegrationTests` (`IconEditorTests`) 16/16, and `StellarAdmin.UI.IntegrationTests` 19/19 pass. Touched C# files formatted with CSharpier.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on DocsSamples `/IconPicker` (27/27 assertions plus screenshots checked by eye): Intro opens on click with search focused and 16 cells in ARIA rows with `waves-ladder` selected first, keyword search (`"wire"` → `wifi`) works, first Escape clears search while keeping popup open, `ArrowDown` moves into grid, 2D arrows and `ArrowUp` from row 0 back to search work, RTL `ArrowLeft`/`ArrowRight` swap direction, clicking `coffee` fires `valuechange` (`item-press`) and native `change`, updates trigger and returns focus, Clear resets to placeholder, inline layout selects and second-click deselects optional tiles, Icons URL lazily loads 10,022 icons in 240-cell batches (`240` → `480` on scroll) and closes on Escape with empty search. Zero console/runtime errors and zero failed requests.
- Website (`../website`): updated `icon-picker.mdx` (intro paragraph, JavaScript API section, updated Accessibility section) and `javascript.mdx` (`<ui-sa-icon-picker>` row), exported the 6 Icon Picker demos and the 2 new hashed assets (`stellar-admin.llxd2yn832.js`, `stellar-admin.wug78wjqa3.css`) and restored unrelated demos to `HEAD`. `oxlint` (0 warnings/errors), `pnpm types:check`, and `pnpm build` (including prerender) pass.

Not checked: touch device presentation, screen reader output, AdminPlayground live inline-table icon editing, and live visual review of the built website page.

### Stage 3: Image Upload (2026-12-03)

`<sa-image-upload>` now renders a `@ui-sdk/core` primitive (`<ui-sa-image-upload>` with `<ui-sa-image-upload-remove>`, `<ui-sa-image-upload-cancel>`, `<ui-sa-image-upload-undo>`) wrapping `@ui-sdk/web/file-input` (`<ui-file-input>`, `<ui-file-input-dropzone>`, `<ui-file-input-trigger>`), and `sel-image-upload.js` (475 LOC) is removed. Decisions approved by Jerrie (2026-12-03):

- Build the outer upload and staging wrapper as a `@ui-sdk/core` primitive (`<ui-sa-image-upload>` via `definePrimitive` + `createParts`) rather than keeping a plain `HTMLElement` (`<sel-image-upload>`), matching `<ui-sa-icon-picker>` with `.api`, live `value`, read-only `uploading` getter, cancelable `valuechange` and `agent` metadata.
- Compose an unnamed `<ui-file-input>` + `<ui-file-input-dropzone>` + `<ui-file-input-trigger>` inside `<ui-sa-image-upload>` for editable controls (and omit `<ui-file-input>` completely in `readonly` mode), replacing manual `<input type="file">`, drag/drop tracking, keyboard dropzone activation and type/size checks while gaining clipboard paste, `data-drag-accept`/`data-drag-reject` states and `<fieldset disabled>` inheritance.
- Replace the empty dropzone's `<div role="button">` with a native `<button type="button">` inside `<ui-file-input-trigger>`.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/web-components/ui-sa-image-upload.js`, `stellar-admin.js`, `image-upload.css`, `src/StellarAdmin/Client/js/stellar-admin-panel.js`): removed `sel-image-upload.js`, added `ui-sa-image-upload.js` exposing `imageUpload` and `imageUploadParts` with `value`, read-only `uploading`, `api` (`getValue`, `setValue`, `getState`, `isUploading`, `isChanged`, `open`, `upload`, `remove`, `cancel`, `undo`, `focus`), cancelable `valuechange`, `agent.actions`, silenced inner `file-input` live-region announcements so `image-upload-note` stays the single live region, document-capture form `submit`/`reset` guards, and restoration of `removed` state if an upload started from `removed` is canceled or fails. Updated `image-upload.css` with first-paint display rules, `ui-file-input-dropzone` layout grid/flex rules across all four layouts, `data-dragging` and `data-drag-reject` visual states, and native button sizing on `.sa-image-upload-drop`. Updated `stellar-admin-panel.js` (and rebuilt `wwwroot/stellar-admin-panel.js`) to query `ui-sa-image-upload`.
- Tag helpers & tests: updated `ImageUploadTagHelper.cs` (no public C# API changes) to render `<ui-sa-image-upload>`, `<ui-file-input>` (without `name`, omitting `max-size` when `<= 0`, omitted in `readonly` mode), `<ui-file-input-dropzone>`, `<ui-file-input-trigger>`, and `<ui-sa-image-upload-remove>`/`cancel`/`undo` wrappers. Updated `ImageUploadTagHelperTests.cs` and `ImageEditorTests.cs`.
- Consumer skills: added `<sa-image-upload>` (`<ui-sa-image-upload>`) to `skills/stellar-admin-ui/references/javascript.md` and ran `skills generate` and `skills check`.
- Bundle size: `stellar-admin.js` is 425,183 B minified (140,200 B gzipped), up from 406,807 B (134,128 B gzipped) after adding `@ui-sdk/web/file-input` and `ui-sa-image-upload`.

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/`, plus `npm run build:js` in `src/StellarAdmin/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 924/924, `StellarAdmin.IntegrationTests` (`ImageEditorTests`) 15/15 and `StellarAdmin.UI.IntegrationTests` 19/19 pass. Touched C# files formatted with CSharpier.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on DocsSamples `/ImageUpload` (22/22 assertions plus full-page screenshot checked by eye): all 7 examples render cleanly (`dropzone`, `compact`, `attachment`, `limits`, `cell`, `disabled`, `readonly`), unnamed `ui-file-input` on editable layouts and omitted on `readonly`, native `<button>` dropzone trigger, drag-reject (`data-dragging` + `data-drag-reject`) and PDF drop error, real PNG upload through `uploading` (`aria-busy="true"`) to `filled` with hidden input sync and `valuechange("upload")`, cancelable `valuechange`, Compact staged remove + cancel-from-removed restoring `removed` + dynamic Undo restoring original, Attachment remove + static Undo, Limits oversized rejection, Cell immediate clear + `aria-label` flip, Disabled and ReadOnly mutation guards, and form submit blocking while uploading. Zero console/runtime errors and zero failed requests.
- Website (`../website`): updated `image-upload.mdx` (`webComponent: true`, `<WebComponent tag="sa-image-upload" element="ui-sa-image-upload" uiSdkCore />`, rewritten prose, JavaScript API table and snippet, updated Accessibility and API Reference) and `javascript.mdx` (`<ui-sa-image-upload>` row), exported the 7 Image Upload demos and 2 new hashed assets (`stellar-admin.40tfl28nbo.css`, `stellar-admin.5xyf4tmk0r.js`), and restored unrelated regenerated demos to `HEAD`. `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: clipboard paste in a real browser gesture, touch device presentation, screen reader output, AdminPlayground live inline-table image editing, and live visual review of the built website page.

### Stage 4: Sidebar (2026-12-03)

`<sa-sidebar-wrapper>` now renders a `@ui-sdk/core` primitive (`<ui-sa-sidebar>`, `<ui-sa-sidebar-trigger>`, `<ui-sa-sidebar-backdrop>`) and `sel-sidebar.js` (113 LOC) is removed. Decisions approved by Jerrie (2026-12-03):

- Build on `definePrimitive` + `createParts` + `bindLayer` rather than `createPopup` + `dialogPreset`, keeping desktop panel and mobile drawer in one DOM element while plugging the open mobile drawer into ui-sdk's shared Escape / outside-press dismissal stack and handling `inert`, focus move/return and scroll lock locally.
- Replace native Invoker Commands (`command="--toggle-sidebar"`, `command="--close-mobile"`, `commandfor`) with `<ui-sa-sidebar-trigger>` and `<ui-sa-sidebar-backdrop>` parts, and add an optional `for` attribute on `<sa-sidebar-trigger>` for external triggers.
- Add optional `open` (`bool?`, default `true`) and `cookie` (`string?`) attributes on `<sa-sidebar-wrapper>` to persist desktop open/collapsed state via `@ui-sdk/core`'s `createCookieStorage` and read it on the server during SSR for zero-flash navigation.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/web-components/ui-sa-sidebar.js`, `stellar-admin.js`, `sidebar.css`): removed `sel-sidebar.js`, added `ui-sa-sidebar.js` exposing `sidebar` and `sidebarParts` with `open`, `openMobile`, read-only `isMobile`, `api` (`isOpen`, `setOpen`, `open`, `close`, `isOpenMobile`, `setOpenMobile`, `openMobile`, `closeMobile`, `isMobile`, `toggle`), cancelable `openchange` and `openmobilechange` events, `agent.actions`, `bindLayer` stacked mobile dismissal, `inert` on hidden off-canvas/mobile panels and background siblings while open on mobile, `role="dialog"` / `aria-modal="true"` on mobile, focus move and return, body scroll lock, and `createCookieStorage` desktop persistence. Updated `sidebar.css` with first-paint display rules for `ui-sa-sidebar`, `ui-sa-sidebar-trigger` and `ui-sa-sidebar-backdrop` and updated the backdrop selector to `.sa-sidebar[data-mobile="open"] > ui-sa-sidebar-backdrop > &`.
- Tag helpers, API & tests (`SidebarWrapperTagHelper.cs`, `SidebarTagHelper.cs`, `SidebarTriggerTagHelper.cs`, `PublicAPI.Unshipped.txt`, `tests/StellarAdmin.UI.Tests/TagHelpers/Sidebar/`): added `Open`, `Cookie` and `ViewContext` on `SidebarWrapperTagHelper` and `For` on `SidebarTriggerTagHelper`; rendered `<ui-sa-sidebar>`, `<ui-sa-sidebar-trigger>` (moving user attributes to the inner `<button>` so `in-aria-expanded` / `not-in-aria-expanded` continue to work) and `<ui-sa-sidebar-backdrop>` with initial SSR state attributes and zero `command`/`commandfor` attributes. Added 13 TUnit tests across `SidebarWrapperTagHelperTests.cs`, `SidebarTagHelperTests.cs` and `SidebarTriggerTagHelperTests.cs`.
- Consumer skills: updated `skills/stellar-admin-ui/references/javascript.md`, `conventions.md` and `layout.md`, and ran `skills generate` and `skills check`.
- Bundle size: `stellar-admin.js` is 432,089 B minified (142,327 B gzipped), up from 425,183 B (140,200 B gzipped) after adding `bindLayer`, `createCookieStorage` and `ui-sa-sidebar`.

Verified:

- Client: `npm run check`, `npm run fmt:check` and `npm run build` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 937/937 and `StellarAdmin.UI.IntegrationTests` 19/19 pass. Touched C# files formatted with CSharpier.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on DocsSamples `/DocsStatic?name=Sidebar/_Intro`, `_CollapsibleIcon`, `_AlternateTriggerIcon` and `/Sidebar` (17/17 assertions plus desktop, mobile and icon-collapsed screenshots checked by eye): desktop expanded/collapsed off-canvas + `inert`, cancelable `openchange`, external `for` trigger sync, cookie write + hydration, mobile dialog ARIA + `inert` inset + scroll lock + focus move, stacked Escape (first Escape closes nested footer `<sa-menu>`, second Escape closes mobile drawer and returns focus), backdrop click close + focus return, mobile-to-desktop resize reset, icon rail staying interactive while collapsed, alternate trigger icon swap via `aria-expanded`, static `collapsible="none"` no-op in dialog, and zero console/runtime errors or failed requests.
- Website (`../website`): updated `sidebar.mdx` (`webComponent: true`, intro paragraph, `<WebComponent tag="sa-sidebar-wrapper" element="ui-sa-sidebar" uiSdkCore />`, Remembering state, JavaScript API, updated Accessibility and API Reference for `open`, `cookie` and `for`) and `javascript.mdx` (`<ui-sa-sidebar>` row and Trigger parts section), exported the 9 Sidebar demos and 2 new hashed assets (`stellar-admin.3vcdbyapgr.css`, `stellar-admin.m0gts4g7np.js`) and restored unrelated demos and old assets to `HEAD`. `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: touch device presentation, screen reader output, AdminPlayground live sidebar layout, and live visual review of the built website page.

### Stage 5: Collection Editor (2026-12-03)

`<sa-list-editor>` and `<sa-dictionary-editor>` now render two composable `@ui-sdk/core` web component families (`<ui-sa-list-editor>` + parts and `<ui-sa-dictionary-editor>` + parts) backed by one shared JS factory in `ui-sa-collection-editor.js`, and `sel-collection-editor.js` (1,066 LOC) is removed. Decisions approved by Jerrie (2026-12-03):

- Split the monolithic `<sel-collection-editor>` into two composable custom-element families (`<ui-sa-list-editor*>` and `<ui-sa-dictionary-editor*>`) sharing one internal factory in `ui-sa-collection-editor.js`, so each exposes an idiomatic `value` and `.api` shape (`string[]` + `move()` vs. `{ key, value }[]` + `toObject()`) and registers only its own parts (`handle` on list, `head` on dictionary).
- Keep `<sa-list-editor />` and `<sa-dictionary-editor />` self-closing in Razor with zero breaking C# API changes, and keep the reorder announcement text internal in JS for now.
- Use `@ui-sdk/core`'s lower-level drag and accessibility building blocks (`bindDrag`, `dragThreshold`, `createAutoScroll`, `announce`, `prepareAnnouncements`, `keepFocus`) rather than `createReorder` so live `<input>`/`<select>` values, validation state and FLIP slide animations stay intact while fixing container auto-scrolling and adding screen-reader announcements.
- Keep `formAssociated: true` on `createParts` for native `:disabled` matching, observe ancestor `<fieldset disabled>` mutations (since browsers snapshot `formDisabledCallback` at `customElements.define()` time), and manage an unnamed visually hidden native `<input>` for `min-items` HTML5 constraint validation without relying on internal `@ui-sdk/core/renderer` exports.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/web-components/ui-sa-collection-editor.js`, `stellar-admin.js`, `collection-editor.css`): removed `sel-collection-editor.js`, added `ui-sa-collection-editor.js` exporting `listEditor`/`listEditorParts` (`ui-sa-list-editor`, `-items`, `-item`, `-handle`, `-remove`, `-empty`, `-add`, `-count`) and `dictionaryEditor`/`dictionaryEditorParts` (`ui-sa-dictionary-editor`, `-head`, `-items`, `-item`, `-remove`, `-empty`, `-add`, `-count`), exposing `value`, `count`, `dropBlankRows()`, `.api` (`getValue`, `setValue`, `getCount`, `add`, `remove`, `clear`, `dropBlankRows`, `validate`, `focus`, plus `move` on list and `toObject` on dictionary), cancelable non-bubbling `valuechange`, bubbling native `change` on structural edits, `agent.actions`, external `for="id"` support on Add parts, and plain-DOM ghost cloning during drag. Updated `collection-editor.css` with first-paint display and `[hidden]` rules, `.sa-collection-editor-item + .sa-collection-editor-item` dividers, descendant `.sa-collection-editor-handle` selector and `.sa-collection-editor-validity` visually hidden styling.
- Renderer & tests (`CollectionEditorRenderer.cs`, `CollectionEditorTexts.cs`, `ListEditorTagHelperTests.cs`, `DictionaryEditorTagHelperTests.cs`, `CollectionEditorTests.cs`): rendered the composable `<ui-sa-list-editor*>` and `<ui-sa-dictionary-editor*>` elements with `role="list"` / `role="listitem"` and clean primitive attributes (`name`, `min-items`, `max-items`, `numbered`, `sortable`, `unique`, `read-only`, `disabled`, `texts`), removing the last `command` / `commandfor` Invoker Commands usage in `StellarAdmin.UI`.
- Consumer skills: updated `skills/stellar-admin-ui/references/javascript.md` with `<ui-sa-list-editor>` and `<ui-sa-dictionary-editor>` and replaced the Invoker Commands section with Trigger parts, and ran `skills generate` and `skills check`.
- Bundle size: `stellar-admin.js` is 441,129 B minified (145,377 B gzipped), up from 432,089 B (142,327 B gzipped).

Verified:

- Client: `npm run check`, `npm run fmt:check` and `npm run build` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 937/937, `StellarAdmin.UI.IntegrationTests` 19/19 and `StellarAdmin.IntegrationTests` (`CollectionEditorTests`) 16/16 pass. Touched C# files formatted with CSharpier.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on DocsSamples `/ListEditor` and `/DictionaryEditor` (11/11 checks plus screenshots checked by eye): composable parts and ARIA roles, zero `sel-collection-editor` or `commandfor`, add / Enter / Escape discard / remove / renumber / `valuechange` + bubbling `change`, handle Arrow + Alt+Arrow + `api.move` reorder with live-region announcements, real pointer drag with ghost and clean settle, external `for="id"` add trigger, cancelable `valuechange`, multi-line and `key=value` / `key: value` paste, `dropBlankRows()`, `disabled` and dynamic `<fieldset disabled>` toggling, casing + duplicate + `min-items` HTML5 form validation (unnamed validity input), enum key-select deduplication, `toObject()`, and zero console/runtime errors or failed requests.
- Website (`../website`): updated `list-editor.mdx` and `dictionary-editor.mdx` (`webComponent: true`, intro paragraph, `<WebComponent ... uiSdkCore />`, JavaScript API, updated Accessibility) and `javascript.mdx` (`<ui-sa-list-editor>` and `<ui-sa-dictionary-editor>` rows, removed Invoker Commands note), exported the 9 List Editor and 7 Dictionary Editor demos plus 2 new hashed assets (`stellar-admin.kardjlm6o8.css`, `stellar-admin.ub4s2bhsqe.js`), and restored unrelated demos and old assets to `HEAD`. `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: touch device drag, screen reader output, dragging inside a scrollable Sheet/Dialog container, and live visual review of the built website pages.

### Stage 6: Rich Text Editor (2026-12-04)

`<sa-rich-text-editor>` keeps ProseKit in its separate lazy-loaded `rich-text-editor.js` bundle, while its formatting toolbar, formatting toggles and link editor now use `@ui-sdk/web/toolbar`, `@ui-sdk/web/toggle` and `@ui-sdk/web/popover` imported from `stellar-admin.js` so every ui-sdk element shares one `@ui-sdk/core` instance and layer stack.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/stellar-admin.js`, `src/StellarAdmin.UI/Client/js/rich-text-editor/rich-text-editor.js`, `src/StellarAdmin.UI/Client/css/components/toggle.css`, `src/StellarAdmin.UI/Client/css/components/rich-text-editor.css`): imported `@ui-sdk/web/popover`, `@ui-sdk/web/toggle` and `@ui-sdk/web/toolbar` in `stellar-admin.js`. Updated `rich-text-editor.js` to handle `pressedchange` on `<ui-toggle>` (with a microtask `#sync(true)` after cancel so `@ui-sdk/core` does not drop re-entrant state writes), drive `<ui-toolbar-button disabled>` for `undo`/`redo`/`table`, populate the `<ui-popover>` URL input on `openchange` via an `activeLinkHref()` helper that handles both collapsed cursors and non-collapsed link ranges, preserve ProseMirror selection on `mousedown` across `ui-popover-trigger` and `ui-menu-trigger`, and remove the manual disabled-toolbar loop. Updated `toggle.css` to support native `<button>` toggles (`[data-pressed]`, `[aria-pressed="true"]`, `:focus-visible`, `:disabled`, `[aria-disabled="true"]`, `[data-disabled]`) alongside checkbox-in-label toggles, and updated `rich-text-editor.css` with first-paint `display: contents` rules, `.sa-rich-text-editor-link` transitions (`data-starting-style`/`data-ending-style`), and `[data-action="link"][data-active]` highlighting.
- Tag helper & tests (`RichTextEditorTagHelper.cs`, `RichTextEditorTagHelperTests.cs`): rendered `<ui-toolbar>` (with `disabled` and `inert` when disabled), `<ui-toolbar-button>` around action buttons, the `<ui-menu-trigger>` block menu and the `<ui-popover-trigger for="{id}-link">` link button, `<ui-toolbar-separator>` vertical dividers, `<ui-toggle><button>` formatting toggles in both the toolbar and selection bubble, and `<ui-popover data-rich-text-editor-link>` + `<ui-popover-content hidden>` for the link editor (with zero breaking C# API changes). Updated `RichTextEditorTagHelperTests.cs`.
- Consumer skills: updated `<sa-rich-text-editor>` in `skills/stellar-admin-ui/references/javascript.md` and ran `skills generate` and `skills check`.
- Bundle size: `stellar-admin.js` is 457,292 B minified (149,414 B gzipped), up from 441,129 B (145,377 B gzipped). `rich-text-editor.js` is 454,782 B minified (138,418 B gzipped).

Verified:

- Client: `npm run check`, `npm run fmt:check` and `npm run build` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 937/937, `StellarAdmin.UI.IntegrationTests` 19/19 and `StellarAdmin.IntegrationTests` (`RichTextEditorTests`) 8/8 pass. Touched C# files formatted with CSharpier.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on DocsSamples `/RichTextEditor` (12/12 checks plus overview, block-menu and link-popover screenshots checked by eye): single Tab stop on `<ui-toolbar>` (`tabindex="0"` only on **Text style** while Undo/Redo are initially disabled), `ArrowRight`/`ArrowLeft` roving focus visiting disabled Redo, `ArrowDown` opening **Text style** `<ui-menu>` and `Escape` returning focus to **Text style**, clicking **Italic** formatting selected text without losing selection and syncing `aria-pressed="true"` plus enabling **Undo**, clicking **Undo** reverting formatting, clicking toolbar **Link** opening `<ui-popover>` and focusing the URL input, clicking toolbar **Link** again closing it cleanly, pressing `Enter` adding the link and returning focus to the editor with `data-active` set, reopening on an existing link populating and selecting the full URL with `Escape` returning focus to the trigger, clicking **Remove link** removing the link and clearing `data-active`, opening from the selection bubble and clicking **Apply** adding the link, read-only rendering no toolbar/popover, disabled rendering `<ui-toolbar disabled inert>` with all buttons `aria-disabled="true"`, and zero console/runtime errors or failed requests.
- Website (`../website`): updated `rich-text-editor.mdx` (`Script` and `Accessibility` sections) and `javascript.mdx` (`<sa-rich-text-editor>` row), exported the 5 Rich Text Editor demos plus the 3 newly referenced hashed assets (`rich-text-editor.5akfg7tej6.js`, `stellar-admin.2c0c96u3d3.js`, `stellar-admin.fy465j43az.css`), removed the unreferenced old `rich-text-editor.ofc0sut2aw.js`, and restored unrelated regenerated demos and old `stellar-admin.*` assets to `HEAD`. `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: right-to-left toolbar navigation, touch device presentation, screen reader speech output, rich text editor inside a modal Sheet/Dialog, and live visual review of the built website page.

### Stage 7: Popover (`<sa-popover>`) (2026-12-04)

`<sa-popover>` now renders `@ui-sdk/web/popover`'s composable elements 1:1 through `sa-popover-*` Tag Helpers (breaking change from the single-element native `popover` + `popovertarget` / `interestfor` API, approved by Jerrie on 2026-12-04). Because `@ui-sdk/web/popover` was already imported in `stellar-admin.js` during stage 6, the migration adds zero JavaScript bytes to the bundle.

Changes:

- Tag helpers & API (`src/StellarAdmin.UI/TagHelpers/Popover/`, `PublicAPI.Unshipped.txt`): replaced the single-element `PopoverTagHelper` and removed `PopoverRenderingHelper.cs` and `PopoverAlign.CenterWithin`. Added composable Tag Helpers mirroring `@ui-sdk/web/popover` 1:1: `<sa-popover>` (`<ui-popover>`, with `open`, `modal`, `dismissible`, `open-on-hover`, `delay`, `close-delay`, `presentation`, `container`), `<sa-popover-trigger>` (`<ui-popover-trigger>`, wrapping the author's button, with `for`, `shortcut`, `disabled`, `focusable-when-disabled`), `<sa-popover-content>` (`<ui-popover-content hidden>`, with `side`, `align`, `side-offset` defaulting to `8`, `align-offset`, `collision-padding`, `arrow-padding`, `anchor`, `initial-focus`, `final-focus`, `keep-mounted`, `inline`, `container`), `<sa-popover-arrow>` (`<ui-popover-arrow>`), `<sa-popover-header>` (`<div>`), `<sa-popover-title>` (`<ui-popover-title>`, with `as-child`), `<sa-popover-description>` (`<ui-popover-description>`, with `as-child`), `<sa-popover-close>` (`<ui-popover-close>`, with `for`) and `<sa-popover-shortcut>` (`<ui-popover-shortcut>`, with `shortcut`), plus `PopoverModal` (`NonModal`, `TrapFocus`, `Modal`) and `PopoverPresentation` (`Popover`, `Sheet`, `Auto`).
- CSS (`popover.css`, `button-group.css`, `input-group.css`, `rich-text-editor.css`): moved first-paint `display: contents` for `ui-popover`, `ui-popover-trigger` and `ui-popover-close` into `popover.css` (deduplicating from `rich-text-editor.css`), styled `.sa-popover-content` with `data-starting-style` / `data-ending-style` transitions and `data-presentation="sheet"`, styled `.sa-popover-arrow` on all four `data-side` edges (relying on ui-sdk's inline centered `left`/`top` without extra `-50%` translate), and updated `.sa-button-group` (using `> :first-child` inside overlay/trigger wrappers since ui-sdk overwrites `data-slot="button"` with `data-slot="popover-trigger"`) and `.sa-input-group-addon` so split buttons and addon buttons keep joined borders, corner radii and negative edge margins when wrapped in overlay roots or trigger parts.
- DocsSamples, Showcase & tests (`docs/DocsSamples/Pages/Popover/`, `ButtonGroup/_WithPopover.cshtml`, `Showcase/GalleryParts/_Overlays.cshtml`, `_ButtonGroups.cshtml`, `_InputGroups.cshtml`, `tests/StellarAdmin.UI.Tests/TagHelpers/Popover/`): updated all 8 existing Popover samples, added `_Arrow.cshtml`, placed `<sa-popover-trigger for="popover-hover">` inside `<p>` with `<sa-popover id="popover-hover">` after `</p>` in `_Hover.cshtml` so block children inside `<sa-popover-content>` do not auto-close the `<p>`, updated `_ButtonGroup`, `_WithPopover` and Showcase gallery usages, and added 18 TUnit tests across `PopoverTagHelperTests.cs`, `PopoverContentTagHelperTests.cs` and `PopoverPartsTagHelperTests.cs`.
- Consumer skills: updated `skills/stellar-admin-ui/SKILL.md`, `references/conventions.md`, `references/javascript.md` and `tools/StellarAdmin.Cli/Skills/skills.examples.json`, and ran `skills generate` and `skills check`.
- Bundle size: `stellar-admin.js` unchanged at 457,292 B minified (149,414 B gzipped).

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `DocsSamples` build, `StellarAdmin.UI.Tests` 952/952 and `StellarAdmin.UI.IntegrationTests` 19/19 pass. Touched C# files pass `csharpier check` (16 files).
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on DocsSamples `/Popover` and `/Showcase/Masonry` (23/23 assertions plus screenshots checked by eye): zero `popovertarget` / `interestfor` attributes on `/Popover`, Intro click open with focus move inside and Escape close with focus return, ButtonGroup split-button border and radius joining (`0px` inner radii and `0px` shared border) with bottom-end opening, Hover content hidden initially (no `<p>` auto-close leak) opening after pointer rest and closing on leave, Arrow centered to the exact pixel (`526 === 526`) on the top edge of a bottom popover, Offset `side-offset="20"` producing a 20px gap, Manual dismiss (`dismissible="false"`) refusing Escape while raising `dismissattempt` and closing via `<sa-popover-close>`, JS API `open()` / `close()` / `toggle()` anchored to `#popover-js-api-avatar`, JS Events `openchange` / `openchangecomplete` and `preventDefault()` cancellation, Showcase Masonry external `for` triggers in Overlays, ButtonGroups and InputGroups, and zero console/runtime errors.
- Website (`../website`): rewrote `popover.mdx` (`uiSdk: popover`, Usage tree, Built on ui-sdk, Arrow example, `<p>` trigger callout, JS API and events table, Accessibility and full 9-part API reference) and updated `javascript.mdx`, exported the 9 Popover demos, `button-group-with-popover`, 3 Showcase HTML demos and the 2 new hashed CSS assets (`site.zxzx5goilp.css`, `stellar-admin.6yf561i9am.css`), and restored 621 unrelated regenerated files to `HEAD`. `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: touch device `presentation="sheet"` swipe gesture, right-to-left layout, `initial-focus` / `final-focus` selectors in a live browser, screen reader speech output, and live visual review of the built website page.

### Stage 8: Tooltip (`<sa-tooltip>`) (2026-12-04)

`<sa-tooltip>` now renders `@ui-sdk/web/tooltip`'s composable elements 1:1 through `sa-tooltip-*` Tag Helpers (breaking change from the single-element native `popover="hint"` + `interestfor` API, approved by Jerrie on 2026-12-04), and all retired native `interestfor` and CSS Anchor Positioning plumbing is removed.

Changes:

- Tag helpers & API (`src/StellarAdmin.UI/TagHelpers/Tooltip/`, `PublicAPI.Unshipped.txt`): replaced the single-element `TooltipTagHelper` and deleted `TooltipRenderingHelper.cs`, `AnchorPlacement.cs` and `TooltipAlign.CenterWithin`. Added composable Tag Helpers mirroring `@ui-sdk/web/tooltip` 1:1: `<sa-tooltip>` (`<ui-tooltip>`, with `open`, `delay`, `close-delay`, `disabled`, `toggleable`, `close-on-press`, `type`, `shortcut`, `container`), `<sa-tooltip-trigger>` (`<ui-tooltip-trigger>`, with `for`), `<sa-tooltip-content>` (`<ui-tooltip-content hidden>`, with `side` defaulting to `Top`, `align` defaulting to `Center`, `side-offset` defaulting to `8`, `align-offset`, `collision-padding`, `arrow-padding`, `anchor`, `container`), `<sa-tooltip-arrow>` (`<ui-tooltip-arrow>`) and `<sa-tooltip-shortcut>` (`<ui-tooltip-shortcut>`, with `shortcut`), plus `TooltipType` (`Label`, `Description`).
- Client & retired plumbing (`stellar-admin.js`, `js/workarounds/tooltip-trigger-type.js`, `package.json`, `package-lock.json`, `tooltip.css`, `structure.css`): imported `@ui-sdk/web/tooltip`, uninstalled `interestfor` from `package.json` / `package-lock.json`, deleted `interest-fallback.js` and `docs/DocsSamples/wwwroot/js/interestfor.min.js`, and removed `.anchored-*` and `[popover][data-anchor-side]` rules from `structure.css`. Added a documented temporary workaround in `js/workarounds/tooltip-trigger-type.js` (imported before `@ui-sdk/web/tooltip`) that prevents `ui-tooltip-trigger` in `@ui-sdk/web@0.1.0-beta.13` from unconditionally writing `type="button"` onto non-`<button>` elements (`<input>`, `<a>`, `<textarea>`, `<select>` wrappers, `<label>`) or overwriting `type="submit"` / `"reset"` on `<button>` elements, linking to `vercel-labs/ui#1079` and `vercel-labs/ui#1745` to revisit once closed. Rewrote `tooltip.css` with first-paint `display: contents` on `ui-tooltip` / `ui-tooltip-trigger`, `data-starting-style` / `data-ending-style` / `data-instant` transitions, 4-side `.sa-tooltip-arrow` positioning and `.sa-tooltip-shortcut` styling.
- Internal callers, DocsSamples, Showcase & tests (`RichTextEditorTagHelper.cs`, `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_IndexDataGrid.cshtml`, `docs/DocsSamples/Pages/Tooltip/`, `Kbd/_Tooltip.cshtml`, `Showcase/_Overlays.cshtml`, `Showcase/GalleryParts/_Actions.cshtml`, `tests/StellarAdmin.UI.Tests/TagHelpers/Tooltip/`, `tests/StellarAdmin.IntegrationTests/Resources/ResourceEditTests.cs`): migrated RichTextEditor toolbar buttons/toggles/link button and `_IndexDataGrid` row action and inline-edit icon buttons onto composable `<ui-tooltip>` / `<sa-tooltip>` parts, updated all 7 existing Tooltip samples plus `Kbd/_Tooltip.cshtml` and Showcase pages, added `_Arrow.cshtml` and `_Shortcut.cshtml`, added 14 TUnit tests across `TooltipTagHelperTests.cs`, `TooltipContentTagHelperTests.cs` and `TooltipPartsTagHelperTests.cs`, and updated `ResourceEditTests.cs`.
- Consumer skills: updated `skills/stellar-admin-ui/SKILL.md`, `references/setup.md`, `references/conventions.md`, `references/javascript.md` (adding `<sa-tooltip>`, dropping the `interestfor` polyfill notes and `## Interest invokers` section, and fixing the stale `<sel-slider>` row to `<ui-slider>`) and `tools/StellarAdmin.Cli/Skills/skills.examples.json`, and ran `skills generate` and `skills check`.
- Bundle size: `stellar-admin.js` shrank to 455,704 B minified (148,945 B gzipped), down from 457,292 B (149,414 B gzipped) after replacing `interestfor` and `interest-fallback.js` with `@ui-sdk/web/tooltip` and the workaround.

Verified:

- Client: `npm run build`, `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `DocsSamples` build, `StellarAdmin.UI.Tests` 966/966, `StellarAdmin.UI.IntegrationTests` 19/19 and `StellarAdmin.IntegrationTests` (`ResourceEditTests`) 16/16 pass. Touched C# files pass `csharpier check` (13 files).
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on DocsSamples `/Tooltip`, `/RichTextEditor`, `/Showcase/Overlays` and `/Showcase/Masonry` (41/41 assertions plus arrow, shortcut, rich-text toolbar and overlays screenshots checked by eye): zero `[interestfor]` attributes, Intro hover open and Escape close, Arrow centered within `0.11px` horizontally and `0.00px` vertically on the content edge, Shortcut formatted keys (`Ctrl+S`) and `aria-keyshortcuts`, Offset `side-offset="20"` and `"0"` gaps, all 8 controls in `_Elements.cshtml` (`button`, `a`, `input`, `textarea`, `select`, `radio`, `checkbox`, `toggle`) opening on hover and Tab focus without receiving `type="button"`, typing into `<sa-input>` inside `<sa-tooltip-trigger>` without blur, `<button type="submit">` submitting its `<form>` and cleaning up its guard on disconnect, JS API `open()` / `close()` / `toggle()`, JS Events `openchange` reasons, RichTextEditor Bold and Link tooltips plus Link popover click and `ui-toolbar` ArrowRight roving focus, and Showcase Overlays and Masonry tooltips.
- Website (`../website`): rewrote `tooltip.mdx` (`uiSdk: tooltip`, Usage tree, Built on ui-sdk, Arrow and Keyboard shortcut examples, Accessibility and full 5-part API reference) and updated `javascript.mdx` (adding `<sa-tooltip>`, updating `<sa-rich-text-editor>` and Trigger parts, removing `interestfor` polyfill and Interest invokers), exported the 9 Tooltip demos, `kbd-tooltip`, 5 Rich Text Editor demos, 3 Showcase HTML demos and 3 new hashed assets (`site.yifimvdlt6.css`, `stellar-admin.17p9n5cbgz.css`, `stellar-admin.a651u6g8hp.js`), and restored unrelated regenerated files to `HEAD`. `pnpm types:check` and `pnpm build` (client, SSR and full prerender) pass.

Not checked: touch device `toggleable` tap interaction, right-to-left layout, AdminPlayground live index grid actions in a browser, screen reader speech output, and live visual review of the built website page.

### Stage 8b: Per-component ES modules (`stellar-admin.js` retired) (2026-12-04)

Retired the monolithic `stellar-admin.js` bundle in favor of per-component ES module entries under `_content/StellarAdmin.UI/js/` backed by content-hashed shared chunks under `_content/StellarAdmin.UI/js/chunks/`, loaded automatically by each interactive Tag Helper so consumers no longer need any `<script>` tag in `_Layout.cshtml` (product repo complete on `spike/per-component-js-modules`; website repo update deferred until after merge).

Changes:

- Client build & entries (`src/StellarAdmin.UI/Client/rolldown.config.js`, `js/entries/*.js`, `js/components/tooltip.js`, `js/image.js`, deleted `js/stellar-admin.js`): switched Rolldown to one code-split build emitting 22 component entries (`wwwroot/js/[name].js`) and 30 content-hashed shared chunks (`wwwroot/js/chunks/[name]-[hash].js`) with `preserveEntrySignatures: false` and `includeDependenciesRecursively: false` (`ui-sdk-sheet`, `ui-sdk-popups` excluding `layers`, `ui-sdk-lists`, `ui-sdk-runtime` at `minShareCount: 10`), plus a `clean-js-out-dir` plugin and a `no-entry-to-entry-imports` guard so shared code never evaluates twice under fingerprinted vs unfingerprinted URLs. Updated `js/image.js` to dynamically `import("@ui-sdk/web/dialog")` only when opening a lightbox.
- Tag helpers, MSBuild & API (`src/StellarAdmin.UI/TagHelpers/ModuleScript.cs`, 24 interactive Tag Helpers, `PublicAPI.Unshipped.txt`, `StellarAdmin.UI.csproj`, `build/Client.targets`): added `ModuleScript.AppendOnce()` with per-request `HttpContext.Items` deduplication, `ResourceAssetCollection` fingerprinting (`MapStaticAssets()`) and `IFileVersionProvider` `?v=` fallback (`UseStaticFiles()`). Wired all interactive root Tag Helpers to emit their own `<script type="module">` (plain `<sa-table>` emits none; `<sa-rich-text-editor>` shares ui-sdk chunks), added XML comments to all 15 new `ViewContext` properties and removed obsolete `Requires stellar-admin.js` remarks across 34 Tag Helper files. Updated `build/Client.targets` to clear stale evaluation-time `wwwroot/js/**/*` items before re-globbing.
- Admin panel, samples & CLI (`src/StellarAdmin/Areas/StellarAdmin/Views/Shared/_Layout.cshtml`, `docs/DocsSamples/Pages/Shared/_Layout.cshtml`, `sandbox/ComponentPlayground/`, `sandbox/html/`, `tools/StellarAdmin.Cli/Docs/DemoGenerator.cs`): removed `stellar-admin.js` from layouts and demos, updated `DemoGenerator` to recursively follow and download relative `chunks/*.js` imports and fixed greedy multi-script rewriting in `DemoAssetRegex`.
- Tests & docs (`tests/StellarAdmin.UI.Tests/TagHelpers/ModuleScriptTests.cs`, `RichTextEditorTagHelperTests.cs`, `SliderTagHelperTests.ValueDisplay.cs`, `ToasterTagHelperTests.cs`, `tests/StellarAdmin.UI.IntegrationTests/Toasts/ToasterRenderingTests.cs`, `tests/StellarAdmin.IntegrationTests/Resources/RichTextEditorTests.cs`, `ResourceDeleteTests.cs`, `docs/repos/stellar-admin.md`, `skills/stellar-admin-ui/`): added 6 unit tests for `ModuleScript` deduplication, fingerprinting, `IFileVersionProvider` fallback and non-interactive `<sa-table>`, updated existing script assertions (including fixing a leftover Stage 8 tooltip assertion in `ResourceDeleteTests.cs`), and updated consumer skills and architecture docs (`skills generate` and `skills check`).
- Bundle sizes: basic static pages **0 KB** (down from 145.3 KB gz); `<sa-image>` **0.9 KB gz** before clicking lightbox; interactive `<sa-table>` **3.2 KB gz**; `<sa-sidebar>` alone **67.1 KB raw / 24.0 KB gz** (2 requests: `sidebar.js` 8.1 KB + `ui-sdk-runtime` 59.0 KB raw / 20.8 KB gz); typical Admin Index/Edit **~83 KB gz** (down from 145.3 KB gz); Admin Edit + Rich Text Editor **~217 KB gz** (down from 280.3 KB gz).

Verified:

- Client: `npm run build` (with `no-entry-to-entry-imports` guard), `npm run check` and `npm run fmt:check` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build & `dotnet pack` (0 warnings, 0 errors; packed 22 JS entries, 30 JS chunks, 3 CSS/JSON assets, zero `stellar-admin.js`), `DocsSamples` Release build, `AdminPlayground` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 972/972, `StellarAdmin.UI.IntegrationTests` 19/19 (confirming `IFileVersionProvider` `?v=` fallback under `UseStaticFiles()`), `StellarAdmin.IntegrationTests` 805/805, `StellarAdmin.Cli.Tests` 4/4, and `csharpier check` (44/44 files) pass.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium: verified `DocsSamples` isolated demos (`Button`, `Badge`, `Card`, `Table/_Intro` load 0 JS; `Table/_RowSelection` loads 9.8 KB; `Image/_Interaction` loads 2.1 KB and lazy-loads dialog on lightbox click; `Popover`, `Tooltip`, `Dialog`, `Toast`, `RichTextEditor` all initialize cleanly) and `AdminPlayground` (`/stellaradmin`, `/stellaradmin/trips` delete confirmation dialog, `/stellaradmin/guides/edit/1` ProseMirror editor) with zero 404s and zero `stellar-admin.js` requests.

Not checked: `../website` updates (`export-inline-example.mjs`, re-exported demos/chunks, and docs pages — completed in `../website` `8a12b856`), `Production` `Cache-Control: immutable` headers on a published app, and interactive HTMX remote-sheet opening inside a browser.

### Stage 9: Table (`<sel-table>` → `<ui-sa-table>`) (2026-12-04)

Converted `<sel-table>` to `<ui-sa-table>`, a `@ui-sdk/core` primitive (`name: "table-interactivity"`, `label: "table"`) keeping `data-slot="table-interactivity"`, zero Razor breaking changes, and full compatibility with existing `selectedValues`, `detailRows`, `expand()`/`collapse()`/`toggle()`/`expandAll()`/`collapseAll()`, `rowselectionchange`, `rowdetailexpand` and `rowdetailcollapse` contracts.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/web-components/ui-sa-table.js`, `ui-sa-table/{selection,row-details,editing}.js`, `rolldown.config.js`, `css/components/table.css`, deleted `sel-table.js` and `sel-table/`): backed row selection with `@ui-sdk/core`'s `createSelection` (adding Shift+click range selection while preserving native checkboxes, disabled-row preservation, `data-key` htmx swap restoration and checkbox-less `tr[data-editing]` selection); replaced manual `getAnimations()` / `Promise.allSettled` row-detail transitions with `animateIn` / `animateOut` (adding `[data-starting-style]` rule in `table.css`, timeout safety, mid-close cancellation and synchronous-completion guard) plus focus recovery to the owning toggle when a detail row closes around focus; kept column-width locking and cached display-row cancel restoration in `editing.js`; exposed `.api` (`getSelectedValues()`, `setSelectedValues()`, `selectAll()`, `clearSelection()`, `getDetailRows()`, `expand()`, `collapse()`, `toggle()`, `expandAll()`, `collapseAll()`, accepting `HTMLTableRowElement`, detail row `id` or row `data-key`) and `agent` metadata (`actions` and `items`); added lazy synchronous mount on `api` access so scripts running inside `customElements.whenDefined("ui-sa-table").then(...)` read server-rendered `selectedValues` before `createParts`'s deferred `bind` microtask. `table.js` builds to 17.6 KB raw / 5.6 KB gzipped sharing `ui-sdk-runtime` with zero entry-to-entry imports.
- Evaluated `hidden="until-found"` (`bindFindable`) on detail `<tr>` elements and kept plain `hidden`: CSS Containment excludes internal table elements (`display: table-row`) from `content-visibility: hidden`, and Chromium empirically rendered `<tr hidden="until-found">` at `20.5px` height instead of hiding it.
- Tag helpers, admin script, samples, tests & skills (`TableTagHelper.cs`, `TableElementRendering.cs`, `TableRowDetailRendering.cs`, `DataGridTagHelper.cs`, `DataGridSelectionTagHelper.cs`, `DataGridSelection.cs`, `DataGridRowDetail.cs`, `stellar-admin-panel.js`, `DocsSamples/Pages/Table/_RowSelection.cshtml`, `DocsSamples/Pages/DataGrid/_Intro.cshtml`, `TableTagHelperTests.cs`, `DataGridTagHelperTests.{Selection,RowDetails,Editing}.cs`, `ModuleScriptTests.cs`, `skills/stellar-admin-ui/references/javascript.md` and generated references): updated element tag to `ui-sa-table` and regenerated all 69 consumer skill references.

Verified:

- Client: `npm run check` (`tsc -p .`), `npm run fmt:check` and `npm run build` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 972/972, `StellarAdmin.UI.IntegrationTests` 19/19, `StellarAdmin.IntegrationTests` (`ResourceInlineRowTests`) 33/33, and `csharpier check` (12/12 touched files) pass.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on `DocsSamples` `/Table` and `/DataGrid` (22/22 assertions, zero console/runtime errors): zero `<sel-table>` elements, `data-slot="table-interactivity"` preserved, server-rendered selection and `whenDefined("ui-sa-table")` button sync, Shift+click range selection via `createSelection`, disabled checkbox preservation across `selectAll`, `data-key` htmx swap restoration across editing and display rows, row detail CSS variables, focus recovery to the toggle on collapse, `animateOut` hide and mid-close reopen cancellation, string-id `.api.expand()`, single-mode collapse, inline-editing column locking and `[data-row-cancel]` display-row restoration, plus empirical `<tr hidden="until-found">` check (`20.5px`).
- Website (`../website`): updated `content/docs/ui/javascript.mdx` and rewrote `content/docs/ui/components/table.mdx` and `content/docs/ui/components/data-grid.mdx` (`webComponent: true`, `<WebComponent>`, JavaScript API, Accessibility and full API references), regenerated all demos and includes (`table.jqns6t73rz.js`, `stellar-admin.g97vx02coa.css`, removing superseded `table.qr35a10qbf.js` and `stellar-admin.17p9n5cbgz.css`), and ran `pnpm examples:export`, `pnpm types:check` and `pnpm build` (client, SSR and full prerender) cleanly.

Not checked: live `AdminPlayground` inline-editing and row-details click-through in a browser, `@ui-sdk/web/agent` `snapshot()`/`act()` test runner against `<ui-sa-table>` (client package has no jsdom/Vitest test runner), and live visual review of the built website pages.

### Stage 10: Questionnaire (`<sel-questionnaire>` → `<ui-sa-questionnaire>`) (2026-12-05)

Converted `<sel-questionnaire>` to `<ui-sa-questionnaire>`, a `@ui-sdk/core` primitive (`name: "questionnaire"`, `label: "questionnaire"`) keeping `data-slot="questionnaire"`, native `<fieldset>` / `<input>` progressive enhancement, `data-replaces-choices` `form=""` mutual exclusion, and zero Razor breaking changes.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/web-components/ui-sa-questionnaire.js`, `rolldown.config.js`, deleted `sel-questionnaire.js`): replaced hand-rolled IME and shortcut checks with `@ui-sdk/core`'s `isComposing()` and `matchesShortcut()` (guarding empty/`+` tokens and `Space`, and preserving first-match-claims-key semantics for disabled choices); added `Home`/`End` navigation alongside the `ArrowUp`/`ArrowDown` mixed-answer bridge across radios, checkboxes and empty free-text inputs (leaving caret keys untouched when text is entered); preserved `data-replaces-choices` `form=""` mutual exclusion and form-reset syncing; exposed read-only `value`, `.api` (`getValue()`, `select()`, `clear()`, `focus()`), cancelable non-bubbling `valuechange` (reverting user choice clicks, free-text edits and form resets on `preventDefault()`), `agent: { actions, items }`, and lazy synchronous mount on `api` access. `questionnaire.js` builds to 10.14 KB raw / 3.6 KB gzipped sharing `ui-sdk-runtime` with zero entry-to-entry imports.
- Tag helpers, tests & skills (`QuestionnaireTagHelper.cs`, `tests/StellarAdmin.UI.Tests/TagHelpers/Questionnaire/QuestionnaireTagHelperTests.cs`, `skills/stellar-admin-ui/references/javascript.md` and generated references): updated element tag to `ui-sa-questionnaire`, added 2 TUnit tests for rendering and per-request script deduplication, and regenerated all 69 consumer skill references.

Verified:

- Client: `npm run check` (`tsc -p .`), `npm run fmt:check` and `npm run build` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 974/974, `StellarAdmin.UI.IntegrationTests` 19/19, and `csharpier check` (2/2 touched files) pass.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Headless Chromium on `DocsSamples` `/Questionnaire` (25/25 assertions, zero console/runtime/network errors): zero `<sel-questionnaire>` elements, all 9 `<ui-sa-questionnaire>` examples upgraded with `data-slot="questionnaire"`, synchronous initial value read via `whenDefined("ui-sa-questionnaire")`, `api.select()` / `api.clear()` / `api.focus()`, cancelable `valuechange` reverting programmatic select, user radio clicks and free-text edits, `ArrowUp`/`ArrowDown` wrapping and `Home`/`End` navigation across checkboxes, radios and empty free-text inputs (preserving caret keys when non-empty), `data-replaces-choices` `form=""` exclusion verified against `FormData` while preserving typed text visually, shortcut keys with modifier and IME guards, and multi-item shortcut isolation and scoped clearing on `_LongForm`.
- Website (`../website`): updated `content/docs/ui/javascript.mdx`, rewrote `content/docs/ui/components/questionnaire.mdx` (`webComponent: true`, `<WebComponent tag="sa-questionnaire" element="ui-sa-questionnaire" uiSdkCore />`, JavaScript API, Accessibility and full API reference), exported the 9 Questionnaire demos and `questionnaire.hnr435we2i.js` (replacing `questionnaire.mn6m79n1u1.js`), restored unrelated regenerated demos, and passed `pnpm types:check` and `pnpm build` (client, SSR and full prerender).

Not checked: real IME input method composition in a desktop browser, native `<form>` reset button click in a browser, screen reader speech output, `@ui-sdk/web/agent` `snapshot()`/`act()` runner, and live visual review of the built website page.

### Stage 11: Rich Text Editor host (`<sel-rich-text-editor>` → `<ui-sa-rich-text-editor>`) (2026-12-05)

Converted `<sel-rich-text-editor>` to `<ui-sa-rich-text-editor>`, a `@ui-sdk/core` primitive (`name: "rich-text-editor"`, `label: "rich text editor"`) keeping `data-slot="rich-text-editor"`, ProseKit for the editing surface and ProseMirror-bound widgets, existing `@ui-sdk/web` toolbar/toggles/block-menu/link-popover/tooltips, and zero Razor breaking changes. This brings `StellarAdmin.UI` to zero remaining `sel-*` custom elements.

Changes:

- Client (`src/StellarAdmin.UI/Client/js/rich-text-editor/rich-text-editor.js`): replaced `SelRichTextEditor` with `definePrimitive` + `createParts` (`<ui-sa-rich-text-editor>`), sharing `ui-sdk-runtime` in the existing code-split Rolldown build with zero entry-to-entry imports; replaced manual `navigator.platform` / `Ctrl` rewriting with `@ui-sdk/core`'s `formatShortcut()` (for `kbd[data-key]` modifier pills) and `ariaKeyshortcuts()` (for `[data-shortcut]` block menu items, alongside `<ui-tooltip shortcut="...">` for toolbar controls); exposed live read/write `value`, `.api` (`getValue()`, `setValue()`, `focus()`, `openLinkPopover()`, `pickImage()`), cancelable non-bubbling `valuechange` (reverting ProseMirror edits, programmatic writes and form resets on `preventDefault()`), `agent: { actions }`, document-level form-reset syncing, lazy synchronous mount on `api` access, and full disconnect cleanup via `AbortController` + `editor.unmount()`. `rich-text-editor.js` builds to 471.02 KB raw / 140.2 KB gzipped (`471,015 B` / `143,527 B`) while `ui-sdk-runtime` remains unchanged.
- Tag helper, tests & skills (`RichTextEditorTagHelper.cs`, `tests/StellarAdmin.UI.Tests/TagHelpers/RichTextEditor/RichTextEditorTagHelperTests.cs`, `tests/StellarAdmin.IntegrationTests/Resources/RichTextEditorTests.cs`, `skills/stellar-admin-ui/references/javascript.md` and generated references): updated element tag to `ui-sa-rich-text-editor`, emitted `shortcut` on toolbar `<ui-tooltip>` wrappers, `data-shortcut` on block menu `<ui-menu-radio-item>` elements and `data-key` on modifier `<kbd>` elements, added a TUnit test for shortcut metadata and negative `<sel-rich-text-editor>` assertion, removed the obsolete `<sel-*>` mention from `javascript.md`'s Stability section, and regenerated all 69 consumer skill references.

Verified:

- Client: `npm run check` (`tsc -p .`), `npm run fmt:check` and `npm run build` in `src/StellarAdmin.UI/Client/` pass.
- .NET: `StellarAdmin.UI` Release build (0 warnings, 0 errors), `StellarAdmin.UI.Tests` 975/975, `StellarAdmin.UI.IntegrationTests` 19/19, `StellarAdmin.IntegrationTests` (`RichTextEditorTests`) 8/8, and `csharpier check` (3/3 touched files) pass.
- Skills: `skills generate` and `skills check` (69/69 up to date) pass.
- Zero remaining `sel-*` elements verified via `rg -n "\bsel-[a-z]"` across `src/`, `docs/DocsSamples/`, `tests/`, `skills/` (only the two negative `IsNull()` regression tests match) and `../website/content/` + `../website/public/demo/ui/` (0 matches).
- Headless Chromium on `DocsSamples` `/RichTextEditor` (31/31 assertions, zero console/runtime/network errors): zero `<sel-rich-text-editor>` elements, all 5 `<ui-sa-rich-text-editor>` examples upgraded with `display: flex; flex-direction: column` and hidden `<textarea>`, synchronous initial HTML via `whenDefined("ui-sa-rich-text-editor")`, `aria-keyshortcuts` on toolbar buttons/toggles and block menu items, `formatShortcut()` on modifier `<kbd>` elements, `api.setValue()` / `el.value` setter / textarea `input` sync, cancelable non-bubbling `valuechange` reverting both `api.setValue()` and live ProseMirror typing, toolbar roving focus, Bold toggle, block-type menu, `api.openLinkPopover()` + Enter link creation, read-only & disabled guards, `api.pickImage()`, form reset syncing, and clean unmount on disconnect.
- Website (`../website`): updated `content/docs/ui/javascript.mdx`, rewrote `content/docs/ui/components/rich-text-editor.mdx` (`webComponent: true`, `<WebComponent tag="sa-rich-text-editor" element="ui-sa-rich-text-editor" uiSdkCore />`, JavaScript API, Accessibility and full API reference), exported the 5 Rich Text Editor demos and `rich-text-editor.wj49fgnoxm.js` (replacing `rich-text-editor.h14df98mxv.js`), restored unrelated GUID-only regenerated demos, and passed `pnpm types:check` and `pnpm build` (client, SSR and full prerender).

Not checked: Apple platform (`⌘`/`⇧`/`⌥`) rendering in an actual macOS/Safari browser, live image upload XHR against a server endpoint in Chromium, screen reader speech output, `@ui-sdk/web/agent` `snapshot()`/`act()` runner, and live visual review of the built website page.
