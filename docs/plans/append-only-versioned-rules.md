# Append-only versioned rules

Status: done (2026-12-11) on branch `append-only-versioned-rules`. Phases 1, 2, 3, 5 and 6 complete; Phase 4 deferred to [custom-resource-actions.md](custom-resource-actions.md).

Prove out a real-world append-only versioned entity scenario in `AdminPlayground` (`PricingRule` with `PricingOption` JSON rows) and fill the generic StellarAdmin gaps it exposes. The goal is not an append-only-specific feature, but a clean set of general-purpose capabilities that also cover soft-delete, multi-tenant filtering, audit trails and custom delete workflows without forcing applications onto a custom data source.

## Scenario

An application manages rules that are never edited or deleted in place. Every change writes a new row with a fresh primary key (`Id`) and `DateChanged` while keeping a stable `RuleId` across versions.

- **Entity (`PricingRule`):** `Id` (PK, new per version), `RuleId` (stable identity), `Name`, `Carriers` (space-separated sorted uppercase codes), `Active`, `Options` (JSON array of flat `PricingOption` objects: `Pieces`, `Weight`, `Amount`, `Currency`, optional `Name`), `IsArchive`, `IsDeleted`, `UserName`, `DateChanged`, `Notes`.
- **Create:** Insert one row with `RuleId = Id`, stamped `UserName` and `DateChanged`.
- **Edit:** Archive the current row (`IsArchive = true`) and insert a new row with a new `Id`, the same `RuleId`, the edited values, a fresh `Notes` entry (never prefilled from the previous version), and stamped `UserName` and `DateChanged`.
- **Delete:** Archive the current row and insert a copy with `IsDeleted = true`, a new `Id`, and a required reason in `Notes`. Never remove a row.
- **Index:** Hide archived and deleted rows by default, offer `Active`, `Inactive` and `All` scopes that all share the same base filter, support case-insensitive multi-word AND search on `Name`, and page at the database.
- **Edit and View pages:** Show the version history for the `RuleId` (time, user, notes).
- **Validation and cache:** Run an existing `IResourceValidator<PricingRule>` with field-level errors, and clear a cache tag on every write including delete.

## Current state in StellarAdmin

- **Works today:** `HasConversion` handles `Carriers` as `string[]` and free-text code normalisation. `IResourceValidator<T>` handles field-level validation. `OnCreating` stamps `RuleId`, `UserName` and `DateChanged`. `AllowEdit<TModel, THandler>` supports custom edit logic with automatic validator execution, and `EditPost` always redirects to `Index` so a changing key does not break the full edit page. Record widgets (`RecordWidgetContext<TModel>`) on `AllowEdit` and `AllowView` render the version history panel cleanly. `SaveChangesInterceptor` handles cache invalidation on EF writes.
- **Gaps exposed:**
  - `EfCoreResourceDataSource` has no resource-level base filter, so `!IsArchive && !IsDeleted` must be duplicated across scopes and `Reference(r => r.Where(...))` and `FindEntityByKeyAsync` still serves archived or deleted IDs on direct URLs.
  - There is no `AllowDelete<THandler>()` and no EF `OnDeleting` / `OnDeleted` events. `EfCoreResourceDataSource.DeleteAsync` unconditionally removes the row.
  - `ResourceDeleteOptions` only configures confirmation text and labels, with no way to collect a required reason input in the delete dialog.
  - `EditRowPost` reloads using the original `id` rather than `result.Key ?? id`.
  - `EfCoreResourceDataSource.SaveAsync` skips `ValidateAsync` when `OnUpdating` calls `Handled()`, and validates `context.Entity` rather than a replacement entity.
  - `ConvertedFieldBinder` binds complex/collection types via MVC's `IModelBinderFactory` but `ValidateBoundField` only checks attributes on the entity's raw property, not `ObjectValidator` on the converted items.
  - Built-in collection editors (`ListEditor`, `DictionaryEditor`) are scalar-only, so a JSON array of objects uses a custom editor with `HasConversion<List<PricingOption>>`.

## Phases

### Phase 1 — Baseline `PricingRule` sample in `AdminPlayground`

Recreate the scenario in `sandbox/AdminPlayground` using what works today so we have a live end-to-end harness.

