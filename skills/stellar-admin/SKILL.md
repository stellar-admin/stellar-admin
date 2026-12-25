---
name: stellar-admin
license: MIT
description: >-
  Configure StellarAdmin admin panels in ASP.NET Core: resources (EF Core or
  custom data sources), index pages (columns, search, scopes, sorting, paging,
  row details, cards, switchable data layouts, inline editing), custom actions,
  forms (fields, layout, editors, lookups, EF Core form events, displays), view
  pages, record summaries, widgets, sidebar, branding, environment indicator,
  authorization, MCP server (AI agent read/write tools and staged approvals),
  view overrides and configuration problems. Use for AddStellarAdmin,
  AddEfCoreResource, AddResource, AddMcp, EnableMcp or Areas/StellarAdmin.
  Initial install is stellar-admin-setup, sa-* markup is stellar-admin-ui, and
  theme files are stellar-admin-theme.
metadata:
  author: StellarAdmin
  internal: true
---

# Building admin panels with StellarAdmin

StellarAdmin generates index, create, edit, view and delete pages for each registered **resource** from fluent C# inside `builder.Services.AddStellarAdmin(admin => ...)`. Write Razor only to override a page, add a template, or host a page in the admin layout.

Not installed yet? Use **stellar-admin-setup**. For `sa-*` markup use **stellar-admin-ui**, and for themes use **stellar-admin-theme** (`npx skills add stellar-admin/skills --skill <name>`).

## Version compatibility

This skill is published alongside a StellarAdmin release and may describe APIs newer than an older installed package. Check the installed `StellarAdmin` NuGet package version (including `Directory.Packages.props`) first. If an API is missing, verify it against the package's XML documentation or inspect the assembly before editing. Installing the skill does not update packages.

## Where to look

