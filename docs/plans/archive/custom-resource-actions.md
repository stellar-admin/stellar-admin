# Custom resource actions

Status: done (2026-12-13) on branch `custom-resource-actions`. All 5 phases completed and verified.

Allow applications to register custom actions on a resource that act on a single record or on the resource as a whole, without being limited to the built-in view, edit and delete operations.

## Motivation

- Replaces ad-hoc workarounds for operations like "archive with reason" or "delete with required notes" (such as Phase 4 of the append-only `PricingRule` tombstone workflow in [append-only-versioned-rules.md](../append-only-versioned-rules.md)) instead of bolting form inputs onto `AllowDelete`.
- Addresses the custom row and page actions item in [admin-panel-backlog.md](../admin-panel-backlog.md).
- Establishes a shared action pipeline (confirmation, modal forms, validation, authorization, toasts and redirects) that future batch actions on selected grid rows can plug into directly.

## Settled design decisions

- **Three-way split inside `resource.Actions(...)`:** Register actions with `AddAction` (resource-level action), `AddRecordAction` (single record), and later `AddBatchAction` (selected grid rows, deferred to a follow-up). Separate methods give each kind its own builder, compile-time handler constraints and clean IntelliSense while sharing one underlying options, modal, validation and result pipeline.
- **Handler classes only in v1:** Consumers implement `IResourceActionHandler` or `IRecordActionHandler` and register them by type (`TryAddScoped<THandler>()`), matching `AllowCreate`, `AllowEdit`, `AllowDelete` and `Widgets`. Inline delegate overloads remain a possible later addition.
- **Key-only record handlers:** `IRecordActionHandler` receives `string Key` rather than an auto-loaded `TResource`, matching `IResourceDeleteHandler<TResource>`. This avoids EF Core detached or double-tracked entity issues and works for custom data sources without a view/edit loader.
- **Centered modal dialog for form inputs in v1:** Form-input actions render inside a centered `<sa-dialog>` loaded via htmx. Slide-over sheet presentation (`<admin-remote-sheet>`) is deferred until a consumer needs it.
- **Configurable inline vs overflow placement:** Consumers control whether an action is directly visible or tucked behind an overflow menu via `Display = ResourceActionDisplay.Auto | Inline | Overflow`, with `Auto` placing actions in an overflow `...` menu on Index table rows and as visible buttons in page headers.
- **Per-action authorization in v1:** Every action builder exposes `RequireAuthorization(...)` matching `ResourceBuilderBase.RequireAuthorization(...)`, enforced both when rendering triggers and when handling `GET`/`POST` requests.

## Public API design

### Registration on `ResourceBuilderBase<TResource, TBuilder>`

Add a single collection scope on `ResourceBuilderBase<TResource, TBuilder>` following [options-builders.md](../../conventions/options-builders.md):

```csharp
resource.Actions(actions =>
{
    // 1. Record action — immediate, pinned directly in the table row
    actions.AddRecordAction<DuplicateRuleHandler>("duplicate", action =>
    {
        action.Label = "Duplicate";
        action.Icon = "copy";
        action.Display = ResourceActionDisplay.Inline;
    });

    // 2. Record action — confirmation dialog with per-record visibility
    actions.AddRecordAction<DeactivateRuleHandler>("deactivate", action =>
    {
        action.Label = "Deactivate";
        action.Icon = "ban";
        action.Destructive = true;
        action.VisibleWhen(rule => rule.Active);
        action.RequireAuthorization("PricingEditors");
        action.Confirm(confirm =>
        {
            confirm.Title = "Deactivate rule";
            confirm.Message = "This rule will stop applying to new shipments.";
            confirm.ConfirmLabel = "Deactivate";
        });
    });

    // 3. Record action — modal form input (e.g. PricingRule archive/delete with required reason)
    actions.AddRecordAction<ArchivePricingRuleInput, ArchivePricingRuleHandler>("archive", action =>
    {
        action.Label = "Archive";
        action.Icon = "archive";
        action.Destructive = true;
        action.Display = ResourceActionDisplay.Overflow;
        action.Placement = RecordActionPlacement.Index | RecordActionPlacement.View | RecordActionPlacement.Edit;
        action.Form(form =>
        {
            form.Title = "Archive pricing rule";
            form.Description = "Provide a reason for archiving this rule.";
            form.SubmitLabel = "Archive";
            form.Fields(fields =>
            {
                fields.Add(m => m.Notes).UseTextareaEditor();
            });
        });
    });

    // 4. Resource action — index header by default (configurable Placement)
    actions.AddAction<ClearPricingCacheHandler>("clear-cache", action =>
    {
        action.Label = "Clear cache";
        action.Icon = "refresh-cw";
        action.Placement = ResourceActionPlacement.Index;
        action.Confirm(confirm => confirm.Message = "Clear all cached pricing rules?");
    });
});
```

