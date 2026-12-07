# Admin Panel SelectEditor

Status: complete (2026-12-07). All five stages and the clear-button positioning refinement are complete and verified.

Add `SelectEditor` (`UseSelectEditor()`) to `StellarAdmin` as a rich, custom select alternative to `NativeSelectEditor` (`UseNativeSelectEditor()`), backed by the `<sa-select>` (`@ui-sdk/web/select`) component added in [ui-sdk-native-components](archive/ui-sdk-native-components.md). `NativeSelectEditor` remains the zero-JavaScript default for non-flags enums and `bool?`.

## Context and future direction

`SelectEditor` derives from `ChoiceEditor` and inherits all `UseItems(...)` overloads (fixed lists, `SelectListItem`, `IChoiceItemsProvider`, async loaders, form-aware loaders, and EF Core `UseItems<TEntity>`), `UseResource<T>()`, EF Core foreign-key and many-to-many auto-inference (`FormFieldOptions.InferResource`), `ChoiceEditorHandler`, `FieldLabels`, and `EditorCheck`.

In a later phase (out of scope here), Jerrie plans to evaluate replacing `LookupSheetEditor` and `MultiLookupSheetEditor` with `SelectEditor`. The v1 API is shaped so future server-side lookup features (`UseItems(LookupItems)`, `UseSource<TSource>(...)`, `EnableCreate()`, `SelectSearchOptions.MinimumSearchLength` / `PageSize`, `ShowMedia`, and a dedicated `SelectEditorHandler` via `IFieldEditor<THandler>`) will be purely additive with no breaking changes.

## Decisions (2026-12-07)

- **Default editor**: Keep `NativeSelectEditor` as the inferred default for non-flags enums and `bool?` in `EditorTemplateFinder.cs`. `UseSelectEditor()` is opt-in.
- **Single and multiple selection**: Automatically enable `multiple` when bound to a collection property (matching `ToggleGroupEditor` and `<sa-select>`), so one editor covers single values and collections (including EF Core many-to-many navigations).
- **Empty choice, placeholder, and clearing**: Do not inject a synthetic `"Not set"` option row into the popup list. Show `Placeholder` (falling back to `EmptyChoiceText`) in the trigger when unset, and drive `<sa-select-clear>` from `EmptyChoice`:
  - `EmptyChoice.Auto` (default): show `<sa-select-clear>` on optional single-value fields and on multi-select collection fields. Required unset fields show the placeholder without needing a fake option.
  - `EmptyChoice.Include`: always show `<sa-select-clear>`.
  - `EmptyChoice.Omit`: never show `<sa-select-clear>` (covering both single and multi-select, like `LookupFieldOptions.AllowClear = false`).
- **Clear button positioning**: Keep `<ui-select-clear>` as a sibling of `<ui-select-trigger>` in the DOM (valid HTML without nested buttons), and position `.sa-button.sa-select-clear` visually inside the trigger's trailing edge just before the chevron as a compact ghost icon button (`24px` default, `20px` small). Showing or hiding the clear button never resizes the trigger or shifts an open popover.
- **Search opt-in (`EnableSearch`)**: Expose `EnableSearch()` and `EnableSearch(Action<SelectSearchOptions>)` on `SelectEditor` rather than flat search properties, following [options-builders.md](../conventions/options-builders.md). `SelectSearchOptions` holds `Placeholder`, `EmptyText`, and `Filter` (`SelectFilter`, default `SelectFilter.Contains`), leaving clean room for future `MinimumSearchLength` and `PageSize` without crowding `SelectEditor`.
- **Rich items**: Always display `ChoiceItem.Media` (`Icon`, `Avatar`, `Image`, `Code`) inside `<sa-select-item-icon>` and in the single-select trigger via `<sa-select-value-icon>`, `ChoiceItem.Description` below `ChoiceItem.Title` inside each option, and `ChoiceGroup` groupings at the position of each group's first choice (propagating `ChoiceGroup.Disabled` to its items). Set `label="@choice.Title"` on `<sa-select-item>` so the trigger and typeahead use the clean title rather than media or description text.
- **Multi-select & presentation settings**: Expose `ShowSelectAll` (`bool`, default `false`), `SelectAllText` (`string?`, default `"Select all"`), `MaxLabels` (`int?`, validated `>= 1` via `ResourceProblemSink.ReportInvalidNumber`), `Presentation` (`SelectPresentation`, default `SelectPresentation.Popover`), and `ClassNames` (`SelectEditorClassNames : ChoiceEditorClassNames`, adding `Trigger`, `Popover`, and `Item`).

