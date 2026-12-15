# Resources

A resource is a domain type registered in the admin panel, with its own index page and, when enabled, create, edit, view and delete pages.

## Contents

- [EF Core resources](#ef-core-resources)
- [EF Core query events](#ef-core-query-events)
- [Slugs and labels](#slugs-and-labels)
- [Record title and references](#record-title-and-references)
- [Enabling pages](#enabling-pages)
- [Delete](#delete)
- [Custom data sources](#custom-data-sources)
- [Operation results](#operation-results)
- [How configuration composes](#how-configuration-composes)
- [Organising the configuration](#organising-the-configuration)

## EF Core resources

Use `AddEfCoreResource<TEntity>` from `StellarAdmin.EntityFrameworkCore` for any entity in a registered DbContext. The registered context whose model maps the entity is used. When more than one does, pick one with `resource.UseDbContext<TContext>()`, or the resource is unavailable.

```csharp
using StellarAdmin.EntityFrameworkCore;

admin.AddEfCoreResource<Customer>(resource =>
{
    resource.Index(index => index.AddTable("customers", table => table.Columns(columns =>
    {
        columns.Add(customer => customer.Name);
        columns.Add(customer => customer.Email);
    })));
    resource.AllowCreate(create => create.Fields(fields =>
    {
        fields.Add(customer => customer.Name);
        fields.Add(customer => customer.Email);
    }));
    resource.AllowEdit(edit => edit.Fields(fields =>
    {
        fields.Add(customer => customer.Name);
        fields.Add(customer => customer.Email);
    }));
    resource.AllowDelete();
});
```

- The key comes from EF metadata: a single public `int`, `long`, `Guid` or `string` property. EF resources have no `UseKey` or `UseDataSource`.
- Queries honour global query filters, count before paging and add primary-key ordering so pages are stable.
- References on a column's or display field's path (`booking => booking.Customer!.Name`, or `booking => booking.Customer` for the customer's title) are loaded in the same query, so no `Include` is needed.
- Create builds the entity with its parameterless constructor or `create.UseFactory(...)`, binds the configured fields and saves. Edit loads the entity, copies only the configured editable fields onto the tracked entity and saves.
- Form fields must be mapped scalar properties that are not keys, generated values or concurrency tokens, or many-to-many navigations whose join has no columns of its own ([relationships](relationships.md#many-to-many-with-lookupselecteditor)). Other collections and navigations need a custom model and handler ([forms](forms.md#custom-create-and-edit-models)).
- A concurrency conflict on save shows a general error (or not found if the record was deleted). A delete the database refuses, such as one that other records still refer to, shows a general error and logs the exception as a warning. The record stays. Other database errors on save, such as a unique index violation, show a general error (see [delete](#delete)).
- Search and scope predicates and sort selectors must translate through the provider.

## EF Core query events

Use `resource.Events(...)` or `resource.UseEvents<TEvents>()` on an EF Core resource to intercept every query StellarAdmin builds for that entity (for base `Where` filters such as soft-delete or archiving, tenant scoping, `Include` navigations, `IgnoreQueryFilters` or `AsSplitQuery`):

```csharp
resource.Events(events =>
    events.OnQuerying = (context, _) =>
    {
        context.Query = context.Query.Where(rule => !rule.IsArchive && !rule.IsDeleted);

        return Task.CompletedTask;
    }
);
```

- `EfCoreQueryContext<TEntity>` exposes `Db`, `Query` (get/set `IQueryable<TEntity>`), `Kind` (`EfCoreQueryKind`) and `Services`.
- `EfCoreQueryKind` distinguishes why the query is running: `List` (index, scopes, search, counts, custom data layouts), `Read` (view page, edit load, row details), `Write` (loading the tracked entity before update or delete) and `Reference` (pickable choices in references and lookups; already-selected values remain displayable).
- `UseEvents<TEvents>()` takes a class deriving from `EfCoreResourceEvents<TEntity>` overriding `QueryingAsync`, registered as scoped automatically and replacing any delegate set with `Events(...)`.

## Slugs and labels

| Setting | Default | Change it with |
| --- | --- | --- |
| Slug (URL segment) | Kebab-case plural of the type name: `OrderItem` → `order-items` | `AddEfCoreResource<Booking>("reservations", resource => ...)` or `AddResource<T>("slug", ...)` |
| Singular label | Humanized type name: `OrderItem` → `Order item` | `resource.SingularLabel = "Reservation";` |
| Plural label | English plural of the singular label | `resource.PluralLabel = "Reservations";` |
| Sidebar label | Plural label | `resource.SidebarItem(item => item.Label = "...")` |

Slugs are lowercase letters and digits separated by single hyphens and must be unique. Setting only `SingularLabel` also changes the inferred plural, while an explicit `PluralLabel` always wins. Page titles and button labels ("Create booking", "Save booking") derive from the labels, except that the view and edit pages are titled with the record's title unless it's only the key. Change their patterns for every resource with `ConfigureResourceLabels` ([customization](customization.md#global-labels)).

## Record title and references

A record's title names it wherever another record refers to it: in lookups and choices, in columns and display fields that show it, and in badges.

```csharp
resource.UseTitle(customer => customer.Name);
resource.Reference(reference => reference.UseDescription(customer => customer.Email));
```

- Without `UseTitle`, the title is the `string` property the class's `[DisplayColumn]` names, then a `string` property called `Name` or `Title`, then the key.
- `Reference(...)` sets how records look when a field picks them: `UseDescription`, and one of `UseIcon`, `UseAvatar`, `UseImage` or `UseCode`. EF Core resources add `SearchOn`, `OrderBy`, `OrderByDescending` and `Where` ([relationships](relationships.md#the-related-resource)).
- A field that refers to the resource is labelled with its singular label.

## Enabling pages

Every page except the index is off until enabled. Each call takes its own callback and returns the resource builder, so the calls can be chained or written as separate statements:

| Call | Adds | Needs |
| --- | --- | --- |
| `resource.Index(index => ...)` | Search, scopes and the data layouts, such as a table with columns, sorting and paging ([index-pages](index-pages.md)) | A data layout, or the index shows no records |
| `resource.AllowCreate(create => ...)` | `/{slug}/create` and a Create button | Fields ([forms](forms.md)) |
| `resource.AllowEdit(edit => ...)` | `/{slug}/edit/{key}` and an Edit row action | Fields and a key |
| `resource.AllowView(view => ...)` | `/{slug}/view/{key}` and a View row action | At least one field and a key ([view-pages](view-pages.md)) |
| `resource.AllowDelete()` | Delete on index rows and the view page, with confirmation | A key |

The overloads without a callback (`AllowCreate()`, `AllowEdit()`) return the page builder instead, for configuration spread over several statements:

```csharp
var create = resource.AllowCreate();
create.Title = "New booking";
create.Fields(fields => fields.Add(booking => booking.Destination));
```

Calling an `Allow*` method again replaces that page's configuration.

## Delete

```csharp
resource.AllowDelete(delete =>
{
    delete.Title = "Delete booking?";
    delete.Message = "The booking and its payment history will be removed.";
    delete.ConfirmLabel = "Delete booking";
    delete.CancelLabel = "Keep";
});
```

Delete posts with an antiforgery token after a confirmation dialog. A rejected delete (validation errors from the data source or handler) redisplays the page it came from with the errors. When a data source or handler throws on create, edit or delete, the page shows "This record couldn't be saved. Try again." (or "couldn't be deleted") and the exception is logged as an error. Return `ResourceOperationResult.ValidationFailed` for a specific message.

To customize delete on any resource, pair it with a handler implementing `IResourceDeleteHandler<TResource>` (registered as scoped automatically):

```csharp
resource.AllowDelete<ArchiveBookingHandler>(delete =>
{
    delete.Title = "Archive booking?";
    delete.ConfirmLabel = "Archive";
});
```

On an EF Core resource, `AllowDelete` also supports `Events(...)` and `UseEvents<TEvents>()` (`EfCoreDeleteEvents<TEntity>`), running inside one transaction with `SaveChanges`:

```csharp
resource.AllowDelete(delete =>
    delete.Events(events =>
        events.OnDeleting = async (context, cancellationToken) =>
        {
            context.Entity.IsDeleted = true;
            await context.Db.SaveChangesAsync(cancellationToken);
            context.Handled();
        }
    )
);
```

- `OnDeleting` receives `EfCoreDeletingContext<TEntity>` (`Db`, `Entity`, `Entry`, `Services`, `Fail(message)`, `Handled()`). Calling `Fail(message)` rolls back everything and shows the error; calling `Handled()` skips the default `Remove` + `SaveChanges` because the event saved its own changes.
- `OnDeleted` receives `EfCoreDeleteContext<TEntity>` (`Db`, `Entity`, `Services`) after the delete is committed. An exception is logged and the delete still succeeds.

## Custom data sources

For domain types outside EF Core, register with `AddResource<T>` and supply a data source and a key:

```csharp
using StellarAdmin.Resources;

admin.AddResource<Supplier>(resource =>
{
    resource.UseDataSource<SupplierDataSource>();
    resource.UseKey(supplier => supplier.Code);
    resource.Index(index =>
    {
        index.EnableSearch();
        index.AddTable("suppliers", table =>
        {
            table.Columns(columns => columns.Add(supplier => supplier.Name, column => column.Sortable()));
            table.EnablePaging();
        });
    });
    resource.AllowCreate(create => create.Fields(fields => fields.Add(supplier => supplier.Name)));
    resource.AllowEdit(edit => edit.Fields(fields => fields.Add(supplier => supplier.Name)));
    resource.AllowDelete();
});
```

The data source implements `IResourceCrudDataSource<T>`, or only the interfaces for the pages it supports:

| Interface | Method | Used by |
| --- | --- | --- |
| `IResourceDataSource<T>` | `Task<ResourceListResult<T>> ListAsync(ResourceListRequest request, CancellationToken cancellationToken)` | Index |
| `IResourceCreateHandler<T>` | `Task<ResourceOperationResult> CreateAsync(T model, CancellationToken cancellationToken)` | Create |
| `IResourceViewHandler<T>` | `Task<T?> FindAsync(string id, CancellationToken cancellationToken)` | View |
| `IResourceEditHandler<T>` (extends view) | `FindAsync`, and `Task<ResourceOperationResult> UpdateAsync(string id, T model, CancellationToken cancellationToken)` | Edit, and View |
| `IResourceDeleteHandler<T>` | `Task<ResourceOperationResult> DeleteAsync(string id, CancellationToken cancellationToken)` | Delete |

`ListAsync` receives a `ResourceListRequest` with `Search` (trimmed text or null), `Scope` (the selected scope id or null), `Sort` (`Field`, `Direction` and `Selector`, the column's sort expression, or null), `Paging` (`Page`, `PageSize`, or null) and `Fields` (the expressions the panel reads from each item, such as `p => p.Category.Name`, for loading related data). Apply search, scope and sort before paging, and return `new ResourceListResult<T>(items, totalCount)` where `totalCount` counts all matching records. The panel does not sort or filter returned records itself. With inline rows, `Keys` is set after a save to reload only those records ([inline editing](inline-editing.md#custom-data-sources)).

`UseDataSource<TDataSource>()` registers the source as scoped unless the app already registered it, so it can take services such as a DbContext or an HTTP client in its constructor. Configuring a page or action whose interface the data source doesn't implement (without an explicit handler) reports a configuration problem and disables that page or action, leaving no button or link and returning 404 for create, edit or view pages ([configuration problems](configuration-problems.md)).

## Operation results

Write methods return a `ResourceOperationResult`:

| Result | Meaning |
| --- | --- |
| `ResourceOperationResult.Success()` | Saved. Redirects to the index. |
| `ResourceOperationResult.Success(key)` | Saved, reporting the new record's key, which lets a lookup select a record created from it ([relationships](relationships.md#creating-from-a-lookup)). |
| `ResourceOperationResult.NotFound()` | The record no longer exists. |
| `ResourceOperationResult.ValidationFailed(nameof(Booking.Reference), "Reference is already in use.")` | Redisplays the form with the error on that field. Pass `null` as the field for a summary error. |

Field names are unprefixed model property names. Rejected writes must not persist anything. Unexpected failures should throw.

## How configuration composes

Builder property setters register options configuration that runs when options resolve, so registering the same resource type again adds to the earlier configuration, and later assignments win. This lets a shared extension method set defaults and the app override them. Registering the same type under a different slug reports a configuration problem, ignores the second slug and keeps the first. The resolved `ResourceOptions<T>` (`StellarAdmin.Resources.Options`) is read-only: a custom data source can read it through `IOptions<ResourceOptions<T>>`, but configuration goes through the builders.

## Organising the configuration

Start in `Program.cs`. When it grows past a few resources, move each resource into an extension method in its own file under `Admin/`, next to that resource's form models and handlers, and have one `AddResources` method call them. `Program.cs` keeps the panel-wide settings: authorization, branding, stylesheets and sidebar. Plain extension methods are all this needs. There is no resource configuration interface or assembly scanning.

```csharp
// Program.cs
builder.Services.AddStellarAdmin(admin =>
{
    admin.RequireAuthorization(policy => policy.RequireRole("Admin"));
    admin.ConfigureBranding(branding => branding.Title = "Voyager Travel");
    admin.AddResources();
});

// Admin/AdminResources.cs
public static class AdminResources
{
    public static StellarAdminBuilder AddResources(this StellarAdminBuilder admin) =>
        admin.AddGuides().AddTrips().AddBookings();
}

// Admin/GuidesAdmin.cs
public static class GuidesAdmin
{
    public static StellarAdminBuilder AddGuides(this StellarAdminBuilder admin) =>
        admin.AddEfCoreResource<Guide>(resource =>
        {
            resource.SidebarItem(item =>
            {
                item.Group = "Operations";
                item.Icon = "compass";
            });
            // index, forms, view and delete as above
        });
}
```

Resources and sidebar links without an `Order` appear in the sidebar in the order they're registered, so the order of the calls in `AddResources` is the sidebar order. Moving a resource keeps its configuration unchanged. Don't rewrite it while moving it.
