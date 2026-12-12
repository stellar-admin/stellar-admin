# Custom actions

Custom actions run domain operations on a resource or on an individual record beyond standard CRUD. Configure them inside `resource.Actions(actions => ...)` with `AddAction` (for resource-level operations) and `AddRecordAction` (for single-record operations).

## Contents

- [Resource actions and record actions](#resource-actions-and-record-actions)
- [Action handlers and results](#action-handlers-and-results)
- [Confirmation dialogs](#confirmation-dialogs)
- [Modal form input](#modal-form-input)
- [Placement, display and row actions](#placement-display-and-row-actions)
- [Visibility and authorization](#visibility-and-authorization)

## Resource actions and record actions

Register actions by URL-safe slug name (lowercase letters, digits and hyphens, starting and ending with a letter or digit) and handler type:

```csharp
resource.Actions(actions =>
{
    actions.AddAction<ClearPricingCacheHandler>("clear-cache", action =>
    {
        action.Label = "Clear cache";
        action.Icon = "refresh-cw";
        action.Confirm(confirm =>
        {
            confirm.Title = "Clear cache?";
            confirm.Message = "Cached pricing rules will be reloaded on the next request.";
            confirm.ConfirmLabel = "Clear cache";
        });
    });

    actions.AddRecordAction<DuplicatePricingRuleHandler>("duplicate", action =>
    {
        action.Label = "Duplicate";
        action.Icon = "copy";
        action.Display = ResourceActionDisplay.Inline;
    });

    actions.AddRecordAction<ArchivePricingRuleInput, ArchivePricingRuleHandler>("archive", action =>
    {
        action.Label = "Archive";
        action.Icon = "archive";
        action.Destructive = true;
        action.Display = ResourceActionDisplay.Overflow;
        action.Form(form =>
        {
            form.Title = "Archive pricing rule";
            form.SubmitLabel = "Archive";
            form.Fields(fields =>
            {
                fields.Add(input => input.Notes, field => field.UseTextareaEditor());
            });
        });
    });
});
```

- `AddAction<THandler>(name, configure?)` registers a resource action without input. `AddAction<TInput, THandler>(name, configure)` registers a resource action with a modal form.
- `AddRecordAction<THandler>(name, configure?)` registers a record action without input. `AddRecordAction<TInput, THandler>(name, configure)` registers a record action with a modal form.
- Handlers are registered automatically as scoped services via `TryAddScoped<THandler>()`.
- `Label` defaults to the humanized `name` (for example `"clear-cache"` becomes `"Clear cache"`). `Icon` takes a Lucide icon name. `Destructive = true` styles the trigger and confirmation or submit button as destructive.
- Invalid or duplicate action names, record actions on a resource without a key selector, `VisibleWhen` on a resource without `IResourceViewHandler<TResource>`, and form-input actions with no fields report configuration problems and omit the invalid action ([configuration problems](configuration-problems.md)).

## Action handlers and results

Handler interfaces live in `StellarAdmin.Resources`:

| Interface | Use |
| --- | --- |
| `IResourceActionHandler` | Resource action without form input (`ExecuteAsync(ResourceActionContext, CancellationToken)`) |
| `IResourceActionHandler<TInput>` | Resource action with modal form input (`ExecuteAsync(ResourceActionContext<TInput>, CancellationToken)`) |
| `IRecordActionHandler<TResource>` | Record action without form input (`ExecuteAsync(RecordActionContext, CancellationToken)`) |
| `IRecordActionHandler<TResource, TInput>` | Record action with modal form input (`ExecuteAsync(RecordActionContext<TInput>, CancellationToken)`) |

- `ResourceActionContext` exposes `HttpContext` and `User`. `RecordActionContext` adds `Key` (the string record key, matching `IResourceDeleteHandler<TResource>`). Generic variants add `Input`.
- Return a `ResourceActionResult`:

| Factory | Behavior |
| --- | --- |
| `ResourceActionResult.Success(message?)` | Shows an optional success toast and reloads the originating page |
| `ResourceActionResult.Redirect(url, message?)` | Shows an optional success toast and redirects to `url` |
| `ResourceActionResult.RedirectToIndex(message?)` | Shows an optional success toast and redirects to the resource's index page |
| `ResourceActionResult.ValidationFailed(errors)` | Reports validation errors (inline in a modal form, inside a confirmation dialog, or as error toasts on an immediate action) |
| `ResourceActionResult.NotFound()` | Returns HTTP 404 |
| `ResourceActionResult.Forbidden()` | Returns HTTP 403 |

```csharp
public sealed class DuplicatePricingRuleHandler(AppDbContext db, LinkGenerator links)
    : IRecordActionHandler<PricingRule>
{
    public async Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext context,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Key, out var id))
            return ResourceActionResult.NotFound();

        var existing = await db.PricingRules.FindAsync([id], cancellationToken);
        if (existing is null)
            return ResourceActionResult.NotFound();

        var copy = new PricingRule { Name = $"{existing.Name} (Copy)", Active = false };
        db.PricingRules.Add(copy);
        await db.SaveChangesAsync(cancellationToken);

        return ResourceActionResult.Redirect($"/stellaradmin/pricing-rules/{copy.Id}/edit", "Pricing rule duplicated.");
    }
}
```

- Action trigger forms pass the originating page in the `origin` query parameter (`index`, `create`, `view`, `edit`). A handler that replaces a record's key (such as an append-only version) can read `context.HttpContext.Request.Query["origin"]` to redirect back to the new key's view or edit page.

## Confirmation dialogs

Call `action.Confirm(confirm => ...)` on any non-form action to prompt before executing:

| Property | Default |
| --- | --- |
| `confirm.Title` | `"{Label}?"` |
| `confirm.Message` | `"Are you sure you want to continue?"` |
| `confirm.ConfirmLabel` | `action.Label` |
| `confirm.CancelLabel` | `"Cancel"` |

- The confirmation dialog submits asynchronously, shows a pending state, and displays `ValidationFailed` errors inside the dialog.
- Form-input actions (`<TInput, THandler>`) use their modal dialog instead of `Confirm(...)`.

## Modal form input

Form-input actions open a centered modal dialog and load the form from `GET /{slug}/action/{actionName}` (with `?key={id}` for record actions).

- Configure the modal inside `action.Form(form => ...)`: `Title` (defaults to `action.Label`), `Description`, `SubmitLabel` (defaults to `action.Label`), `CancelLabel` (defaults to `"Cancel"`), and `Fields(fields => ...)` using the same field, editor, layout and conversion builders as create/edit forms ([forms](forms.md), [editors](editors.md)).
- Model binding and validation reuse DataAnnotations and any registered `IResourceValidator<TInput>` (with `ResourceValidationOperation.Action`).
- To populate default values when the modal opens, implement `IResourceActionFormInitializer<TInput>` or `IRecordActionFormInitializer<TResource, TInput>` on the handler class (auto-detected, no extra registration needed).

## Placement, display and row actions

- **Placement** controls which pages render the action:
  - Resource actions use `ResourceActionPlacement` flags (`None`, `Index`, `Create`, `View`, `Edit`). Default is `ResourceActionPlacement.Index`.
  - Record actions use `RecordActionPlacement` flags (`None`, `Index`, `View`, `Edit`). Default is `RecordActionPlacement.Index | RecordActionPlacement.View | RecordActionPlacement.Edit`.
- **Display** (`ResourceActionDisplay`) controls inline vs overflow rendering:
  - `Auto` (default): button in page headers, overflow menu (`...`) in table rows.
  - `Inline`: button in page headers and icon button beside View/Edit/Delete in table rows.
  - `Overflow`: grouped inside an overflow menu (`...`) in both page headers and table rows.
- Cards always place custom record actions in the card's action menu.
- Hide custom record actions on a specific table or card layout with `RowActions(actions => actions.CustomActions = false)` (default `true`).

## Visibility and authorization

- **Per-record visibility:** Call `action.VisibleWhen(record => ...)` on a record action to show it only for matching records. StellarAdmin evaluates `VisibleWhen` when rendering pages and re-checks it on `GET` and `POST` by loading the record via `IResourceViewHandler<TResource>` (returning 404 if hidden or missing).
- **Per-action authorization:** Call `action.RequireAuthorization(...)` using the same five overloads as `resource.RequireAuthorization(...)` ([authorization](authorization.md)). Requirements are evaluated in addition to the panel's and resource's requirements, cached per request when rendering rows, and enforced on `GET` and `POST` (returning 403 on failure).
