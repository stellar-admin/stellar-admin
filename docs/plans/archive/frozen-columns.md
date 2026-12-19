# Frozen columns in data grids and admin panel tables

Status: completed (2026-12-19).

Prototype: [sandbox/html/frozen-columns.html](../../../sandbox/html/frozen-columns.html).

## Motivation

Admin panel resource tables often have many columns, pushing the row actions column off the right edge of the viewport so users must scroll horizontally to view, edit, or delete a record. Freezing the actions column at the end keeps row actions reachable at all times, and freezing identifying columns at the start (such as a reference or title) keeps row context visible while scanning wide tables.

## Settled decisions

- **Layer boundary:** The CSS and JS mechanics live at the `sa-table` / `ui-sa-table` level in `StellarAdmin.UI`, while the public TagHelper API starts at `sa-data-grid`. Raw `sa-table-head` and `sa-table-cell` do not expose `freeze` attributes.
- **Column positioning (auto-grouping):** Top-level columns and top-level column groups declare `Freeze = DataGridColumnFreeze.Start` or `End`. At render time, `DataGridTagHelper` stably partitions top-level items into `Start` → `None` → `End`, preserving declared relative order within each bucket. This makes non-contiguous gaps impossible without changing column order when start columns are declared first and end columns last.
- **Column groups:** Freezing a top-level column group freezes its group header and all child columns. Freezing an individual column or nested sub-group inside a column group is disallowed (`InvalidOperationException` in `sa-data-grid`, startup `ResourceProblemSink` configuration problem in `StellarAdmin` that ignores the inner `Freeze`).
- **Auxiliary columns:** `sa-data-grid-selection` and a start-positioned `sa-data-grid-row-detail` toggle automatically freeze at `Start` whenever any data column is frozen at `Start`. An end-positioned `sa-data-grid-row-detail` toggle automatically freezes at `End` whenever any data column is frozen at `End`.
- **Visual treatments (`DataGridFrozenEmphasis`):**
  - `Tinted` **(default, prototype T3):** Frozen body cells take `--sa-color-surface-subtle` and a `1px` `--sa-color-line` boundary hairline whenever the table overflows horizontally (`data-overflows`). A `12px` cast shadow fades in on each boundary only while columns are tucked beneath that edge (`data-scrolled-start` / `data-scrolled-end`) and disappears when scrolled to the edge.
  - `Line` **(opt-in, prototype B):** Frozen body cells keep `--sa-color-surface`. Both the `1px` boundary hairline (`--sa-color-line` in body, `--sa-color-line-control` in header) and the `12px` cast shadow appear only while columns are tucked beneath that edge.
- **Global default:** `StellarAdminUIBuilder.ConfigureDataGrids(...)` configures `StellarAdminDataGridOptions.FrozenEmphasis` (default `DataGridFrozenEmphasis.Tinted`), mirroring `ConfigureForms(...)`. Both standalone `<sa-data-grid>`s and Admin Panel resource tables inherit this default unless overridden per grid or per table.
- **Admin panel row actions default:** `ResourceRowActionsOptions.Freeze` defaults to `true`, so the actions column freezes at `End` out of the box when a resource table overflows and stays visually plain when the table fits. Applications opt out via `table.RowActions(actions => actions.Freeze = false)`.

## Public API summary

### `StellarAdmin.UI`

- `public enum DataGridColumnFreeze { None, Start, End }` (with `[GenerateDataAttributeText]`)
- `public enum DataGridFrozenEmphasis { Tinted, Line }` (with `[GenerateDataAttributeText]`)
- `public sealed class StellarAdminDataGridOptions` with `public DataGridFrozenEmphasis FrozenEmphasis { get; set; } = DataGridFrozenEmphasis.Tinted;`
- `public sealed class StellarAdminDataGridBuilder` with `public DataGridFrozenEmphasis FrozenEmphasis { get; set; }`
- `StellarAdminUIBuilder.ConfigureDataGrids(Action<StellarAdminDataGridBuilder> configure)`
- `<sa-data-grid frozen-emphasis="DataGridFrozenEmphasis?">` (null uses `StellarAdminDataGridOptions.FrozenEmphasis`)
- `<sa-data-grid-column freeze="DataGridColumnFreeze?">` (default `None`)
- `<sa-data-grid-column-group freeze="DataGridColumnFreeze?">` (default `None`, top-level groups only)

### `StellarAdmin` (Admin Panel)

