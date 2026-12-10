---
name: stellar-admin-setup
license: MIT
description: >-
  Install the StellarAdmin admin panel into an ASP.NET Core app for the first
  time: NuGet packages, AddStellarAdmin, MapStellarAdmin, middleware order and
  what a working install looks like. Asks before adding starter resources,
  sign-in protection, branding or a theme. Use when adding StellarAdmin to a
  project or when a fresh install returns 404 at /stellaradmin, renders unstyled
  or shows raw sa-* tags. Day-to-day resource configuration, post-install
  Areas/StellarAdmin overrides and configuration diagnostics belong to the
  stellar-admin skill.
metadata:
  author: StellarAdmin
  internal: true
---

# Installing the StellarAdmin admin panel

StellarAdmin adds an admin panel to an ASP.NET Core app: list, create, edit, view and delete pages for your entities, generated from C# configuration in `Program.cs`. You do not write those pages. You register resources and configure them.

Installation itself is only the packages, `AddStellarAdmin` and `MapStellarAdmin`. Resources, protection, branding and a theme are the user's decisions: ask about them, and don't add any the user hasn't chosen.

After installation, the **stellar-admin** skill covers day-to-day resources, index pages, forms, editors, the sidebar, customization and diagnostics. If it isn't installed, suggest `npx skills add stellar-admin/skills --skill stellar-admin`.

## Version compatibility

This skill is published alongside a StellarAdmin release and may describe APIs newer than an older installed package. Check the installed `StellarAdmin` NuGet package version (including `Directory.Packages.props` when present) before applying examples. If an API in this guide is missing from the installed version, verify it against the package's XML documentation or inspect the assembly before editing. Installing the skill does not install or update packages.

## Checklist

Copy this list and tick it off:

```
- [ ] 1. Asked about resources, protection, name/logo and theme (skip what the request already says)
- [ ] 2. Packages referenced (StellarAdmin, plus StellarAdmin.EntityFrameworkCore for EF Core resources)
- [ ] 3. AddStellarAdmin() and app.MapStellarAdmin(), with static assets mapped
- [ ] 4. Chosen resources added, if any
- [ ] 5. Chosen protection added, if any
- [ ] 6. Chosen name, logo and theme added, if any
- [ ] 7. Built, verified by running the app and checking logs for StellarAdmin.Configuration problems, and reported what was configured and what was skipped
```

## 1. Ask first

Before changing files, ask the user in one message about each of these that their request doesn't already answer. Each one is optional, and "none" or "not now" is a valid answer:

- **Resources:** which entities to manage in the panel. When the app has a DbContext, list its entity types as candidates. Don't pick one for the user, and don't create entities or a DbContext to have something to show.
- **Protection:** only when the app has authentication. Offer any signed-in user, a role or policy (name the roles or policies the app already uses), or none for now. When the app has no authentication, don't ask and don't set it up. Tell the user the panel will be open to everyone.
- **Name and logo:** the name shown in the sidebar and browser title, and a logo if the app has one.
- **Theme:** the default look, or a theme file (the **stellar-admin-theme** skill writes one).

When the request settles everything, don't ask. When the user declines or says to just install it, do steps 2, 3 and 7 only.

## 2. Packages

The app must target .NET 10 or later.

```bash
dotnet add package StellarAdmin
dotnet add package StellarAdmin.EntityFrameworkCore   # only when resources come from an EF Core DbContext
```

`StellarAdmin` brings in `StellarAdmin.UI`, the component library the panel is built with. Don't install `StellarAdmin.UI` or call `AddStellarAdminUI()` separately. If you need custom icons, icon packs or UI defaults, use `admin.ConfigureUI(...)` inside `AddStellarAdmin` (see the `stellar-admin` skill's customization guidance). With central package management, add versions to `Directory.Packages.props` instead.

## 3. Register and map the panel

`AddStellarAdmin` registers MVC, the panel and the UI components. `builder.Services.AddStellarAdmin()` works without a callback when nothing is configured yet. A panel without resources is valid: it renders with an empty sidebar.

```csharp
using StellarAdmin;

builder.Services.AddStellarAdmin(admin =>
{
    // resources, protection and branding go here when chosen
});

var app = builder.Build();

app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();     // or app.UseStaticFiles() to serve the panel's CSS and scripts
app.MapStellarAdmin();     // serves the panel at /stellaradmin
app.MapRazorPages();       // the app's own endpoints, in any order relative to MapStellarAdmin
```

- Keep `UseAuthorization` after `UseRouting`. `WebApplication` adds the authentication middleware itself when authentication is registered (`AddAuthentication`, `AddIdentity` or `AddDefaultIdentity`), so don't add `app.UseAuthentication()`. An app that orders its middleware explicitly (for example with `UseCors`) already calls it before `UseAuthorization`.
- `MapStellarAdmin("/admin")` serves the panel under another path.
- Without static assets mapped, the panel renders as unstyled HTML.