1. Add `PricingRule` and `PricingOption` under `sandbox/AdminPlayground/Data/` and configure `ApplicationDbContext` (entity config, migration generation, and database update + seed data treated as separate explicit steps).
2. Seed rules with multi-version history, including archived and deleted rows, so scopes, search, paging and the history widget are immediately testable.
3. Register `PricingRule` under `sandbox/AdminPlayground/Resources/PricingRules/` with `AddEfCoreResource<PricingRule>`:
   - `Active`, `Inactive` and `All` scopes (temporarily duplicating `!r.IsArchive && !r.IsDeleted`), multi-word case-insensitive search on `Name`, and DB paging.
   - `Carriers` with `HasConversion<string[]>` and `UseSelectEditor`, plus a free-text code normalisation example via `HasConversion`.
   - `Options` with `HasConversion<List<PricingOption>>` and a custom repeating-row `PricingOptionsEditor`.
   - `IResourceValidator<PricingRule>` with field-level errors.
   - `OnCreating` stamping `Id`, `RuleId = Id`, `UserName` and `DateChanged`.
   - `AllowEdit<EditPricingRuleModel, EditPricingRuleHandler>` (or `OnLoaded` clearing `Notes`) for append-only edit with automatic validation.
   - `PricingRuleHistoryWidget` (`RecordWidgetContext`) in `WidgetPlacement.Aside` on both `AllowEdit` and `AllowView`.
   - A `SaveChangesInterceptor` recording cache tag invalidations on create, edit and delete.

### Phase 2 — Resource-level query events (`EfCoreResourceBuilder<TEntity>.Events(...)` / `UseEvents<TEvents>()`) — completed

Add resource-level query interception using the same `Events` / `UseEvents<TEvents>()` pattern as create and edit forms so applications can apply base `Where` filters, `Include` navigations, `IgnoreQueryFilters`, `AsSplitQuery`, or DI-backed tenant filters consistently.

1. Added `EfCoreQueryKind` (`List`, `Read`, `Write`, `Reference`), `EfCoreQueryContext<TEntity>` (`Db`, `Query`, `Kind`, `Services`), `EfCoreResourceEvents<TEntity>` (`OnQuerying` / `QueryingAsync`), and `Events(...)` / `UseEvents<TEvents>()` on `EfCoreResourceBuilder<TEntity>`.
2. Applied `OnQuerying` in `EfCoreResourceDataSource` (`NarrowAsync` for index, scopes, search, counts and custom data layouts; `FindEntityByKeyAsync` for view, edit, update and delete), `EfCoreRowDetailLoader`, and `EfCoreResourceReference` / `EfCoreLookupItems` (pickable reference choices inherit the query event while already-selected values remain displayable).
3. Added `ResourceQueryEventsTests` (6 tests; full `StellarAdmin.EntityFrameworkCore.IntegrationTests` suite passes: 217/217).
4. Wired `resource.Events(events => events.OnQuerying = ...)` into `PricingRuleResourceRegistration` in `AdminPlayground`, removed the duplicated `!IsArchive && !IsDeleted` predicate from scopes, and verified archived/deleted rows return 404 on direct `/view/{id}` and `/edit/{id}` URLs.

### Phase 3 — Generic Delete hooks (`AllowDelete<THandler>()` and EF `OnDeleting` / `OnDeleted`) — completed

Bring Delete to parity with Create and Edit.

1. Added `AllowDelete<THandler>()` and `AllowDelete<THandler>(Action<ResourceDeleteBuilder<TResource>>)` on `ResourceBuilderBase<TResource, TBuilder>`, unsealed `ResourceDeleteBuilder<TResource>` with a protected copy constructor, and wired `ResourceOptions<TResource>.DeleteHandler` into `ResourceHandlerCheck` and `ResourceController.Delete`.
2. Added `EfCoreDeleteContext<TEntity>`, `EfCoreDeletingContext<TEntity>` (`Entry`, `Fail`, `Handled`), `EfCoreDeleteEvents<TEntity>` (`OnDeleting` / `DeletingAsync`, `OnDeleted` / `DeletedAsync`), `EfCoreResourceDeleteBuilder<TEntity>` (`Events(...)`, `UseEvents<TEvents>()`), and `AllowDelete` overloads on `EfCoreResourceBuilder<TEntity>`, running inside the same execution-strategy transaction pattern as Create and Update.
3. Added integration tests in `ResourceDeleteTests` (19/19 passed) and `ResourceDeleteEventsTests` (5 tests; full `StellarAdmin.EntityFrameworkCore.IntegrationTests` suite passed: 222/222).
4. Wired `AllowDelete` on `PricingRule` in `AdminPlayground` to archive the current row and insert an `IsDeleted = true` tombstone row inside `OnDeleting`.

### Phase 4 — Delete confirmation input (required reason / `Notes`) — deferred to custom actions

Deferred in favour of [custom-resource-actions.md](custom-resource-actions.md). Collecting validated user input in a dialog (such as a required delete or archive reason) belongs on a general-purpose custom resource actions feature rather than bolting form models onto `AllowDelete`. Until custom actions are built, `PricingRule`'s `AllowDelete` handler records a fixed tombstone note.

### Phase 5 — Polish and edge cases

