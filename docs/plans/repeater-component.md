# Repeater component (`<sa-repeater>`)

Status: completed (2026-12-11). Visual design and API settled in [sandbox/html/repeater.html](../../sandbox/html/repeater.html).

Add a composable `<sa-repeater>` form control to `StellarAdmin.UI` for editing repeating lists of structured objects (such as pricing tiers, flight legs, or contacts) without hand-written cloning/reindexing scripts or duplicated row templates. Built-in `StellarAdmin` resource-level `RepeaterEditor<TItem>` (Level 2) is intentionally deferred until `<sa-repeater>` is proven in real use (including refactoring `AdminPlayground`'s `PricingOptionsEditor`).

## Settled API and visual design

- **Tag helpers (`StellarAdmin.UI`):**
  - `<sa-repeater asp-for="Options" ...>` inheriting `FieldInputBaseTagHelper<RepeaterClassNames>` with `label`, `description`, `layout` (`RepeaterLayout`: `Table`, `Cards`, `Stacked`; inferred as `Table` when `<sa-repeater-column>` children exist and `Cards` otherwise), `item-label`, `new-item`, `item-partial` (optional `@model TItem` partial for bare `asp-for`), `sortable`, `numbered`, `duplicatable`, `min-items`, `max-items`, `add-text`, `empty-text`, `readonly`, `disabled`, and `texts` (`RepeaterTexts`).
  - `<sa-repeater-column title="..." align="Start|End" class="...">` (`ParentTag = "sa-repeater"`) for `Table` layout columns.
  - `Html.RepeaterItem<T>()` extension on `IHtmlHelper` (mirroring `Html.GridItem<T>()`).
- **Single-template execution (DataGrid pattern):**
  - Pass 1 (collecting): runs `GetChildContentAsync(useCachedResult: false)` with `RepeaterContext.Collecting = true` to collect `<sa-repeater-column>` definitions, infer `layout` if unset, and fail fast with `InvalidOperationException` on mismatched children (columns in `Cards`/`Stacked`, missing columns in `Table`, or stray non-column content in `Table`).
  - Pass 2 (rows): iterates existing items, setting `ViewData[RepeaterConsts.ItemKey]` and `ViewData.TemplateInfo.HtmlFieldPrefix = $"{name}[{i}]"`, rendering each row with gutter (handle/number), item content, and actions (duplicate/remove).
  - Pass 3 (`<template>`): renders once more with `new-item` (or `Activator.CreateInstance<TItem>()`) and `HtmlFieldPrefix = $"{name}[__index__]"` when not `readonly`.
  - Automatically emits the empty state, Add button + count, and `<input type="hidden" name="__sa_collection.{name}" value="true" />`.
- **Three layouts:**
  - `Table`: padded bordered controls in cells (A1), subtle header band, attached `--sa-color-surface-subtle` footer Add row.
  - `Cards`: separate stacked cards with subtle item header bars and a standalone outline Add button below (B1).
  - `Stacked`: single outer bordered container with horizontal dividers and an attached `--sa-color-surface-subtle` footer Add row (B2).
- **Footer consistency across collection editors:** Update `.sa-collection-editor-add` in `src/StellarAdmin.UI/Client/css/components/collection-editor.css` to use `background: var(--sa-color-surface-subtle)` so `<sa-list-editor>`, `<sa-dictionary-editor>`, and `<sa-repeater>` share the same subtle footer treatment.

## Implementation stages

1. **Model binding foundation (`EmptyCollectionModelBinderProvider`):**
   - Widen [EmptyCollectionModelBinderProvider.cs](../../src/StellarAdmin.UI/ModelBinding/EmptyCollectionModelBinderProvider.cs) to support complex collection/array element types (not only `ChoiceGroupValue.IsSupported`) when `__sa_collection.<Name>=true` posts with no item keys, so removing all rows binds an empty list/array.
   - Add TUnit tests covering complex-item empty collection binding.
2. **Client web component & CSS (`StellarAdmin.UI/Client`):**
   - Build `<ui-sa-repeater>` and its parts (`-items`, `-item`, `-handle`, `-duplicate`, `-remove`, `-add`, `-empty`, `-count`) in `Client/js/web-components/ui-sa-repeater.js` using `@ui-sdk/core` (`definePrimitive`, `bindDrag`, `createAutoScroll`, `dragThreshold`, `keepFocus`, `announce`, `prepareAnnouncements`, `createChange`) and `@ui-sdk/web` (`createParts`, `wrappedButton`), plus a Rolldown entry (`Client/js/entries/repeater.js` and `rolldown.config.js` + `ClientOutput` in `StellarAdmin.UI.csproj`).
   - Handle add from `<template>`, duplicate (copying live input/select/checkbox values and clearing validation errors), remove, pointer drag with plain-DOM ghost, keyboard reorder (`ArrowUp`/`ArrowDown` on handle, `Alt+Up`/`Alt+Down` in row), `min-items`/`max-items` constraints, `disabled`/`<fieldset disabled>`, and full reindexing (`name`, `id`, `for`, `aria-describedby`, `aria-labelledby`, and `for="id"` links on `<ui-*>` parts).
   - Extract `Client/css/components/repeater.css` from the approved prototype in `@layer sa.components` using only public foundation tokens, and update `.sa-collection-editor-add` in `collection-editor.css` to `var(--sa-color-surface-subtle)`.
   - Verify `npm run build` and `npm run check` (`tsc --checkJs`).
3. **Tag helpers (`StellarAdmin.UI/TagHelpers/Repeater/`):**
   - Implement `RepeaterTagHelper`, `RepeaterColumnTagHelper`, `RepeaterHtmlHelperExtensions` (`Html.RepeaterItem<T>()`), `RepeaterLayout` (`[GenerateDataAttributeText]`), `RepeaterColumnAlign`, `RepeaterClassNames`, `RepeaterTexts`, and internal `RepeaterContext`.
   - Register semantic icon role(s) if needed (e.g. duplicate icon) in `IconOptions` / `SemanticIconRole`.
   - Ensure table cells suppress field labels automatically while preserving inline validation errors (`aria-invalid` + error message).
4. **Tests, DocsSamples & AdminPlayground proof:**
   - Add TUnit unit tests in `tests/StellarAdmin.UI.Tests/TagHelpers/Repeater/` covering all 3 layouts, inferred layout, validation/error throwing on invalid child combinations, `min-items`/`max-items`, `readonly`/`disabled`, `new-item`, `item-partial`, and `EmptyCollectionModelBinderProvider`.
   - Add DocsSamples page (`docs/DocsSamples/Pages/Repeater/`) exercising `Table`, `Cards`, `Stacked`, sorting, duplicating, validation errors, and empty/read-only states.
   - Refactor `sandbox/AdminPlayground/Areas/StellarAdmin/Views/Shared/EditorTemplates/PricingOptionsEditor.cshtml` to use `<sa-repeater>` as a real-world end-to-end check.
   - Verify in headless Chromium across light/dark modes and theme fixtures (`Default`, `Ledger`, `Ops`, `Soft`), and run full test suites (`StellarAdmin.UI.Tests`, `StellarAdmin.UI.IntegrationTests`, `StellarAdmin.Tests`, `StellarAdmin.IntegrationTests`).

## Verification

- Client assets: `npm --prefix src/StellarAdmin.UI/Client run fmt`, `check` (`tsc -p .`), and `build` succeeded with 0 errors (`wwwroot/js/repeater.js` and `wwwroot/stellar-admin.css` emitted).
- Playground & DocsSamples builds: `dotnet build --no-restore` succeeded with 0 errors for `sandbox/ComponentPlayground`, `sandbox/AdminPlayground` (after refactoring `PricingOptionsEditor.cshtml` to `<sa-repeater>`), and `docs/DocsSamples` (with `Pages/Repeater/` samples and `DocsStatic` registration).
- Visual verification: inspected `/Repeater/Index` in headless Chromium across `Default` (light and dark), `Ledger` (light), `Ops` (dark), and `Soft` (light).
- Automated tests (all passed with 0 failures):
  - `StellarAdmin.UI.Tests`: 1,070 passed (including 21 new repeater tag helper / `Html.RepeaterItem<T>()` tests and 4 complex-item `EmptyCollectionModelBinderProvider` tests).
  - `StellarAdmin.UI.IntegrationTests`: 22 passed.
  - `StellarAdmin.Tests`: 451 passed.
  - `StellarAdmin.IntegrationTests`: 836 passed.
