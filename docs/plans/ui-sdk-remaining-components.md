# Remaining web components on ui-sdk

Status: proposed (2026-12-03). Follow-up to the closed [ui-sdk trial](archive/ui-sdk-trial.md), which migrated Menu, Menubar, Command, Slider, Tabs, Dialog, Alert Dialog, Sheet, Toast, Input OTP, Collapsible and Carousel. This plan tracks the eight `sel-*` custom web components still in `StellarAdmin.UI`, recommends a migration path for each, and records progress stage by stage.

## Open decision

Confirm the target end state before starting stage 1. The recommended approach is a **pragmatic split**: migrate or hybridize every component where ui-sdk replaces hand-rolled UI mechanics or fixes accessibility and RTL gaps, and keep `sel-table` and `sel-questionnaire` custom where ui-sdk adds friction without behavioral benefit. The alternative is **zero `sel-*` elements**, rebuilding even the domain-specific elements on `@ui-sdk/core` `definePrimitive` and `createParts` for uniform controllers and agent-readiness.

## Prerequisite

Run `npm ci` in `src/StellarAdmin.UI/Client/` so the installed `node_modules/@ui-sdk/web` and `node_modules/@ui-sdk/core` (`0.1.0-beta.13`) match the lockfile after the `ui-sdk-rework` merge. Verify exact tags, attributes, events and behaviors against `node_modules/@ui-sdk/web/custom-elements.json` and the package `docs/` before starting each stage.

## Progress tracker

| Stage | Component | Source | Approach | Status |
|---|---|---|---|---|
| 1 | Message Scroller | `sel-message-scroller.js` | Replace with `@ui-sdk/web/scroll-area` (`stick-to-end`) | Pending |
| 2 | Icon Picker | `sel-icon-picker.js` | Hybrid: `@ui-sdk/web/popover` + `@ui-sdk/core` `createRovingFocus` | Pending |
| 3 | Image Upload | `sel-image-upload.js` | Hybrid: `@ui-sdk/web/file-input` + custom XHR upload and staging layer | Pending |
| 4 | Sidebar | `sel-sidebar.js` | Rebuild as a small `@ui-sdk/core` primitive for mobile modal drawer a11y | Pending |
| 5 | Collection Editor | `sel-collection-editor.js` | Spike `@ui-sdk/core` `createReorder` and `announce`, keep MVC and validation logic | Pending |
| 6 | Rich Text Editor | `rich-text-editor/rich-text-editor.js` | Keep ProseKit, adopt `@ui-sdk/web/toolbar` (and optionally `ui-popover` for link editing) | Pending |
| — | Table | `sel-table.js` + `sel-table/*.js` | Keep custom (`createGridFocus`/`createSelection` only when adding grid keyboard navigation) | Keep custom |
| — | Questionnaire | `sel-questionnaire.js` | Keep custom (progressive enhancement over native form controls) | Keep custom |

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

## Out of scope / keep custom

- **Table (`sel-table.js`, `editing.js`, `row-details.js`, `selection.js`)**: HTML `<table>` and `<tbody>` forbid custom elements around `<tr>`, and the component relies on zero-wrapper progressive enhancement, `MutationObserver` key-memory across htmx swaps, `colspan`/column-width locking and bubbling `rowdetailexpand` events for `hx-trigger`. Revisit `@ui-sdk/core` (`createGridFocus`, `createRovingFocus`, `createSelection`) only when implementing [grid-keyboard-navigation](grid-keyboard-navigation.md).
- **Questionnaire (`sel-questionnaire.js`)**: 384 lines of progressive enhancement over native radios, checkboxes and text inputs (single-key shortcuts, unified arrow navigation and `form=""` toggling for `data-replaces-choices`). Keep custom unless full `@ui-sdk/core` agent-readiness becomes an explicit requirement.
- **Admin panel custom elements (`src/StellarAdmin/Client/js/stellar-admin-panel.js`)**: `admin-remote-sheet`, `admin-create-sheet`, `admin-lookup-picker`, `admin-lookup-created`, `admin-lookup-sheet-editor`, `admin-multi-lookup-sheet-editor` and `admin-dependent-field` are admin-panel and htmx orchestration layered on top of `ui-dialog` and `ui-command`. Keep custom.
- **Adjacent non-`sel-*` client code**: `interest-fallback.js` (185 LOC for `interestfor` tooltips) and `image.js`'s hover preview (native `popover="manual"`) are outside this plan. Consider them separately only if `<sa-tooltip>`, `<sa-popover>` or `<sa-accordion>` ever move off native HTML APIs.

## Checklist per completed stage

Follow the same pass discipline used in the trial:

1. Check the exact `0.1.0-beta.13` API in `node_modules/@ui-sdk/web/custom-elements.json` and package docs, and agree any breaking Razor/JS API changes with Jerrie before editing.
2. Update tag helpers, client JS, component CSS and `PublicAPI.Unshipped.txt` (where public C# types or attributes change).
3. Update `StellarAdmin.UI.Tests`, `StellarAdmin.IntegrationTests` (where applicable), DocsSamples and any admin panel callers.
4. Run `npm run build`, `npm run check`, `npm run fmt:check`, `dotnet test` and browser verification on DocsSamples (and AdminPlayground where used).
5. Regenerate consumer skills (`skills generate` / `skills check`) and update the corresponding website docs and demos in `../website`.
6. Record decisions, bundle size impact, verification results and anything not checked in the Progress log below.

## Progress log

Not started yet.