### Builders and options

- **`ResourceActionsBuilder<TResource>`**
  - `AddAction<THandler>(string name)` and `AddAction<THandler>(string name, Action<ResourceActionBuilder> configure)` where `THandler : class, IResourceActionHandler`.
  - `AddAction<TInput, THandler>(string name)` and `AddAction<TInput, THandler>(string name, Action<ResourceActionBuilder<TInput>> configure)` where `THandler : class, IResourceActionHandler<TInput>`.
  - `AddRecordAction<THandler>(string name)` and `AddRecordAction<THandler>(string name, Action<RecordActionBuilder<TResource>> configure)` where `THandler : class, IRecordActionHandler<TResource>`.
  - `AddRecordAction<TInput, THandler>(string name)` and `AddRecordAction<TInput, THandler>(string name, Action<RecordActionBuilder<TResource, TInput>> configure)` where `THandler : class, IRecordActionHandler<TResource, TInput>`.
- **Shared action builder members (`ResourceActionBuilderBase<TBuilder>`):**
  - `string Label` (defaults to humanized `name`).
  - `string? Icon` (Lucide/registered icon name).
  - `bool Destructive` (default `false`, styles button/menu item and confirmation/submit button destructively).
  - `ResourceActionDisplay Display` (default `ResourceActionDisplay.Auto`).
  - `Confirm(Action<ActionConfirmationBuilder> configure)` (and `Confirm()` for sensible defaults based on `Label`).
  - `RequireAuthorization(...)` overloads matching `ResourceBuilderBase` (authenticated user, policy, policy builder, `IAuthorizeData[]`, `string[]` policy names).
- **Resource action builder members (`ResourceActionBuilder`):**
  - `ResourceActionPlacement Placement` (flags enum: `Index`, `Create`, `View`, `Edit`, default `ResourceActionPlacement.Index`).
- **Record action builder members (`RecordActionBuilder<TResource>`):**
  - `RecordActionPlacement Placement` (flags enum: `Index`, `View`, `Edit`, default `Index | View | Edit`).
  - `VisibleWhen(Func<TResource, bool> predicate)` to show and permit the action only for matching records.
- **Form-input builder members (`ResourceActionBuilder<TInput>` and `RecordActionBuilder<TResource, TInput>`):**
  - `Form(Action<ActionFormBuilder<TInput>> configure)` with `Title` (defaults to action `Label`), `Description`, `SubmitLabel` (defaults to action `Label`), `CancelLabel` (defaults to `"Cancel"`), and `Fields(Action<ResourceFormFieldsBuilder<TInput>> configure)` reusing StellarAdmin's existing form field, editor, conversion and validation pipeline.
  - `Confirm(...)` is not exposed on `<TInput, THandler>` builders because the modal form itself is the confirmation step.
- **Display enum (`ResourceActionDisplay`):**
  - `Auto` (default): overflow `...` menu on Index table rows (and Cards menu), directly visible button in Index, Create, View and Edit page headers.
  - `Inline`: directly visible button everywhere it appears (icon button with tooltip on Index table rows, button in page headers).
  - `Overflow`: always placed inside an overflow `...` menu on both Index table rows and page headers.
