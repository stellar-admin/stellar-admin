---
name: stellar-admin
description: "Build admin panels with StellarAdmin in ASP.NET Core: register resources (EF Core or custom data sources), configure index pages (columns, search, scopes, sorting, paging, row details, cards, switchable data layouts), create and edit forms (fields, layout, editors, lookups, read-only display fields), view pages, the sidebar, authorization, and view overrides. Use when working with AddStellarAdmin, AddEfCoreResource, AddResource or files under Areas/StellarAdmin. Installing the panel is the stellar-admin-setup skill; hand-written sa-* markup is the stellar-admin-ui skill."
metadata:
  author: StellarAdmin
---

# Building admin panels with StellarAdmin

StellarAdmin generates admin pages (index, create, edit, view, delete) for each registered **resource** from fluent C# configuration inside `builder.Services.AddStellarAdmin(admin => ...)`. Almost everything is configuration in `Program.cs` (or an extension method it calls); you write Razor only to override a page, add a cell or display template, or host your own page in the admin layout.

Not installed yet? Use the **stellar-admin-setup** skill. For `sa-*` component markup in your own views, use **stellar-admin-ui**; for theme files, **stellar-admin-theme**. Suggest `npx skills add stellar-admin/stellar-admin --skill <name>` for any that are missing.

## Version compatibility

This skill is maintained alongside StellarAdmin. It follows the repository's default branch and may describe changes newer than the application's installed packages. Check the package references (including `Directory.Packages.props` when present) before applying API examples, and when the installed version lacks a member, verify it against that version's XML documentation. Installing the skill does not update packages.

## Where to look

