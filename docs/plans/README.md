# Product and cross-repo plans

This index lists the live plans: proposed, open, deferred or in progress. Completed, superseded and closed plans live in [archive/](archive/) (older component plans in [oss/archive/](oss/archive/)), and each plan's status line records where it stands. Maintained architecture and execution guidance live in `docs/repos/` and `docs/development.md`.

## Live plans

- [admin-panel-backlog](admin-panel-backlog.md) (backlog): admin panel features comparable frameworks offer and StellarAdmin lacks; an item becomes a plan when picked up.
- [widgets](widgets.md) (in progress): widgets on the home page and resource pages; phases 1 to 3 implemented, open questions on index placement and reloading.
- [predefined-widgets](predefined-widgets.md) (proposed): ready-made widgets on the widget mechanism, stats first.
- [index-page-refreshing](index-page-refreshing.md) (open): selective htmx refreshes on the index page, so scopes and search stop flashing the page.
- [index-layouts](index-layouts.md) (approved, stage 5 implemented): switchable index layouts, first additional tables and custom partials (including a different data shape); board, map and others later.
- [cards-layout](cards-layout.md) (in progress): a built-in Cards layout for index pages, composed from image, title, description, badge, stats, fields and actions.
- [index-data-layouts](index-data-layouts.md) (in progress): one `Index()` builder with page settings and `Add*` data layouts, the `DataLayout` renames, and the index docs reorganised around them.
- [row-detail-expand-when](row-detail-expand-when.md) (deferred): per-row expand rules for row details, until an application needs them.
- [configured-row-details](configured-row-details.md) (proposed): row-detail panels configured from display fields instead of hand-written partials.
- [display-defaults](display-defaults.md) (proposed): app-level default displays, and display handlers in index columns.
- [grid-keyboard-navigation](grid-keyboard-navigation.md) (proposed): keyboard navigation and shortcuts in the index grid.
- [app-header-breadcrumb](app-header-breadcrumb.md) (proposed): a breadcrumb in the app header in place of the brand title.
- [unsaved-changes](unsaved-changes.md) (proposed): an unsaved changes indicator beside a form's Save button.
- [page-subtitles](page-subtitles.md) (done): a record summary under the title of the view and edit pages; implemented and documented.
- [template-folders](template-folders.md) (done): move the compact display and editor templates into `Compact/` subfolders of `DisplayTemplates/` and `EditorTemplates/`, replacing `GridDisplayTemplates/` and `GridEditorTemplates/`.
- [efcore-model-validation](efcore-model-validation.md) (proposed): form validation from the EF model's rules, not only attributes.
- [global-labels-rework](global-labels-rework.md) (proposed): global labels covering all the admin panel's text, and the docs page to match.
- [overridable-partials](overridable-partials.md) (proposed): a catalogue of overridable partial views, more of them, and better docs.
- [tailwind-admin-panel](tailwind-admin-panel.md) (proposed): an example and docs for Tailwind in custom pages and editors.
- [quick-start-project](quick-start-project.md) (proposed): a downloadable starter project for the admin panel quick start.
- [crud-screen-tag-helpers](crud-screen-tag-helpers.md) (proposed): screen-composition tag helpers for record pages, form actions and details.
- [homepage-component-embeds](homepage-component-embeds.md) (proposed): live StellarAdmin components on the website homepage.
- [ui-sdk-remaining-components](ui-sdk-remaining-components.md) (in progress): migration plan and progress tracker for the remaining `sel-*` web components plus Popover and Tooltip on ui-sdk. Stages 1 to 8 are done, and stages 9 to 11 (Table, Questionnaire and the Rich Text Editor host) are planned.
- [select-editor](select-editor.md) (approved): admin panel `SelectEditor` (`UseSelectEditor()`) built on `<sa-select>` as a rich alternative to `NativeSelectEditor`, with an API shaped for future replacement of the lookup sheet editors.
- [field-value-conversion-and-validation](field-value-conversion-and-validation.md) (proposed): field value conversion (`ConvertWith`), string-path `Fail` overload, wrapped-entity validation fix, and library-agnostic async `IResourceValidator<T>` integration, driven by a before/after reproducing scenario.
- [append-only-versioned-rules](append-only-versioned-rules.md) (done): prove out an append-only versioned `PricingRule` scenario in `AdminPlayground` and fill the generic gaps it exposes (resource-level query events, `AllowDelete<THandler>` and EF delete events, `ReplaceWith` entity replacement, and converted collection validation).
- [repeater-component](repeater-component.md) (completed): composable `<sa-repeater>` form control in `StellarAdmin.UI` with `Table`, `Cards`, and `Stacked` layouts, single-template `Html.RepeaterItem<T>()` rendering, drag/keyboard reorder, duplicate, and complex-collection empty binding.
- [v1-readiness-review](v1-readiness-review.md) (open): pre-v1.0 codebase review covering public API lock-in, bugs and performance traps, packaging and release readiness, and internal simplifications.
- [performance-and-simplification](performance-and-simplification.md) (open): four-track performance and internal simplification audit across UI/client assets, core admin panel, EF Core, and MCP, designed for case-by-case triage across sessions.
- [admin-mcp](admin-mcp.md) (in progress): positioning StellarAdmin as an Admin MCP server (`StellarAdmin.Mcp`). Tier 1 read/write tools, staged approvals, `<sa-diff>`, shared resource model slices, OAuth 2.1 tests, release packaging, docs, and skills are complete; Tier 2 insights, Tier 3 domain actions, approvals hardening, and pair-aware diffs remain.
- [mcp-efcore-split](mcp-efcore-split.md) (done): extract the Entity Framework Core MCP resource integration from `StellarAdmin.Mcp` into a separate `StellarAdmin.Mcp.EntityFrameworkCore` package, clearing the way for EF Core approval storage and EF-free MCP hosting.
- [mcp-non-efcore-resources](mcp-non-efcore-resources.md) (approved): add full Tier 1 MCP parity (reads, opt-in writes, staged approvals) for non-EF Core `AddResource<T>` resources in `StellarAdmin.Mcp`, add transport-neutral `Filters` to `ResourceListRequest`, promote `IMcpResourceAdapter` to public, and add `AdminPlayground` samples, tests, and docs.

## Maintaining these records

Update the relevant plan and its status line when work resumes. Record the current scope, actual source paths, remaining decisions and checks performed; keep historical results separate. When a plan is completed, superseded or closed, move it to `archive/`, remove its line here and update incoming links. Do not treat proposals or past session permissions as authorization to implement, commit or publish.