- **Internal options model:** A shared `ResourceActionOptions` base class (holding `Name`, `Kind`, `Label`, `Icon`, `Destructive`, `Display`, `AuthorizationMetadata`, `Confirmation`, `Form`, `Source`) with `StandaloneActionOptions` (or `ResourceLevelActionOptions`) and `RecordActionOptions` subclasses (leaving a clean slot for `BatchActionOptions` later).

### Handler contracts and `ResourceActionResult`

```csharp
public sealed class RecordActionContext
{
    public required string Key { get; init; }
    public required ClaimsPrincipal User { get; init; }
    public required IServiceProvider Services { get; init; }
}

public sealed class RecordActionContext<TInput>
{
    public required string Key { get; init; }
    public required TInput Input { get; init; }
    public required ClaimsPrincipal User { get; init; }
    public required IServiceProvider Services { get; init; }
}

public sealed class ResourceActionContext
{
    public required ClaimsPrincipal User { get; init; }
    public required IServiceProvider Services { get; init; }
}

public sealed class ResourceActionContext<TInput>
{
    public required TInput Input { get; init; }
    public required ClaimsPrincipal User { get; init; }
    public required IServiceProvider Services { get; init; }
}

public interface IResourceActionHandler
{
    Task<ResourceActionResult> ExecuteAsync(ResourceActionContext context, CancellationToken cancellationToken = default);
}

public interface IResourceActionHandler<TInput>
{
    Task<ResourceActionResult> ExecuteAsync(ResourceActionContext<TInput> context, CancellationToken cancellationToken = default);
}

public interface IRecordActionHandler<TResource>
{
    Task<ResourceActionResult> ExecuteAsync(RecordActionContext context, CancellationToken cancellationToken = default);
}

public interface IRecordActionHandler<TResource, TInput>
{
    Task<ResourceActionResult> ExecuteAsync(RecordActionContext<TInput> context, CancellationToken cancellationToken = default);
}
```

- **Optional form pre-population:** An optional `IRecordActionFormInitializer<TResource, TInput>` (and `IResourceActionFormInitializer<TInput>`) that a handler can also implement when a modal form needs pre-filled defaults from the record or services (for example, pre-filling a refund amount). When not implemented, StellarAdmin instantiates `TInput` via `ResourceFormOptions<TInput>.CreateModel()`.
- **`ResourceActionResult`:**
  - `ResourceActionResult.Success(string? message = null)` — queues an optional success toast and reloads the current page (preserving Index query parameters).
  - `ResourceActionResult.Redirect(string url, string? message = null)` — queues an optional success toast and redirects to `url` (validated as local or explicit URL).
  - `ResourceActionResult.RedirectToIndex(string? message = null)` — queues an optional success toast and redirects to the resource's Index page (useful for archive/delete actions triggered from View or Edit).
  - `ResourceActionResult.ValidationFailed(string? fieldName, string message)` and `ValidationFailed(IEnumerable<ResourceValidationError> errors)` — re-renders field and summary errors inside the modal form, or shows an error alert/toast for confirmation and immediate actions.
  - `ResourceActionResult.NotFound()` — returns `404 Not Found`.
  - `ResourceActionResult.Forbidden()` — returns `403 Forbid`.

### Configuration checks

Register a `ResourceActionsCheck` alongside the existing startup configuration checks:

- Empty, whitespace or non-URL-safe action `name`, or duplicate `name` within the same resource (case-insensitive).
- A record action registered on a resource with no `KeySelector`.
- A record action with `VisibleWhen` registered on a resource whose data source does not implement `IResourceViewHandler<TResource>` (since `POST`/`GET` cannot re-verify visibility without loading the record).
- A form-input action (`<TInput, THandler>`) configured with no fields.

## Routing, execution and security

### Controller endpoints