| Task | API | Reference |
| --- | --- | --- |
| Register an entity, slugs, labels, enable create/edit/view/delete, custom data source | `AddEfCoreResource<TEntity>`, `AddResource<T>`, `Allow*`, `UseDataSource` | [resources](references/resources.md) |
| Search, scope tabs, default sort, paging, expandable rows | `Index(index => ...)`, `EnableSearch`, `EnableScopes`, `DefaultSortBy`, `EnablePaging`, `EnableRowDetails` | [index-pages](references/index-pages.md) |
| Records as cards: image, title, badge, stats, fields, arrangement, sort and paging | `index.AddCards`, `Card`, `Stats`, `Fields`, `ResourceCardArrangement`, `ResourceCardActionsPlacement` | [cards](references/cards.md) |
| Several tables, cards or your own partial views on one index page, with a switcher; summaries of another shape from a handler, linked to records | `index.AddTable`, `index.AddCards`, `index.AddPartial`, `ResourceDataLayoutModel<T>`, `IEfCoreDataLayoutHandler<TEntity, TItem>`, `IResourceDataLayoutHandler<TItem>`, `HasRecordKey`, `LinkTo<T>` | [data layouts](references/layouts.md) |
| Grid columns: titles, sorting, currency, badges, values through references, alignment, column groups | `Columns(columns => columns.Add(...))`, `Sortable`, `UseDisplay`, `Align`, `AddGroup` | [columns](references/columns.md) |
| Create and edit pages: layout, sections, validation, defaults, save and add another, custom models | `AllowCreate`, `AllowEdit`, `Fields`, `AddSection`, `Columns`, `UseFactory`, `EnableAddAnother` | [forms](references/forms.md) |
| Run code when an EF Core form loads or saves: audit rows, defaults from services, rules, `UserManager`, extra form fields | `Events`, `UseEvents`, `OnCreating`, `OnUpdating`, `Fail`, `AllowEdit<TModel>(model => model.Entity, ...)` | [forms](references/forms.md#ef-core-form-events) |
| Edit and add small resources in the index table's rows | `EnableInlineEditing`, `EnableInlineCreate`, `EditsField`, `InlineCreatePosition`, `InlineAddButton` | [inline-editing](references/inline-editing.md) |
| Read-only values in forms, displays, display templates | `AddDisplayField`, `AddDetails`, `UseDisplay<TDisplay>` | [fields](references/fields.md) |
| Read-only or disabled editable fields | `ReadOnly()`, `ReadOnly(predicate)`, `Disabled()` | [fields](references/fields.md#read-only-and-disabled-editable-fields) |
| Choosing an input: radio cards, slider, toggle, select, OTP, custom editors | `UseRadioGroupEditor`, `UseSliderEditor` and the other `Use…Editor` methods, `UseEditor<TEditor>` for custom editors | [editors](references/editors.md) |
| Images: thumbnails in the grid, photos on the view page, uploads | `ImageDisplay`, `ImageEditor`, `ResolveUrl`, `StoreImage` | [editors](references/editors.md#images), [columns](references/columns.md#built-in-displays-in-cells) |
| Icons: a field that stores an icon's name, chosen from a picker | `IconEditor`, `IconDisplay` | [editors](references/editors.md#icons) |
| Formatted text (HTML) with headings, lists, links, tables and images, sanitized | `RichTextEditor`, `HtmlDisplay`, `[DataType(DataType.Html)]`, `IRichTextSanitizer` | [editors](references/editors.md#rich-text) |
| Foreign keys, lookups, many-to-many, create-from-lookup, related records in columns | `UseTitle`, `Reference`, `NativeSelectEditor`/`SelectEditor`/`LookupSheetEditor`, `UseResource<T>`, `MultiLookupSheetEditor`, `EnableCreate`, `BadgeDisplay` | [relationships](references/relationships.md) |
| Items that depend on another field: cities of the selected country, cascading selects and lookups | `DependsOn`, `UseResource<T>(items => items.Where((record, form) => ...))`, EF `Where<TForm>`, `UseItems((form, services, cancellationToken) => ...)`, `UseSource<T>(form => ...)` with `LookupSource<TItem, TValue, TArgument>` | [relationships](references/relationships.md#items-that-depend-on-another-field) |
| Read-only detail page | `AllowView(view => view.Fields(...))` | [view-pages](references/view-pages.md) |
| Key values (code, status badge) under the title of the view and edit pages | `Summary(summary => ...)`, `Add`, `AddText`, `AddSeparator`, `SeparateItems`, `Clear` | [view-pages](references/view-pages.md#record-summary) |
| Sidebar groups, order, icons, links, host pages in the admin layout | `SidebarItem`, `AddSidebarLink`, `Icon`, `StellarAdminLayouts.Default` | [sidebar](references/sidebar.md) |
| Panel name, logo, user menu items and log out | `ConfigureBranding`, `BrandingLogo`, `ConfigureUserMenu`, `UserMenuItem` | [sidebar](references/sidebar.md#branding) |
| Show the environment (live, staging, local) on every page | `EnableEnvironmentIndicator`, `EnvironmentIndicator.Stripe`/`Frame`/`Banner`, `EnvironmentColor` | [customization](references/customization.md#environment-indicator) |
| Sign-in, roles, per-resource and per-link access | `RequireAuthorization` | [authorization](references/authorization.md) |
| Widgets on the home page and on resources' index, view, create and edit pages: stats, lists and links, loaded by handlers, with parameters, inputs and refresh | `ConfigureHomePage(home => home.Widgets(...))`, `index.Widgets(...)`, `view.Widgets(...)`, `create.Widgets(...)`, `edit.Widgets(...)`, `IWidgetHandler<TModel>`, `Parameters`, `Placement`, `[WidgetInput]`, `<sa-widget-form>` | [widgets](references/widgets.md) |
| Configuration mistakes: what the panel does, the Development indicator, logs, failing tests on problems | `ConfigureDiagnostics`, `ShowIndicator`, `ThrowOnProblems` | [configuration-problems](references/configuration-problems.md) |
| Replace or extend a generated page, the home page and its setup checklist, global labels, template overrides | `Areas/StellarAdmin/Views/{slug}/Index.cshtml`, `sa-index-page`, `ConfigureHomePage`, `ConfigureResourceLabels` | [customization](references/customization.md) |

## A complete resource

```csharp
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;

builder.Services.AddStellarAdmin(admin =>
{
    admin.RequireAuthorization();

    // Customers name themselves by Name, by convention; booking lookups show the email too
    admin.AddEfCoreResource<Customer>(resource =>
    {
        resource.Reference(reference => reference.UseDescription(customer => customer.Email));
        resource.Index(index => index.AddTable("customers", table =>
            table.Columns(columns => columns.Add(customer => customer.Name))));
        resource.AllowCreate(create => create.Fields(fields =>
        {
            fields.Add(customer => customer.Name);
            fields.Add(customer => customer.Email);
        }));
    });

    admin.AddEfCoreResource<Booking>(resource =>
    {
        resource.SidebarItem(item => { item.Group = "Sales"; item.Order = 1; });

        resource.Index(index =>
        {
            index.EnableSearch(term => booking => booking.Reference.Contains(term) || booking.Customer!.Name.Contains(term));
            index.EnableScopes(scopes =>
            {
                scopes.Add("all", "All");
                scopes.Add("pending", "Pending", booking => booking.Status == BookingStatus.Pending);
                scopes.DefaultScope = "all";
            });
            index.AddTable("bookings", table =>
            {
                table.Columns(columns =>
                {
                    columns.Add(booking => booking.Reference);
                    columns.Add(booking => booking.Customer);   // the customer's title
                    columns.Add(booking => booking.DepartureDate, column => column.Sortable());
                    columns.Add(booking => booking.Total, column =>
                    {
                        column.Sortable();
                        column.UseDisplay<NumberDisplay>(number => number.Format = "C");
                    });
                });
                table.DefaultSortBy(booking => booking.DepartureDate);
                table.EnablePaging(paging => paging.PageSize = 10);
            });
        });

        resource.AllowCreate(create =>
        {
            create.UseFactory(() => new Booking { DepartureDate = DateOnly.FromDateTime(DateTime.Today) });
            create.Fields(fields =>
            {
                // The foreign key takes its items, and its "Customer" label, from the Customer resource
                fields.Add(booking => booking.CustomerId).UseLookupSheetEditor(lookup => lookup.EnableCreate());
                fields.Add(booking => booking.Destination);
                fields.Add(booking => booking.DepartureDate);
            });
        });
        resource.AllowEdit(edit => edit.Fields(fields =>
        {
            fields.AddDisplayField(booking => booking.Reference);
            fields.Add(booking => booking.Destination);
            fields.Add(booking => booking.Status);
        }));
        resource.AllowDelete();
    });
});
```

## Organising the configuration

Start in `Program.cs`. When it grows past a few resources, move each resource into an extension method in its own file under `Admin/`, next to that resource's form models and handlers, and have one `AddResources` method call them. `Program.cs` keeps the panel-wide settings: authorization, branding, stylesheets and sidebar. Plain extension methods are all this needs; there is no resource configuration interface or assembly scanning.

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
            resource.SidebarItem(item => item.Group = "Operations");
            // index, forms, view and delete as above
        });
}
```

Resources and sidebar links without an `Order` appear in the sidebar in the order they're registered, so the order of the calls in `AddResources` is the sidebar order. Moving a resource keeps its configuration unchanged; don't rewrite it while moving it.

## Add a resource: checklist

```
- [ ] AddEfCoreResource<TEntity> (the DbContext that maps it is found), or AddResource<T> + UseDataSource + UseKey
- [ ] Index columns (they start empty), with Title where the property name reads badly
- [ ] Search/scopes/sort/paging as needed (EF: predicates in EnableSearch and scopes.Add)
- [ ] AllowCreate/AllowEdit with Fields; register each foreign key's related type as a resource (EF Core forms then give it a lookup sheet), or use UseItems
- [ ] UseFactory for defaults (dates, generated references) instead of hidden fields
- [ ] AllowView with at least one field, if a detail page is wanted
- [ ] AllowDelete, if wanted
- [ ] Sidebar group/order/icon (icons on every item in the group, or none), and RequireAuthorization if it differs from the panel's
```

## Namespaces

| Namespace | Package | Contains |
| --- | --- | --- |
| `StellarAdmin` | StellarAdmin | `AddStellarAdmin`, `MapStellarAdmin`, `StellarAdminLayouts`, `EnvironmentIndicator`, `EnvironmentColor` |
| `StellarAdmin.EntityFrameworkCore` | StellarAdmin.EntityFrameworkCore | `AddEfCoreResource`, `IEfCoreDataLayoutHandler<TEntity, TItem>`, and the EF `UseItems<TEntity>` overloads on editors for types that aren't resources |
| `StellarAdmin.Resources.Editors` | StellarAdmin | Editors, `ChoiceItem`, `ItemMedia`, `LookupSource` |
| `StellarAdmin.Resources.Displays` | StellarAdmin | Displays such as `NumberDisplay`, `BadgeDisplay`, `FieldDisplay` |
| `StellarAdmin.Resources.Builders` | StellarAdmin | Builder types, for helper methods such as `void BookingFields(ResourceFieldsBuilder<Booking> fields)` |
| `StellarAdmin.Resources` | StellarAdmin | Data source and handler interfaces, `ResourceOperationResult`, `ResourceDataLayoutModel<TItem>`, `InlineCreatePosition`, `InlineAddButton`, the `ResourceCard*` enums |
| `StellarAdmin.Resources.Options` | StellarAdmin | Resolved options such as `ResourceOptions<T>` and `FormFieldOptions`, for post-configuration |
| `StellarAdmin.Sidebar` | StellarAdmin | `SidebarLinkTarget`, `BrandingLogo`, `UserMenuItem` |
| `StellarAdmin.Areas.StellarAdmin.ViewModels` | StellarAdmin | Page view models for overrides (`ResourceIndexPageViewModel<T>`) |
| `StellarAdmin.UI` | StellarAdmin.UI | Shared enums: `FormSectionLayout`, `BadgeVariant`, `FieldOrientation`, `DetailsOrientation`, `DisplayFieldOrientation`, `DetailsVariant`, `RadioGroupFlow`, `SelectPresentation`, `SelectFilter`, `SliderMarkLabels` |

## Common mistakes

These come from agents building real tasks without this skill. Each compiled or looked plausible and was wrong.

- **Never hand-write create, edit or list pages** (Razor Pages, controllers, `AddController` into the admin area). Use `AllowCreate`/`AllowEdit` with fields and editors; override a generated page only to add to it.
- **A foreign key needs its related resource.** On an EF Core entity form, `fields.Add(b => b.CustomerId)` gets a lookup sheet only when `Customer` is registered as a resource; otherwise it renders a number box. Use `UseNativeSelectEditor()` or `UseSelectEditor()` for a short list, or `UseLookupSheetEditor(...)` for its settings. A form model has no foreign key to follow: give it an editor with `UseResource<Customer>()`. Use EF `UseItems<TEntity>(value, title)` only for a related type that isn't a resource ([relationships](references/relationships.md)).
- **Long text needs a textarea or rich text editor.** A `string` without `[DataType]` renders a single-line input. Use `TextareaEditor` for long plain text and `RichTextEditor` for values that hold HTML, which the seed data or the app's `Html.Raw` views show ([editors](references/editors.md#which-editor)).
- **EF search and scopes take predicates.** `index.EnableSearch(term => entity => ...)` requires the predicate factory. Scopes filter through the third argument: `scopes.Add("pending", "Pending", b => b.Status == BookingStatus.Pending)`. The id is only the URL value; putting filter text in it filters nothing.
- **`Add(selector, callback)` returns the parent builder, not the field.** `fields.Add(b => b.CustomerId, f => f.Title = "Customer").UseLookupSheetEditor()` doesn't compile. Configure everything inside the callback (`f => { f.Title = "Customer"; f.UseLookupSheetEditor(...); }`) or use `fields.Add(b => b.CustomerId).UseLookupSheetEditor(...)`. The same holds for columns, sections and display fields.
- **A table's `PageSize` must be in `PageSizes`** (default 10, 25, 50, 100), or the panel adds it and logs a configuration problem. Set both for other sizes. Cards have only `PageSize`.
- **Only the callback overloads of `Allow*` chain.** `AllowCreate(create => ...)` returns the resource builder, so `.AllowEdit(...)` can follow it. `AllowCreate()` without a callback returns the create page's builder, so `resource.AllowCreate().AllowEdit()` doesn't compile.
- **`AllowView` needs fields.** `AllowView()` without `view.Fields(...)` leaves the resource without a view page.
- **`ChoiceEditor` is abstract.** Use `NativeSelectEditor`, `SelectEditor`, `RadioGroupEditor`, `CheckboxGroupEditor`, `SegmentedControlEditor` or `ToggleGroupEditor`.
- **Index cells use `DisplayTemplates/Compact/`**, not `DisplayTemplates/`. A custom display or `[UIHint]` used in a column needs `DisplayTemplates/Compact/{TemplateName}.cshtml`; the same display on a form or view page needs `DisplayTemplates/{TemplateName}.cshtml` ([columns](references/columns.md)).
- **`BadgeDisplay` has one variant for every value.** A badge whose style depends on the value needs a custom display and template.
- **A collection of entities needs `BadgeDisplay`.** A column or display field on a navigation such as `tour => tour.Destinations` is left out unless it uses `BadgeDisplay`, which names each record by its resource's title. A related entity (`tour => tour.Guide`) shows its title. When the related type isn't a registered resource, both are left out, since each entity would show its type name: use `badge.UseText<Destination>(destination => destination.Name)`, or show one of its properties (`tour => tour.Guide!.Name`) ([relationships](references/relationships.md#showing-related-values)).
- **App views in the admin area need their own `_ViewImports.cshtml`.** Create `Areas/StellarAdmin/Views/_ViewImports.cshtml` with `@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers`, `@addTagHelper *, StellarAdmin.UI` and `@addTagHelper *, StellarAdmin`. Without it `<sa-index-page>` renders as literal text and the page looks empty, with no error.
- **Override models are in `StellarAdmin.Areas.StellarAdmin.ViewModels`.** A resource's own index view uses `ResourceIndexPageViewModel<T>`. A shared index view overridden for every resource uses `IResourceIndexPageViewModel`.
- **Style admin and host pages with `sa-*` components**, not Tailwind utilities: the shipped CSS contains only the classes its components use, so `p-4`, `text-gray-700` and similar render unstyled. Use `sa-page-container`, `sa-page-header`, `sa-card`, `sa-table`, `sa-alert` and friends (stellar-admin-ui skill).
- **The user menu needs ASP.NET Core authentication.** It shows only for a signed-in user, from their claims; an app without authentication, or an anonymous request, has no user menu. Don't build a placeholder menu in a view override.
- **Log out signs out of the default authenticate scheme only.** With several schemes (a cookie and OpenID Connect, or Identity's external cookie), add them in order with `menu.Logout(logout => logout.AddAuthenticationScheme(...))`, or point the item at Identity UI's logout with `logout.Path = "~/Identity/Account/Logout"` ([sidebar](references/sidebar.md#log-out)).
- **Host pages join the admin layout with `Layout = StellarAdminLayouts.Default`** and protect themselves with `[Authorize]`; a sidebar link's `RequireAuthorization` only hides the link ([sidebar](references/sidebar.md)).
- **Values that are never edited are display fields.** Use `AddDisplayField`/`AddDetails`. `ReadOnly()` and `Disabled()` keep an editable field's editor; a `ReadOnly` condition is decided as the form renders, not live in the browser ([fields](references/fields.md#read-only-and-disabled-editable-fields)).
- **New `DateOnly`/`DateTime` fields default to 0001-01-01**, and generated values (references, codes) don't come from hidden fields: set both in `create.UseFactory(() => new Booking { ... })`.
- **EF `Contains` is case-sensitive on SQLite** (and on case-sensitive collations). Lower-case both sides in search predicates when that matters: `b.Reference.ToLower().Contains(term.ToLower())`.
- **Labels default to the property name split into words** (`DepartureDate` reads "Departure Date") on forms, view pages and index headers alike. Set `[Display(Name = "Departure date")]` on the model, or the field's `Title`, for other wording. A foreign key whose editor takes its items from a resource is labelled with that resource's singular label ("Customer"). Validation messages name a field by its label.
- **Enum values in Razor attributes are fully qualified**: `variant="BadgeVariant.Destructive"`, `width="PageContainerWidth.Full"`.
- **Configuration problems are reported, not thrown.** The panel works around configuration mistakes instead of failing: in Development a "Configuration problems" pill at the bottom of every admin page lists them, and every environment logs them as warnings from `StellarAdmin.Configuration`. When they are reported, fix every listed problem; a missing `_ViewImports` fails silently and isn't listed ([configuration problems](references/configuration-problems.md)).

## Not supported

Say so rather than inventing an API:

- Custom row or page actions and bulk actions (row actions are view, edit and delete).
- Index filters other than scope tabs.
- Built-in board, map or calendar layouts (build them as partial views with `AddPartial`).
- Changing the user menu's "Log out" text, and hiding user menu items by authorization (replace `_SidebarUserMenu.cshtml` for either).
- Form tabs and wizards.
- File upload editors other than images (`ImageEditor`, and images in `RichTextEditor`), and deleting replaced or removed images: StellarAdmin never deletes them, so the app cleans up files no record references.
- Making a field read-only or disabled as other fields change in the browser (a `ReadOnly` condition is decided as the form renders, and `Disabled()` takes no condition).
- Save hooks on custom data sources (use a custom create or edit handler), and delete or list hooks. EF Core resources have create and edit [form events](references/forms.md#ef-core-form-events).
- Search and scope predicates for non-EF data sources (the data source reads `ResourceListRequest.Search` and `Scope`).
- Displays with handlers in index columns (the column keeps its default display).
- Localization through `IStringLocalizer` (labels come from `ConfigureResourceLabels` delegates).
- Per-action authorization (requirements apply to the panel, a resource or a link).
- Global record search (the command palette searches navigation only).
