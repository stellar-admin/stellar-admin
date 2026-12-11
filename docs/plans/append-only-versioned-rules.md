# Append-only versioned rules

Status: in progress (2026-12-11) on branch `append-only-versioned-rules`. Phases 1, 2 and 3 complete.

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

### Phase 6 — Verification and pattern summary

1. Run the full solution test suite and verify the end-to-end create, edit, history, validation, cache invalidation and delete-with-reason flows in `AdminPlayground`.
2. Record the final recommended pattern (what is built-in versus custom editor/widget) and update `docs/plans/admin-panel-backlog.md` for the resolved backlog items.