Add endpoints on `ResourceController<TResource>` (inheriting resource-level authorization metadata automatically):

- `GET /{slug}/action/{actionName}` and `GET /{slug}/action/{actionName}?key={id}` — renders the modal form partial for a form-input resource action or record action.
- `POST /{slug}/action/{actionName}` and `POST /{slug}/action/{actionName}?key={id}` — `[ValidateAntiForgeryToken]`, executes immediate, confirmation or form-input actions.

(Using the existing single conventional route keeps `MapStellarAdmin().RequireAuthorization(...)`, resource authorization metadata, static asset metadata, and custom route prefixes working automatically.)

### Authorization and visibility enforcement

- **Render time:** Filter actions using `IAuthorizationService` against the action's `AuthorizationMetadata` (cached per request per action so a 50-row table evaluates each action policy once) and, for record actions, `VisibleWhen(record)`.
- **Execution time (`GET` and `POST`):** Re-evaluate the action's `AuthorizationMetadata` via `IAuthorizationService` (returning `Forbid()` on failure). For record actions with `VisibleWhen`, load the record via `IResourceViewHandler<TResource>.FindAsync(id)` and verify `VisibleWhen(record)` (returning `NotFound()` when missing or hidden).

### Binding and validation for modal forms

- Reuse `ResourceController.Binding` (`ConvertedFieldBinder`, `CollectionEditorValidator`, `TryUpdateModelAsync` with a binding prefix) and `ResourceValidatorRunner` (running DataAnnotations plus any registered `IResourceValidator<TInput>`).
- On binding or validation failure, re-render the modal form partial with `ModelState` errors and `_ValidationSummary`, returning HTTP `200` (or `422` configured for htmx swap) so htmx swaps the form body in place (`innerHTML settle:0`, matching `_CreateSheet.cshtml`).

## UI and UX across pages

### Placement and overflow behavior

- **Index table rows (`_IndexDataGrid.cshtml`):**
  - Actions with `Display = Inline` render as icon buttons (`ButtonVariant.Outline` or `OutlineDestructive`, `ButtonSize.IconSmall`) with `<sa-tooltip>` beside View/Edit/Delete.
  - Actions with `Display = Auto` or `Overflow` render inside a single `ellipsis` `<sa-menu>` button on the row (only rendered when at least one overflow action is visible for that record).
  - Cards (`_IndexCards.cshtml`) already render row actions in a menu (or footer), so visible custom record actions append cleanly there.
  - `ResourceRowActionsBuilder<TResource>` can optionally toggle custom actions off for a specific data layout (`rowActions.CustomActions = false`, default `true`).
- **Index, Create, View and Edit page headers (`_IndexPage.cshtml`, `_ViewPage.cshtml`, `_FormPage.cshtml`):**
  - Resource actions whose `Placement` includes the current page (`Index`, `Create`, `View`, `Edit`) and that pass authorization render in `<sa-page-header-actions>`.
  - On View and Edit pages, record actions whose `Placement` includes `View` or `Edit` and that pass authorization and `VisibleWhen` also render in `<sa-page-header-actions>`.
  - `Auto` and `Inline` actions render as buttons (`ButtonVariant.Outline` or `OutlineDestructive`).
  - `Overflow` actions group into an `ellipsis` / `"Actions"` `<sa-menu>` button.

### Interaction flows

1. **Immediate action:**
   - Renders a `<form method="post">` with antiforgery token, current `origin` (`index`, `create`, `view`, `edit`) and Index query parameters (when on Index).
   - On `Success` / `Redirect` / `RedirectToIndex`, queues the toast via `IToastNotifier` and redirects.
   - On `ValidationFailed` or unhandled exception (caught by `RunHandlerAsync`), queues error toast(s) via `IToastNotifier` and redirects back to the originating page.