- `DataGridColumnOptions.Freeze` (`DataGridColumnFreeze`, default `None`) and `ResourceTableColumnBuilder<TItem>.Freeze` (setter-only property)
- `DataGridColumnGroupOptions.Freeze` (`DataGridColumnFreeze`, default `None`) and `ResourceTableColumnGroupBuilder<TItem>.Freeze` (setter-only property)
- `ResourceRowActionsOptions.Freeze` (`bool`, default `true`) and `ResourceRowActionsBuilder.Freeze` (setter-only property)
- `ResourceTableDataLayoutOptions.FrozenEmphasis` (`DataGridFrozenEmphasis?`, default `null` to inherit `StellarAdminDataGridOptions.FrozenEmphasis`) and `ResourceTableDataLayoutBuilderBase<TResource, TBuilder>.FrozenEmphasis` (setter-only property)

## Technical design

### CSS (`src/StellarAdmin.UI/Client/css/components/table.css`)

- `.sa-table[data-has-frozen]` switches to `border-collapse: separate; border-spacing: 0;` because browsers scroll collapsed cell borders away from sticky cells. Row dividers move from `tr` onto `tr > :is(.sa-table-cell, .sa-table-row-detail-cell)`, header bottom borders move onto the bottom-most header cells (`data-header-bottom`), and expanded row-detail border suppression (`tr:has(+ .sa-table-row-detail[data-state="open"])`) targets the cells directly.
- Frozen cells (`[data-freeze="start"]` / `[data-freeze="end"]`) use `position: sticky`, `inset-inline-start` / `inset-inline-end` bound to `--_sa-freeze-offset`, `background-clip: padding-box`, and `z-index: 2` (`z-index: 3` on header cells).
- Opaque backgrounds match every row state so scrolling content never bleeds through:
  - Header: `--sa-color-surface-sunken`
  - Default body cell: `--sa-color-surface` (or `--sa-color-surface-subtle` when `Tinted` + `data-overflows`)
  - Hover: `color-mix(in oklab, var(--sa-color-surface-sunken) 50%, var(--sa-color-surface))` (and over `--sa-color-surface-subtle` when tinted)
  - Selected (`[data-state="selected"]`): `--sa-color-selected`
  - Editing (`[data-editing]`) and expanded band (`[data-emphasis="band"]`): `--sa-color-surface-subtle`
- The innermost frozen cell on each side carries `data-freeze-edge="start"` or `data-freeze-edge="end"`, hosting the `1px` inset hairline (`box-shadow`) and the `12px` `::after` cast gradient shadow.
- When `data-freeze-disabled` is set on `.sa-table-container` (narrow viewport guard), sticky positioning and edge cues turn off cleanly.

### JS (`src/StellarAdmin.UI/Client/js/web-components/ui-sa-table/frozen-columns.js`)

- Mounted by `ui-sa-table.js` whenever the host has `data-frozen-columns`.
- Uses `ResizeObserver` on `.sa-table-container` to measure column widths from the first data row (or leaf header cells when the table is empty) and writes cumulative `--_sa-freeze-offset` values on every frozen `th` and `td`, accounting for `colspan`/`rowspan` in multi-row headers.
- Uses `MutationObserver` on `tbody` to re-apply offsets to rows swapped in via htmx (inline edit/create, row refreshes).
- Updates `data-overflows`, `data-scrolled-start`, and `data-scrolled-end` on scroll and resize using exact subpixel `getBoundingClientRect()` deltas between the table and `.sa-table-container` (avoiding integer `scrollWidth - clientWidth` rounding glitches on fractional DPI and zoom, and supporting RTL automatically).
- Narrow-viewport guard: if total frozen width exceeds 60% of `container.clientWidth`, sets `data-freeze-disabled` on `.sa-table-container` so small screens keep a usable scroll area.

### `DataGridTagHelper` (`src/StellarAdmin.UI`)

- Injects `IOptions<StellarAdminDataGridOptions>` to resolve `FrozenEmphasis ?? _dataGridOptions.FrozenEmphasis`.
- During collection, validates that no column or nested group inside a column group sets `Freeze != None`.
- Builds a stable render order of columns partitioned by effective top-level `Freeze` (`Start` → `None` → `End`) and uses that same order for header rendering, row rendering (`RowsOnly` included), and cell alignment.
- When any column is frozen, wraps the table in `<ui-sa-table data-frozen-columns>` (adding `table.js`), emits `data-has-frozen` on `<table>`, `data-frozen-emphasis="tinted|line"` on the grid/table container, `data-freeze="start|end"` on frozen cells, `data-freeze-edge="start|end"` on the innermost frozen cell of each side, and `data-header-bottom` on bottom-row header cells.