## Public API surface

- `StellarAdmin.Resources.Builders.ResourceFieldBuilder<TResource>`:
  - `UseSelectEditor()`
  - `UseSelectEditor(Action<SelectEditor<TResource>> configure)`
- `StellarAdmin.Resources.Editors`:
  - `SelectEditor : ChoiceEditor` (`TemplateName => "Editors/Select"`, `Placeholder`, `ShowSelectAll`, `SelectAllText`, `MaxLabels`, `Presentation`, `ClassNames`, `EnableSearch()`, `EnableSearch(Action<SelectSearchOptions>)`)
  - `SelectEditor<TModel> : SelectEditor` (`UseItems(Func<TModel, IServiceProvider, CancellationToken, Task<IReadOnlyList<ChoiceItem>>>)`, `UseResource<TResource>(Action<ResourceItemsBuilder<TModel, TResource>>)`)
  - `SelectSearchOptions` (`Placeholder`, `EmptyText`, `Filter`)
  - `SelectEditorClassNames : ChoiceEditorClassNames` (`Trigger`, `Popover`, `Item`)

## Implementation plan

### Stage 1 — Verify single-select clearing, keyboard propagation, and media cloning

- Probe `@ui-sdk/web/select` in headless Chromium to check:
  - What `FormData` contains when a single `<ui-select name="...">` is cleared (`value = null`). If `setFormValue(null)` omits the key from `FormData`, add single-value empty-submission support in `StellarAdmin.UI` (with unit and integration tests) so Edit forms (`TryUpdateModelAsync`) reliably clear optional fields to `null` instead of keeping the prior value.
  - Whether `Escape` in an open popup and `Enter` in `.sa-select-input` propagate or call `preventDefault()` inside inline grid rows (`tr[data-editing]`).
  - How `<ui-select-item-icon>` clones `ItemMedia.Icon`, `Avatar`, `Image`, and `Code` into `<ui-select-value-icon>` in the trigger.

### Stage 2 — `SelectEditor` C# API, grouping, and Razor templates (`StellarAdmin`)

- Add `SelectEditor.cs` (`SelectEditor` and `SelectEditor<TModel>`), `SelectSearchOptions.cs`, and `SelectEditorClassNames.cs` under `src/StellarAdmin/Resources/Editors/`.
- Add `UseSelectEditor()` overloads to `src/StellarAdmin/Resources/Builders/ResourceFieldBuilder.cs`.
- Add `EditorClassNamesMapper.ForSelect(SelectEditor)` in `src/StellarAdmin/Areas/StellarAdmin/EditorClassNamesMapper.cs`.
- Add internal `ChoiceGrouping` helper under `src/StellarAdmin/Areas/StellarAdmin/` to group `ChoiceItem` sequences by `ChoiceGroup` at the first choice's position while preserving `Media`, `Description`, and disabled flags.
- Add `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/EditorTemplates/Editors/Select.cshtml` and `src/StellarAdmin/Areas/StellarAdmin/Views/Shared/EditorTemplates/Compact/Editors/Select.cshtml` (handling single, multiple, groups, disabled groups, media, descriptions, searchable, clearable, select-all, `MaxLabels`, `Presentation`, waiting state with disabled trigger and hidden clear input / collection marker, read-only, disabled, and validation attributes).
- Update diagnostic suggestions in `src/StellarAdmin/Resources/Options/EditorCheck.cs` and `src/StellarAdmin/Resources/Editors/BooleanProperty.cs` to include `SelectEditor`.
- Update `src/StellarAdmin/PublicAPI.Unshipped.txt` (and `src/StellarAdmin.UI/PublicAPI.Unshipped.txt` if Stage 1 changes any UI public API).

### Stage 3 — Admin Panel client JS and CSS (`src/StellarAdmin/Client/`)