2. **Confirmation action:**
   - A single reusable `_ActionConfirmDialog.cshtml` (`<sa-alert-dialog>`) is rendered once per page whenever the page has at least one confirmation action.
   - Clicking a confirmation trigger populates the dialog's title, message, confirm/cancel labels, destructive styling and target POST form from `data-action-*` attributes, then opens the dialog.
   - Confirming submits the form via fetch/htmx while keeping the dialog in a pending state. On validation or handler error, it displays the error `<sa-alert>` inside the dialog. On success, it follows the redirect with the queued toast.
3. **Form-input action:**
   - A single reusable `_ActionFormDialog.cshtml` (`<sa-dialog>`) is rendered once per page whenever the page has at least one form-input action, with loading and error/retry templates mirroring `_RemoteSheet.cshtml`.
   - Clicking a form-input trigger opens the dialog and triggers `hx-get` to load `_ActionFormModalContent.cshtml` (header with title/description, `<form hx-post="..." hx-target="..." hx-swap="innerHTML settle:0">` containing `_ValidationSummary` and `_FormFields`, and footer with Cancel + Submit buttons).
   - On validation failure, the server returns `_ActionFormModalContent.cshtml` with field and summary errors intact.
   - On `Success` / `Redirect` / `RedirectToIndex`, the server queues the toast via `IToastNotifier` and returns an `HX-Redirect` header to the target URL (or current page URL with query parameters), closing the dialog and refreshing the page with the toast shown.

## Phased implementation plan

### Phase 1 — Core options, builders, handler contracts and configuration checks (completed)

1. Add public contracts under `src/StellarAdmin/Resources/`: `ResourceActionPlacement`, `RecordActionPlacement`, `ResourceActionDisplay`, `ResourceActionContext`, `ResourceActionContext<TInput>`, `RecordActionContext`, `RecordActionContext<TInput>`, `IResourceActionHandler`, `IResourceActionHandler<TInput>`, `IRecordActionHandler<TResource>`, `IRecordActionHandler<TResource, TInput>`, `IResourceActionFormInitializer<TInput>`, `IRecordActionFormInitializer<TResource, TInput>`, and `ResourceActionResult`.
2. Add options types under `src/StellarAdmin/Resources/Options/`: `ResourceActionOptions` (base), `StandaloneActionOptions`, `RecordActionOptions`, `ActionConfirmationOptions`, `ActionFormOptions` (wrapping `ResourceFormOptions<TInput>`), and add `Actions` to `ResourceOptions<TResource>`.
3. Add builders under `src/StellarAdmin/Resources/Builders/`: `ResourceActionsBuilder<TResource>`, `ResourceActionBuilderBase<TBuilder>`, `ResourceActionBuilder`, `ResourceActionBuilder<TInput>`, `RecordActionBuilder<TResource>`, `RecordActionBuilder<TResource, TInput>`, `ActionConfirmationBuilder`, `ActionFormBuilder<TInput>`, and wire `Actions(...)` onto `ResourceBuilderBase<TResource, TBuilder>`.
4. Add `ResourceActionsCheck` to report invalid/duplicate names, missing keys, invalid `VisibleWhen` data sources, and empty action forms as Configuration Problems.
5. Add unit tests in `tests/StellarAdmin.Tests/` covering builder registration, defaults, `ResourceActionResult` factory validation, and `ResourceActionsCheck`.

Verified (2026-12-12): `dotnet build tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj --no-restore -p:SkipClientBuild=true` (0 errors, 0 warnings in new files, `PublicAPI.Unshipped.txt` updated with 151 symbols) and `dotnet test --project tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj --no-build` (485 passed, 0 failed).

### Phase 2 — Controller endpoints, authorization, binding and execution (completed)