| Task | API | Reference |
| --- | --- | --- |
| Resources, slugs, labels, CRUD, custom sources, layout | `AddEfCoreResource`, `AddResource`, `Allow*`, `UseDataSource` | [resources](references/resources.md) |
| Index: search, scopes, sort, paging, row details | `Index`, `EnableSearch`, `EnableScopes`, `EnableRowDetails` | [index-pages](references/index-pages.md) |
| Cards: image, title, badge, stats, fields, sort, paging | `AddCards`, `Card`, `Stats`, `ResourceCardArrangement` | [cards](references/cards.md) |
| Switchable tables, cards, partials, handler layouts | `AddTable`, `AddCards`, `AddPartial`, `IEfCoreDataLayoutHandler` | [layouts](references/layouts.md) |
| Table columns: titles, sorting, displays, alignment, groups | `Columns`, `Sortable`, `UseDisplay`, `AddGroup` | [columns](references/columns.md) |
| Create/edit forms, layout, conversion, validation, EF events | `AllowCreate`, `AllowEdit`, `HasConversion`, `IResourceValidator`, `Events` | [forms](references/forms.md), [validation](references/forms.md#validation), [events](references/forms.md#ef-core-form-events) |
| Inline editing and adding rows in index tables | `EnableInlineEditing`, `EnableInlineCreate`, `EditsField` | [inline-editing](references/inline-editing.md) |
| Display fields, built-in displays, read-only/disabled | `AddDisplayField`, `AddDetails`, `UseDisplay`, `ReadOnly` | [fields](references/fields.md) |
| Editors: choices, lists, images, icons, rich text, custom | `Use…Editor`, `ImageEditor`, `IconEditor`, `RichTextEditor` | [editors](references/editors.md) |
| FKs, lookups, cascading items, many-to-many, related values | `UseTitle`, `Reference`, `UseResource<T>`, `DependsOn` | [relationships](references/relationships.md) |
| View pages and record summaries under view/edit titles | `AllowView`, `Summary`, `AddText`, `SeparateItems` | [view-pages](references/view-pages.md), [summary](references/view-pages.md#record-summary) |
| Custom resource and record actions, confirmations, modal forms | `Actions`, `AddAction`, `AddRecordAction`, `ResourceActionResult` | [actions](references/actions.md) |
| Sidebar, branding, logo, user menu, logout, host pages | `SidebarItem`, `ConfigureBranding`, `ConfigureUserMenu`, `StellarAdminLayouts` | [sidebar](references/sidebar.md) |
| Authorization for panel, resources, links, widgets | `RequireAuthorization` | [authorization](references/authorization.md) |
| MCP server: AI agent tools, staged approvals, OAuth | `AddMcp`, `MapStellarAdminMcp`, `EnableMcp`, `IMcpApprovalStore` | [mcp](references/mcp.md) |
| Widgets on home, index, view, create, edit pages | `Widgets`, `IWidgetHandler<T>`, `Parameters`, `[WidgetInput]` | [widgets](references/widgets.md) |
| Configuration problems, Development pill, logs, tests | `ConfigureDiagnostics`, `ShowIndicator`, `ThrowOnProblems` | [configuration-problems](references/configuration-problems.md) |
| Overrides, home page, environment indicator, labels, UI | `sa-index-page`, `EnableEnvironmentIndicator`, `ConfigureResourceLabels`, `ConfigureUI` | [customization](references/customization.md), [UI](references/customization.md#configure-stellaradminui) |

## A complete resource

```csharp
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Resources.Displays;

builder.Services.AddStellarAdmin(admin =>
{
    admin.RequireAuthorization();
    admin.AddEfCoreResource<Customer>(r => r.Index(i => i.AddTable("customers", t => t.Columns(c => c.Add(x => x.Name)))));

    admin.AddEfCoreResource<Booking>(r =>
    {
        r.SidebarItem(s => { s.Group = "Sales"; s.Order = 1; s.Icon = "plane"; });
        r.Index(i =>
        {
            i.EnableSearch(t => b => b.Reference.Contains(t) || b.Customer!.Name.Contains(t));
            i.AddTable("bookings", t =>
            {
                t.Columns(c =>
                {
                    c.Add(b => b.Reference);
                    c.Add(b => b.Customer);   // Customer's title
                    c.Add(b => b.Total, col => { col.Sortable(); col.UseDisplay<NumberDisplay>(n => n.Format = "C"); });
                });
                t.EnablePaging(p => p.PageSize = 10);
            });
        });
        r.AllowCreate(c => c.Fields(f => { f.Add(b => b.CustomerId); f.Add(b => b.Destination); }));
        r.AllowEdit(e => e.Fields(f => { f.AddDisplayField(b => b.Reference); f.Add(b => b.Status); }));
        r.AllowDelete();
    });
});
```

When `Program.cs` grows, split resources into extension methods under `Admin/` ([organising the configuration](references/resources.md#organising-the-configuration)).

## Add a resource: checklist

```
- [ ] AddEfCoreResource<TEntity> (DbContext found automatically) or AddResource<T> + UseDataSource + UseKey
- [ ] Index columns (start empty), search/scopes/sort/paging (EF Core needs predicates)
- [ ] AllowCreate/AllowEdit with Fields (register FK types as resources, or use UseItems)
- [ ] UseFactory for defaults (dates, generated codes) instead of hidden fields
- [ ] AllowView (at least one field) and AllowDelete, if wanted
- [ ] Sidebar group, order and icon (Lucide by default, give every item in a group an icon or none) and per-resource RequireAuthorization if needed
- [ ] Build, run the app, open or request the resource pages, and fix any StellarAdmin.Configuration problems logged or shown in the Development pill
```

## Namespaces

| Namespace | Package | Contains |
| --- | --- | --- |
| `StellarAdmin` | StellarAdmin | `AddStellarAdmin`, `MapStellarAdmin`, `StellarAdminLayouts`, `EnvironmentIndicator`, `EnvironmentColor` |
| `StellarAdmin.EntityFrameworkCore` | StellarAdmin.EntityFrameworkCore | `AddEfCoreResource`, `IEfCoreDataLayoutHandler`, `EfCoreResourceEvents`, `EfCoreDeleteEvents`, `EfCoreQueryKind`, EF `UseItems<TEntity>` |
| `StellarAdmin.Mcp` | StellarAdmin.Mcp | `AddMcp`, `MapStellarAdminMcp`, `IMcpApprovalStore`, `InMemoryMcpApprovalStore`, `McpChangeRequest`, `McpFieldDiff`, `McpApprovalStatus` |
| `StellarAdmin.Mcp.EntityFrameworkCore` | StellarAdmin.Mcp.EntityFrameworkCore | `EnableMcp` (on `EfCoreResourceBuilder<TEntity>`), `EfCoreResourceMcpBuilder<TEntity>`, `EfCoreMcpCreateBuilder<TEntity>`, `EfCoreMcpEditBuilder<TEntity>`, `EfCoreMcpDeleteBuilder<TEntity>` |
| `StellarAdmin.Resources` | StellarAdmin | Data source/handler interfaces, `IResourceValidator<T>`, `ResourceValidationContext<T>`, `ResourceValidationOperation`, `ResourceOperationResult`, `IResourceActionHandler`, `IRecordActionHandler<T>`, `ResourceActionResult`, `ResourceActionDisplay`, `ResourceActionPlacement`, `RecordActionPlacement`, `IRichTextSanitizer`, `InlineRowAfterSave`, `InlineCreatePosition`, `ResourceCard*` |
| `StellarAdmin.Resources.Editors` / `.Displays` / `.Builders` | StellarAdmin | Editors (`ChoiceItem`, `LookupSource`), displays (`NumberDisplay`, `BadgeDisplay`), builders |
| `StellarAdmin.Sidebar` | StellarAdmin | `SidebarLinkTarget`, `BrandingLogo`, `UserMenuItem` |
| `StellarAdmin.Widgets` | StellarAdmin | `IWidgetHandler<TModel>`, `WidgetPlacement`, `[WidgetInput]`, `WidgetLoadContext`, `IndexWidgetContext`, `RecordWidgetContext` |
| `StellarAdmin.UI` | StellarAdmin.UI | `FormSectionLayout`, `PageContainerWidth`, `BadgeVariant`, `FieldOrientation`, `DataGridColumnAlign`, `DataGridRowDetail*` |

Post-configuration options are in `StellarAdmin.Resources.Options`, and override view models (`ResourceIndexPageViewModel<T>`) are in `StellarAdmin.Areas.StellarAdmin.ViewModels`.

## Common mistakes

- **Never hand-write CRUD pages or Tailwind classes.** Use `AllowCreate`/`AllowEdit`/`AllowView` and override pages only to add content. Style admin/host pages with `sa-*` components (`stellar-admin-ui`), since shipped CSS only has component classes.
- **Register related types as resources for FKs and navigations.** EF forms render `CustomerId` as a lookup select only when `Customer` is a resource (else a number box). Form models need `UseResource<Customer>()`, non-resources need `UseItems`, and entity collections need `BadgeDisplay` ([relationships](references/relationships.md)).
- **Pick text and choice editors explicitly.** Strings without `[DataType]` render single-line inputs (use `TextareaEditor`/`RichTextEditor`). `ChoiceEditor` is abstract: use `NativeSelectEditor`, `SelectEditor`, `RadioGroupEditor`, `CheckboxGroupEditor`, `SegmentedControlEditor` or `ToggleGroupEditor` ([editors](references/editors.md#which-editor)).
- **EF search/scopes need predicates, and SQLite `Contains` is case-sensitive.** Pass `term => e => ...` to `EnableSearch` (lower-case both sides on SQLite) and a third predicate to `scopes.Add`. The scope `id` is only the URL value ([index-pages](references/index-pages.md)).
- **Builder chaining.** `Add(selector, callback)` returns the parent builder, so configure inside the callback or omit it. Only callback overloads of `Allow*` return the resource builder.
- **`AllowView` needs fields, and `PageSize` must be in `PageSizes`.** `AllowView()` without `view.Fields(...)` disables the view page. A table `PageSize` outside `PageSizes` (default 10, 25, 50, 100) logs a problem.
- **Compact templates and per-value badges.** Cells/summaries use `DisplayTemplates/Compact/{Name}.cshtml`, forms/views use `DisplayTemplates/{Name}.cshtml`. `BadgeDisplay` uses one variant, so per-value styling needs a custom display ([columns](references/columns.md)).
- **Admin area views need `_ViewImports.cshtml`.** Register `Microsoft.AspNetCore.Mvc.TagHelpers`, `StellarAdmin.UI` and `StellarAdmin` in `Areas/StellarAdmin/Views/_ViewImports.cshtml`, or `<sa-*>` renders literally. Override models are in `StellarAdmin.Areas.StellarAdmin.ViewModels`, and Razor enum attributes must be fully qualified.
- **Auth drives user menu, logout and host pages.** The user menu shows only for signed-in users, logout signs out of the default authenticate scheme unless configured otherwise, and host pages (`Layout = StellarAdminLayouts.Default`) still need `[Authorize]` ([sidebar](references/sidebar.md)).
- **Display fields vs inputs and `UseFactory` defaults.** Use `AddDisplayField`/`AddDetails` for unedited values (`ReadOnly()`/`Disabled()` keep the editor, and `ReadOnly(predicate)` runs at render time). Set default dates (`0001-01-01` otherwise) and generated codes in `create.UseFactory(...)` ([fields](references/fields.md#read-only-and-disabled-editable-fields)).
- **Inferred labels.** `DepartureDate` reads "Departure Date" (override via `[Display(Name)]`/`Title`), and a resource-backed FK uses that resource's singular label.
- **Configuration problems are reported, not thrown.** Invalid config is worked around, logged under `StellarAdmin.Configuration` and listed in the Development pill. Run the app and check the logs (not just `dotnet build`), and fix every listed problem. Missing `_ViewImports.cshtml` fails silently ([configuration-problems](references/configuration-problems.md)).

## Not supported

Say so rather than inventing an API:

- Bulk / batch actions on multiple selected rows (custom resource actions and single-record actions are supported; see [actions](references/actions.md)).
- Index filters other than scopes.
- Built-in board, map or calendar data layouts (use `AddPartial`).
- Changing the user menu's "Log out" text or per-item auth (override `_SidebarUserMenu.cshtml`).
- Form tabs and wizards.
- Non-image uploads (`ImageEditor`/`RichTextEditor` images only) and automatic cleanup of replaced/removed images.
- Client-side dynamic `ReadOnly`/`Disabled` (`ReadOnly(predicate)` runs at render time).
- Save hooks on custom data sources (use a custom handler). EF Core resources have [query events](references/resources.md#ef-core-query-events), [form events](references/forms.md#ef-core-form-events) and [delete events](references/resources.md#delete).
- Search/scope predicates for non-EF sources (read `ResourceListRequest.Search` and `Scope`).
- Displays with handlers in index columns or cards (the column or card value keeps its default display).
- Localization via `IStringLocalizer` (use `ConfigureResourceLabels`).
- Per-operation CRUD authorization (for example, everyone can view but only managers can delete; custom actions do support per-action `RequireAuthorization`).
- Global record search (command palette searches navigation only).