- Update `src/StellarAdmin/Client/js/stellar-admin-panel.js`:
  - Add `[data-slot='select-trigger']:not([disabled], [hidden] *)` to first-field focus (L289), `focusRow` (L320), and `AdminCreateSheet.connectedCallback` (L1067).
  - Guard inline row `keydown` (L441–L472) so plain `Enter` inside `.sa-select-input` is excluded from the row-save input selector (belt-and-suspenders alongside `@ui-sdk/web/select`'s `preventDefault()`).
  - In `htmx:config:request` (L605–L615), strip cleared single `<ui-select>` (`value === null`) entries from inline row request bodies (`hx-include="closest tr"` coerces JS `null` to `"null"` on custom elements without a `<form>`), letting `__sa_select.{name}` clear the field to `null`.
  - Update `postedValues` (L1364–L1387) to spread `Array.isArray(input.value)` for multi-select dependent-field parents.
  - Update `displayedValue` (L1421–L1468) with a `ui-select` branch reading selected `ui-select-item[data-selected]` `label` attributes (falling back to `<ui-select-item-text>`) so dependent lookup filter subtitles exclude descriptions.
  - Extend the capture-phase `valuechange` listener (L1587–L1607) to match `ui-segmented-control, ui-select`.
- Update `src/StellarAdmin/Client/css/client.css`:
  - Add `[data-slot="select"]` to the refreshing dependent-field skeleton rule (L1412–L1422).
  - Style `.sa-select` width in admin form fields (overriding `select.css`'s `width: fit-content`) and `.sa-select.sa-cell-editor` in inline grid cells.
  - Style `.sa-select-item-content` and `.sa-select-item-description` emitted by `Select.cshtml` (stacking title and muted description cleanly while keeping leading media and selection indicator aligned) plus `ItemMedia` (`Icon`, `Avatar`, `Image`, `Code`) alignment/sizing inside `.sa-select-item-icon` and `.sa-select-value-icon`.
- Rebuild and verify client assets (`npm run build` and `npm run fmt:check` in `src/StellarAdmin/Client/`).

### Stage 4 — AdminPlayground gallery, tests, and browser verification

- Add a `SelectEditor` gallery in `sandbox/AdminPlayground/Resources/FieldEditors/` covering single, optional/clearable, groups and disabled groups, all four `ItemMedia` kinds, descriptions, searchable (`EnableSearch`), multiple with `ShowSelectAll` and `MaxLabels`, `Presentation`, read-only and disabled, and `ClassNames`.
- Add TUnit unit tests in `tests/StellarAdmin.Tests/` (`SelectEditor`, `SelectSearchOptions`, `ChoiceGrouping`, `EditorClassNamesMapper`, `EditorCheck`).
- Add integration tests in `tests/StellarAdmin.IntegrationTests/` and `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/` (`ChoiceEditorTests`, `FieldStateTests`, `DependentFieldTests`, inline grid editing tests, Edit-form single-select clearing test, and EF Core `UseResource` / FK / many-to-many tests).
- Run Release builds, full test suites, CSharpier, and headless Chromium verification against AdminPlayground (light and dark screenshots inspected, interactive selection, search, clear + form submit, dependent-field refresh, and inline row keyboard behavior).

### Stage 5 — Consumer skills and website docs

- Update `skills/stellar-admin/` (`SKILL.md`, `references/editors.md`, `references/relationships.md`) and run `skills check`.
- Update `../website/content/docs/admin/` (`choice-editors.mdx`, `editors.mdx`, `foreign-keys.mdx`, `dependent-fields.mdx`, `data-layouts/tables/inline-editing.mdx`) following `.agents/skills/write-website-docs/SKILL.md`.
- Verify `oxlint`, `pnpm types:check`, and `pnpm build` in `../website`.

## Progress

- **Stage 1 complete (2026-12-07)**:
  - Headless Chromium probes of `@ui-sdk/web/select` confirmed:
    - Clearing a single `<ui-select name="...">` sets `value = null` and omits the key from `FormData`.
    - All four `ItemMedia` kinds (`Icon`, `Avatar` initials and `<ui-avatar>` image, `Image`, `Code`) clone cleanly from `<ui-select-item-icon>` into `<ui-select-value-icon>`, `<ui-avatar>` finishes loading in the trigger, clearing empties and hides `<ui-select-value-icon>`, and `label` controls `<ui-select-value>` without pulling in description text.
    - `Enter` inside `.sa-select-input` (both with matches and with zero matches) and `Escape` while the popup is open (searchable and non-searchable) call `preventDefault()` before bubbling to `tr[data-editing]`; `Escape` when closed leaves `defaultPrevented = false`.
    - `valuechange` does not bubble (`bubbles: false`) and fires before `target.value` updates (`detail.value` has the next value), matching `ui-segmented-control`'s capture-phase + `queueMicrotask` pattern.
    - Outside a `<form>`, htmx 4.0.0's `hx-include="closest tr"` reads `el.value` directly on custom elements: multi-select (`[]`) omits entries cleanly, while a cleared single `<ui-select>` (`null`) posts the literal string `"null"` — added to Stage 3's `htmx:config:request` handling.
  - Implemented single-value empty-submission support in `StellarAdmin.UI`: added internal `SelectEmptyValueProviderFactory` (`__sa_select.` prefix), registered it in `AddStellarAdminUI()`, emitted the marker inside `<ui-select>` (moving multi-select's `__sa_checkbox_group.` marker inside `<ui-select>` as well so `<sa-field>` keeps a single control child), and stopped empty `ModelState` raw values from writing `default-value=""` when no item matches `""`.
  - Verified: `dotnet test tests/StellarAdmin.UI.Tests` (1040/1040 passed), `dotnet test tests/StellarAdmin.UI.IntegrationTests` (22/22 passed), and Chromium verification of `<input type="hidden">` inside `<ui-select>` with `FormData` and `hx-include`.
- **Stage 2 complete (2026-12-07)**:
  - Added `SelectEditor` / `SelectEditor<TModel>`, `SelectSearchOptions`, and `SelectEditorClassNames` under `src/StellarAdmin/Resources/Editors/`, plus `ChoiceEditor.PrependsEmptyChoice` (`false` for `SelectEditor`) and `ResourceFieldBuilder<TResource>.UseSelectEditor()` overloads.
  - Added internal `ChoiceGrouping` helper, `EditorClassNamesMapper.ForSelect(SelectEditor)`, and Razor templates `Editors/Select.cshtml` and `Compact/Editors/Select.cshtml` (handling single, multiple, groups/disabled groups, all `ItemMedia` kinds, descriptions alongside text-only `<sa-select-item-text>`, search input/empty state, select-all, `MaxLabels`, `Presentation`, clear button via `IsClearable`, waiting state with disabled select + hidden clear input/collection marker, read-only, and disabled).
  - Updated nullable Boolean diagnostic hints in `EditorCheck.cs` and `BooleanProperty.cs` and recorded all new public symbols in `src/StellarAdmin/PublicAPI.Unshipped.txt`.
  - Verified: `dotnet build src/StellarAdmin/StellarAdmin.csproj -c Release` (0 errors, 0 new warnings, PublicAPI analyzer clean), `dotnet build src/StellarAdmin.EntityFrameworkCore/StellarAdmin.EntityFrameworkCore.csproj -c Release` (0 warnings, 0 errors), and `dotnet test tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj` (404/404 passed).
- **Stage 3 complete (2026-12-07)**:
  - Updated `src/StellarAdmin/Client/js/stellar-admin-panel.js`: added `[data-slot='select-trigger']:not([disabled], [hidden] *)` and excluded `[hidden] *` (avoiding hidden `.sa-select-input` inside disabled searchable selects) on form, inline-row, and create-sheet focus selectors; excluded `.sa-select-input` from plain-`Enter` submit matchers in both form and inline-row `keydown` handlers; stripped `value === null` entries for cleared single `ui-select:not([multiple])[name]` controls in `htmx:config:request` so `__sa_select.{name}` clears inline rows to `null`; added `Array.isArray(input.value)` handling in `postedValues` and a `ui-select` branch in `displayedValue` reading selected `ui-select-item[data-selected]` `label` attributes. Left the capture-phase `valuechange` listener on `ui-segmented-control` only after Chromium probing confirmed `@ui-sdk/web/select` already emits bubbling `change` after updating `value` on single select, clear, multi toggle, and select-all (avoiding duplicate dependent refreshes).
  - Updated `src/StellarAdmin/Client/css/client.css`: added `.sa-select.sa-cell-editor { display: flex; }` (overriding `.sa-cell-editor { display: block; }` so trigger and clear button stay side by side), styled `.sa-select-item-content`, `.sa-select-item-description` (with highlight contrast), and top-aligned `.sa-select-item-icon` beside descriptions, and added `[data-slot="select"]` to the refreshing dependent-field skeleton rule. Vertical admin form fields already stretch `.sa-select` to `width: 100%` via `structure.css`.
  - Rebuilt `src/StellarAdmin/wwwroot/stellar-admin-panel.{css,js}` (`npm run build` in `src/StellarAdmin/Client/`), confirmed `oxfmt --check js/stellar-admin-panel.js` passes, and verified in headless Chromium against the built assets: focus skipping disabled searchable selects, flex cell-editor layout, refreshing skeleton styles, inline-row populated and cleared single/multi/waiting saves (no `Status=null`), and 1-to-1 dependent refreshes (7/7) across single select, single clear, multi toggle, select-all on/off, and multi clear.
- **Stage 4 complete (2026-12-07)**:
  - Allowed `SelectEditor` on EF Core many-to-many navigations in `src/StellarAdmin.EntityFrameworkCore/StellarAdminBuilderExtensions.cs` (adding `SelectEditor` alongside `CheckboxGroupEditor`, `ToggleGroupEditor`, and `MultiLookupSheetEditor` and updating the diagnostic fix hint).
  - Added `sandbox/AdminPlayground/Resources/FieldEditors/SelectEditorGallery.cs` and registered it in `FieldEditorGalleryRegistration.cs` (slug `"select-editor"`, order `22`) covering inferred enum/nullable-bool choices, placeholder/clear/search options, grouped items with disabled groups/items, all four `ItemMedia` kinds + descriptions, multi-select (`ShowSelectAll`, `SelectAllText`, `MaxLabels`), dependent single & multi `SelectEditor` fields, `Presentation`, read-only/disabled states, and `ClassNames`.
  - Added unit tests in `tests/StellarAdmin.Tests/` (`ChoiceGroupingTests`, `EditorClassNamesMapperTests`, `SelectEditorTests`, and `EditorCheckTests` extensions) and HTTP/EF Core integration tests in `tests/StellarAdmin.IntegrationTests/` (`ChoiceEditorTests`, `FieldStateTests`, `DependentFieldTests`, `ResourceInlineRowTests`) and `tests/StellarAdmin.EntityFrameworkCore.IntegrationTests/` (`ResourceReferenceTests`, `ResourceManyToManyTests`).
  - Formatted all touched C# files with `dotnet csharpier format`, verified `dotnet build StellarAdmin.slnx -c Release` (0 errors, 0 new warnings), and ran `dotnet test --solution StellarAdmin.slnx --no-build --configuration Release --minimum-expected-tests 1`: 7/8 test projects passed completely (2,519/2,520 tests passed; the single failure was pre-existing `row-details-handler` in `StellarAdmin.ScenarioTesting.Tests` expecting 1 `[data-slot='sidebar']` element instead of 2 after the prior Sidebar migration).
  - Verified AdminPlayground's `/stellaradmin/select-editor/edit/1` in headless Chromium (0 console errors, 0 page errors) and inspected light and dark mode screenshots: rich items (icons, photo + initials avatars, images, codes, stacked descriptions), search filtering + match highlighting without losing descriptions, multi-select with `ShowSelectAll` and `MaxLabels = 2`, live dependent-field refresh and waiting state on clear, and Edit-form single-select clearing preserved across rejected submission with validation error styling.
  - Committed Stages 1–4 as `a7d6f47`.
- **Clear button positioning refinement complete (2026-12-07, `b93de6c`)**:
  - Updated `src/StellarAdmin.UI/Client/css/components/select.css`, `SelectTagHelper.cs`, `SelectClearTagHelper.cs`, `src/StellarAdmin/Client/css/client.css`, and `SelectTagHelperTests.cs` to overlay `.sa-select-clear` inside the trigger's trailing edge before the chevron as a compact ghost icon button (`IconExtraSmall` with `data-size`), reclaiming label space via `:has(> ui-select-clear:not([hidden]) > .sa-select-clear:not([hidden]))` without changing trigger or popover width.
  - Verified: `dotnet csharpier check` (clean), `npm --prefix src/StellarAdmin.UI/Client run build:css`, Release build of `AdminPlayground`, `StellarAdmin.UI.Tests` Select tests (20/20 passed), and headless Chromium inspection on `/stellaradmin/select-editor/edit/1` (light and dark screenshots, 0 console/page errors, `0px` trigger/popover movement across `ShowSelectAll` toggles).
- **Stage 5 complete (2026-12-07)**:
  - Updated consumer skills in `skills/stellar-admin/` (`SKILL.md`, `references/editors.md`, `references/relationships.md`, `references/inline-editing.md`).
  - Updated public website docs in `../website/content/docs/admin/` (`choice-editors.mdx`, `editors.mdx`, `foreign-keys.mdx`, `many-to-many.mdx`, `dependent-fields.mdx`, `data-layouts/tables/inline-editing.mdx`).
  - Verified consumer skills: `npm run check --prefix build/skill-validation` (4 skills, 100 Markdown files passed), `npm test --prefix build/skill-validation` (8/8 passed), and `dotnet run --project tools/StellarAdmin.Cli -- skills check` (70 references up to date).
  - Verified website (`../website`): `pnpm lint` (`oxlint` 0 warnings, 0 errors; `oxfmt --check` reported 3 pre-existing untouched files: `.vscode/settings.json`, `src/routes/docs/$.tsx`, `src/styles/app.css`), `pnpm types:check` (passed), and `pnpm build` (passed, prerendered `/docs/admin/choice-editors#configuring-the-custom-select-editor`).