1. Add `ResourceController.Actions.cs` with `GET` and `POST` action endpoints for resource actions and record actions.
2. Implement per-action authorization evaluation (via `IAuthorizationService`) and `VisibleWhen` enforcement on `GET` and `POST`.
3. Reuse the existing form binding (`ConvertedFieldBinder`, `CollectionEditorValidator`) and validation (`ResourceValidatorRunner`) pipeline for `TInput` models, plus optional initializer invocation on `GET`.
4. Implement response handling for `Success`, `Redirect`, `RedirectToIndex`, `ValidationFailed`, `NotFound` and `Forbidden` across standard form posts, confirmation requests, and htmx modal form submissions (`HX-Redirect` preserving `TempData` toasts via `IKeepTempDataResult`, `IToastNotifier`).
5. Add integration tests in `tests/StellarAdmin.IntegrationTests/` covering immediate, confirmation and form-input actions (resource and record), validation errors, `VisibleWhen` bypass protection, per-action authorization, `NotFound`, `Redirect`, `RedirectToIndex`, and toast notifications.

Verified (2026-12-12): `dotnet build tests/StellarAdmin.IntegrationTests/StellarAdmin.IntegrationTests.csproj --no-restore -p:SkipClientBuild=true` (0 errors, 0 warnings in new files) and `dotnet test --project tests/StellarAdmin.IntegrationTests/StellarAdmin.IntegrationTests.csproj --no-build` (864 passed, 0 failed, including 28 new tests in `ResourceActionExecutionTests`).

### Phase 3 — UI partials, client behavior and page integration (completed)

1. Add view models for resolved resource/record actions and modal form rendering under `src/StellarAdmin/Areas/StellarAdmin/ViewModels/`.
2. Add shared partials `_ActionConfirmDialog.cshtml`, `_ActionFormDialog.cshtml`, `_ActionFormModalContent.cshtml`, `_ActionTrigger.cshtml`, and `_PageHeaderActions.cshtml`.
3. Extend `src/StellarAdmin/Client/js/stellar-admin-panel.js` (and rebuild `src/StellarAdmin/wwwroot/stellar-admin-panel.js`) to wire dynamic confirmation dialog population/pending/error states and remote modal dialog open/load/retry/reset behavior.
4. Integrate custom actions into `_IndexPage.cshtml`, `_IndexDataGrid.cshtml` (inline buttons + `...` overflow menu), `_IndexCards.cshtml`, `_ViewPage.cshtml`, and `_FormPage.cshtml` (Create and Edit), respecting `ResourceActionDisplay` (`Auto`, `Inline`, `Overflow`), `ResourceActionPlacement`, `RecordActionPlacement`, and `ResourceRowActionsBuilder<TResource>.CustomActions`.
5. Add integration tests verifying rendered HTML across Index table, Index cards, Create, View and Edit pages for `Auto`, `Inline` and `Overflow` display modes, `Destructive` styling, per-action authorization caching, and per-record `VisibleWhen` filtering.

Verified (2026-12-12): `npm --prefix src/StellarAdmin/Client run fmt && npm --prefix src/StellarAdmin/Client run build:js`, `dotnet build tests/StellarAdmin.IntegrationTests/StellarAdmin.IntegrationTests.csproj --no-restore -p:SkipClientBuild=true` (0 errors, 0 warnings in new files, `PublicAPI.Unshipped.txt` updated with 24 symbols), `dotnet test --project tests/StellarAdmin.IntegrationTests/StellarAdmin.IntegrationTests.csproj --no-build` (873 passed, 0 failed, including 9 new tests in `ResourceActionRenderingTests`), and `dotnet test --project tests/StellarAdmin.Tests/StellarAdmin.Tests.csproj --no-build` (485 passed, 0 failed).

### Phase 4 — `AdminPlayground` proof on `PricingRule` (completed)