## 4. Resources (when chosen)

Register each chosen EF Core entity inside `AddStellarAdmin` with `AddEfCoreResource<TEntity>`. StellarAdmin finds the registered `DbContext` that maps it.

```csharp
using StellarAdmin.EntityFrameworkCore;

builder.Services.AddStellarAdmin(admin =>
{
    admin.AddEfCoreResource<Customer>(resource =>
    {
        resource.Index(index => index.AddTable("customers", table => table.Columns(columns =>
        {
            columns.Add(customer => customer.Name);
            columns.Add(customer => customer.Email);
        })));
        resource.AllowCreate(create => create.Fields(fields => { fields.Add(c => c.Name); fields.Add(c => c.Email); }));
        resource.AllowEdit(edit => edit.Fields(fields => { fields.Add(c => c.Name); fields.Add(c => c.Email); }));
        resource.AllowDelete();
    });
});
```

- Register the `DbContext` with `AddDbContext` (any provider). Keys come from EF metadata (a single `int`, `long`, `Guid` or `string` property).
- Index columns start empty, and create, edit, view and delete stay off until `AllowCreate`, `AllowEdit`, `AllowView` and `AllowDelete` are called.
- Register a foreign key's related type as a resource so EF Core forms render a lookup select instead of a number input. Resource pages live at `/stellaradmin/{slug}` (kebab-case plural, e.g. `OrderItem` → `order-items`).
- For non-EF resources (`AddResource<T>` with `UseDataSource<TDataSource>()`), lookups and form options, see the `stellar-admin` skill.

## 5. Protection (when chosen)

The panel is open to everyone until you require authorization:

```csharp
builder.Services.AddStellarAdmin(admin =>
{
    admin.RequireAuthorization(policy => policy.RequireRole("Staff"));   // or RequireAuthorization() for any signed-in user
});
```

`RequireAuthorization` accepts no arguments, policy names, an `AuthorizationPolicy`, `IAuthorizeData` or a policy-builder callback (`app.MapStellarAdmin().RequireAuthorization("Staff")` works too). When the app has authentication, the sidebar footer shows the signed-in user with a log out item. For per-resource rules, custom login or access-denied paths, and multi-scheme or Identity UI logout, see the `stellar-admin` skill's authorization and sidebar guidance.

## 6. Name, logo and theme (when chosen)

By default the sidebar header, app header and browser title show the application name made readable (`Voyager.Web` becomes "Voyager Web"). To set branding or add a theme stylesheet:

```csharp
using StellarAdmin.Sidebar;

builder.Services.AddStellarAdmin(admin =>
{
    admin.ConfigureBranding(branding =>
    {
        branding.Title = "Voyager Travel";
        branding.Logo = BrandingLogo.Image("~/img/logo.svg");   // or BrandingLogo.Icon("compass"), or BrandingLogo.Wordmark(...)
    });
    admin.AddStylesheet("https://fonts.googleapis.com/css2?family=Lexend:wght@400..700&display=swap");
    admin.AddStylesheet("~/css/theme.css");
});
```

Stylesheets load after the panel's own in registration order, and `admin.AddScript("~/js/admin.js")` adds scripts the same way. The **stellar-admin-theme** skill writes theme files from a description or brand colours.

## 7. Report

Build and run the app, request the panel URL (and any added resource pages) to confirm HTTP 200, styled markup without literal `<sa-*>` tags, and no `StellarAdmin.Configuration` warnings or errors in the console log, and fix any reported problems before finishing. Then tell the user what was configured and what was skipped. When the panel has no protection, say plainly that anyone who can reach the app can use it. When no resources were added, say that the `stellar-admin` skill adds them later.

## What a working install looks like

Some configuration errors only show once a page is requested. On a working install, signed in if the panel is protected:

1. `/stellaradmin` returns 200 and is styled. In Development it shows a setup checklist of the steps the app hasn't configured yet. That's expected. Raw `<sa-...>` tags in the HTML mean a view is missing its `_ViewImports.cshtml` tag helper registrations (see the `stellar-admin` skill's customization guidance).
2. The sidebar header shows the app's name.
3. With resources: the sidebar lists each one, `/stellaradmin/{slug}` shows the data grid with the configured columns and records, and `/stellaradmin/{slug}/create` and `/stellaradmin/{slug}/edit/{key}` render and save for resources that allow them. Foreign keys show a list of related records, not a number box.
4. With protection: an anonymous request gets the challenge, a signed-in user without access is forbidden, an allowed user gets 200, and Log out in the sidebar footer signs them out.

Configuration mistakes don't fail requests. The panel repairs what it can, hides a resource it can't (its pages return 404, with a diagnostic page in Development), and reports each mistake as a configuration problem in the log under the `StellarAdmin.Configuration` category and in the panel in Development. See the `stellar-admin` skill's configuration-problems guidance.

## Troubleshooting

If a check fails, see [troubleshooting](references/troubleshooting.md) for symptoms and their causes.