### Admin Panel (`src/StellarAdmin`)

- `ResourceIndexCheck` validates that no column or nested group inside a column group sets `Freeze != None`, reporting a `ResourceProblemSink` configuration problem and ignoring the inner `Freeze`.
- `_IndexDataGrid.cshtml` passes `frozen-emphasis="@Model.FrozenEmphasis"` on `<sa-data-grid>`, `freeze="@child.Freeze"` on top-level `<sa-data-grid-column-group>`, `freeze="@column.Freeze"` on top-level `<sa-data-grid-column>`, and `freeze="@(Model.FreezeRowActions ? DataGridColumnFreeze.End : DataGridColumnFreeze.None)"` on the actions column.

## Implementation stages

1. **Client engine (`StellarAdmin.UI`):** Done. Added frozen column CSS rules to `table.css`, implemented `ui-sa-table/frozen-columns.js`, wired it into `ui-sa-table.js` and `TableElementRendering.cs`, and rebuilt UI assets.
2. **DataGrid & options (`StellarAdmin.UI`):** Done. Added `DataGridColumnFreeze`, `DataGridFrozenEmphasis`, `StellarAdminDataGridOptions`, `StellarAdminDataGridBuilder`, and `StellarAdminUIBuilder.ConfigureDataGrids`, updated `DataGridTagHelper`, `DataGridColumnTagHelper`, and `DataGridColumnGroupTagHelper`, updated `PublicAPI.Unshipped.txt`, and added TUnit tests in `DataGridTagHelperTests.FrozenColumns.cs`.
3. **Admin panel integration (`StellarAdmin`):** Done. Added `Freeze` / `FrozenEmphasis` options and builders (including handler-backed table builders), wired `ResourceIndexCheck` (`NestedFrozenColumn`) diagnostics, `IResourceIndexPageViewModel`, `ResourceController.Index.cs`, and `_IndexDataGrid.cshtml`, updated `PublicAPI.Unshipped.txt`, and added TUnit tests in `ResourceFrozenColumnsTests.cs`.
4. **Samples, docs & verification:** Done. Added DocsSamples demos (`_FrozenColumns.cshtml` and `_FrozenColumnsLine.cshtml`), exported demos to `../website`, updated UI and Admin Panel docs pages (`data-grid.mdx`, `tables/index.mdx`, `tables/columns.mdx`), updated `skills.examples.json`, regenerated `skills/stellar-admin-ui`, updated handwritten consumer skill references (`skills/stellar-admin-ui/references/setup.md`, `skills/stellar-admin/references/columns.md`, `skills/stellar-admin/references/customization.md`), and verified all builds, tests, skill checks, and website prerender.

## Verification

Completed on 2026-12-19:

- `npm --prefix src/StellarAdmin.UI/Client run build`, `run check`, and `run fmt:check`: passed.
- `dotnet build src/StellarAdmin.UI/StellarAdmin.UI.csproj --no-restore`: passed (0 errors, PublicAPI analyzers clean).
- `dotnet build src/StellarAdmin/StellarAdmin.csproj --no-restore`: passed (0 errors, PublicAPI analyzers clean).
- `dotnet build docs/DocsSamples/DocsSamples.csproj --no-restore`: passed (0 errors).
- `dotnet test tests/StellarAdmin.UI.Tests/StellarAdmin.UI.Tests.csproj --no-restore`: passed (1,104/1,104 tests).
- `dotnet test tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj --no-restore`: passed (495/495 tests).
- `dotnet run --no-build --project tools/StellarAdmin.Cli -- docs generate demos`: exported demos and assets to `../website` (including `data-grid-frozen-columns` and `data-grid-frozen-columns-line`).
- `dotnet run --no-build --project tools/StellarAdmin.Cli -- skills generate` and `skills check`: 72 references up to date.
- `build/skill-validation/`: `npm test` (18/18 passed), `npm run check` (4 source skills, 105 files), `npm run check:export` (4 published skills, 105 files).
- Website (`../website`): `oxlint` (0 warnings, 0 errors), `oxfmt --check` (passed), `fumadocs-mdx` + `tsc --noEmit` (passed), `vite build` (client, SSR, and prerender passed).