1. Wire custom actions into `PricingRuleResourceRegistration` in `sandbox/AdminPlayground/Resources/PricingRules/`:
   - **"Archive"** (`AddRecordAction<ArchivePricingRuleInput, ArchivePricingRuleHandler>`): modal form with required `Notes` textarea, `Destructive = true`, `Display = ResourceActionDisplay.Overflow`, archives the current version and writes an `IsDeleted = true` tombstone row, returning `RedirectToIndex("Pricing rule archived.")`. This completes Phase 4 of [append-only-versioned-rules.md](../append-only-versioned-rules.md).
   - **"Deactivate" / "Activate"** (`AddRecordAction`): confirmation dialog with `VisibleWhen(r => r.Active)` / `VisibleWhen(r => !r.Active)`.
   - **"Duplicate"** (`AddRecordAction`): immediate action with `Display = ResourceActionDisplay.Inline`, redirecting to the new rule's Edit page.
   - **"Clear cache"** (`AddAction`): resource action on the Index header with confirmation and success toast.
2. Manually exercise all flows in `AdminPlayground` (table rows, cards, view page, edit page, modal validation errors, toasts and redirects).

Verified (2026-12-12): `dotnet build sandbox/AdminPlayground/AdminPlayground.csproj --no-restore -p:SkipClientBuild=true` (0 warnings, 0 errors) and end-to-end HTTP verification against a temporary copy of `app.db` covering Index table, Index cards layout, View page, Edit page, "Clear cache" confirmation + toast, "Duplicate" immediate redirect to Edit + toast, "Activate" / "Deactivate" append-only version redirects from Edit and View + toasts, and "Archive" modal GET, validation error re-render on empty `Notes`, and valid POST redirect to Index + toast + 404 on the archived version.

### Phase 5 — Documentation, skills and verification (completed)

1. Audited `src/StellarAdmin/PublicAPI.Unshipped.txt` and XML documentation across all new public types and members (0 errors, 0 warnings in new files).
2. Added consumer skill reference `skills/stellar-admin/references/actions.md` and updated `skills/stellar-admin/SKILL.md`, `authorization.md`, `layouts.md` and `configuration-problems.md`.
3. Added website documentation page `../website/content/docs/admin/actions.mdx` and updated `../website/content/docs/admin/meta.json` and `authorization.mdx`.
4. Updated [admin-panel-backlog.md](../admin-panel-backlog.md), [append-only-versioned-rules.md](../append-only-versioned-rules.md) and [README.md](../README.md).
5. Ran full solution verification (2026-12-13):
   - `npm --prefix src/StellarAdmin/Client run fmt:check` (passed)
   - `npm run check --prefix build/skill-validation && npm run check:export --prefix build/skill-validation` (4 skills, 103 Markdown files passed)
   - `pnpm --dir ../website lint && pnpm --dir ../website types:check && pnpm --dir ../website build` (0 warnings, 0 errors, `/docs/admin/actions` prerendered)
   - Solution test suites sequentially with `--no-restore -p:SkipClientBuild=true`: `StellarAdmin.Tests` (485/485), `StellarAdmin.IntegrationTests` (873/873), `StellarAdmin.EntityFrameworkCore.IntegrationTests` (226/226), `StellarAdmin.UI.Tests` (1070/1070), `StellarAdmin.UI.IntegrationTests` (22/22), `StellarAdmin.Generators.Tests` (3/3), `StellarAdmin.Cli.Tests` (4/4) — **2,683 passed, 0 failed, 0 skipped** — and `sandbox/AdminPlayground` built with 0 warnings and 0 errors.

## Future follow-ups (out of v1)

- **Batch actions (`AddBatchAction<...>`):** Row selection checkboxes and "select all on page" in `<sa-data-grid>` (and cards), a contextual selection toolbar, `IBatchActionHandler<TResource[, TInput]>` receiving `IReadOnlyList<string> Keys`, and selected-count copy in confirmations and modal forms. Reuses `ResourceActionOptions`, `ResourceActionResult`, confirmation dialog and modal form plumbing from v1.
- **Slide-over sheet presentation:** Optional `ActionFormPresentation.Sheet` using `<admin-remote-sheet>` for larger action forms or forms containing lookup-create editors.
- **Inline delegate overloads:** Lightweight lambda overloads on `AddAction` / `AddRecordAction` for simple one-liner actions without a handler class.