1. **Done:** Honor `result.Key ?? id` in `ResourceController.EditRowPost` so inline edits (`KeepInPlace` and `ReloadGrid`) cope when an update replaces the record key (verified with 2 new tests in `ResourceInlineRowTests`: 36/36 passed).
2. **Done:** Run `IObjectModelValidator` on converted complex/collection values in `ConvertedFieldBinder` so data annotations (`[Required]`, `[Range]`, etc.) on items like `PricingOption` populate indexed `ModelState` errors automatically and preserve posted items on re-render (verified with 2 new tests in `FieldConversionTests`: 12/12 passed, and updated `PricingOptionsEditor.cshtml` to render per-cell errors).
3. **Done:** Added `EfCoreSaveContext<TEntity, TModel>.ReplaceWith(TEntity replacement)` so `OnUpdating` can archive `context.Entity`, add a replacement row and let StellarAdmin validate the replacement, pass it to `OnUpdated` and return its key (verified with 4 new tests in `ResourceFormEventsTests`), and refactored `PricingRule` in `AdminPlayground` to use standard EF `AllowEdit` with `OnLoaded` and `OnUpdating` — removing `EditPricingRuleModel`, `EditPricingRuleHandler`, `EditPricingRuleValidator` and the duplicated edit field setup.

### Phase 6 — Verification and pattern summary — completed

1. Ran the full solution test suites sequentially with `--no-restore`: `StellarAdmin.Tests` (451/451), `StellarAdmin.IntegrationTests` (836/836), `StellarAdmin.EntityFrameworkCore.IntegrationTests` (226/226), `StellarAdmin.UI.Tests` (1044/1044), `StellarAdmin.UI.IntegrationTests` (22/22), `StellarAdmin.Generators.Tests` (3/3) and `StellarAdmin.Cli.Tests` (4/4) — **2,586 passed, 0 failed, 0 skipped** — and built `sandbox/AdminPlayground` with 0 warnings and 0 errors.
2. Recorded the final recommended pattern below and updated [admin-panel-backlog.md](admin-panel-backlog.md) for the resolved backlog items.

## Recommended pattern for append-only versioned entities

Applications managing append-only versioned entities can stay on `AddEfCoreResource<TEntity>` without writing a custom data source:

- **Base visibility filter (built-in):** Use `resource.Events(events => events.OnQuerying = ...)` (or `UseEvents<TEvents>()`) to apply `!r.IsArchive && !r.IsDeleted` once across index lists, scopes, search, counts, direct `/view/{id}` and `/edit/{id}` lookups, row details and references.
- **Create (built-in):** Use `AllowCreate` with `OnCreating` to stamp `Id`, `RuleId = Id`, `UserName`, `DateChanged` and normalized fields.
- **Edit with replacement row (built-in):** Use standard EF `AllowEdit` with `OnLoaded` (to clear per-version fields such as `Notes`) and `OnUpdating` to build the new version, revert the tracked entity via `context.Entry.CurrentValues.SetValues(context.Entry.OriginalValues)`, set `IsArchive = true`, call `context.Db.Add(next)` and call `context.ReplaceWith(next)`. StellarAdmin validates `next`, runs both the archive update and insert in one transaction with concurrency checks intact, passes `next` to `OnUpdated` and returns `next`'s key so redirects and inline row edits follow the new key.
- **Delete as tombstone (built-in):** Use `AllowDelete` with `OnDeleting` to archive the current row, insert the `IsDeleted = true` tombstone row, save and call `context.Handled()`. Collecting a required delete reason in a dialog is deferred to [custom-resource-actions.md](custom-resource-actions.md).
- **Multi-word search and DB paging (built-in):** Use `EnableSearch(...)` with an EF-translatable expression predicate and `EnableScopes(...)`.
- **Code lists and free-text normalization (built-in):** Use `HasConversion(...)` with `UseSelectEditor(...)` or `UseTextareaEditor()`.
- **JSON list of flat objects (built-in conversion + custom editor):** Pair `HasConversion<List<TOption>>(...)` with a small custom editor template (`EditorTemplates/PricingOptionsEditor.cshtml`). `ConvertedFieldBinder` runs `IObjectModelValidator` on converted complex/collection values and preserves posted rows on validation failure. Custom collection editors should emit `<input type="hidden" name="__sa_collection.{prefix}" value="true" />` so deleting all rows binds an empty list, and prefer `ModelState[key].AttemptedValue` so cleared numeric inputs stay blank on re-render.
- **Version history panel (built-in widget slot + custom handler/partial):** Attach a `RecordWidgetContext` widget in `WidgetPlacement.Aside` on both `AllowView` and `AllowEdit` that queries `Db` directly by `RuleId` (bypassing the resource's `OnQuerying` filter).
- **Validation and cache invalidation (built-in):** Register `IResourceValidator<TEntity>` (checking `context.Operation` for edit-only rules such as required `Notes`) and invalidate cache tags in an EF Core `SaveChangesInterceptor`.
