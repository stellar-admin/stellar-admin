# Authorization

The admin panel is open to everyone until you require authorization. Requirements can be set on the whole panel, on a resource, on a widget and on a sidebar link, and they accumulate: a user must satisfy every requirement that applies.

```csharp
builder.Services.AddStellarAdmin(admin =>
{
    admin.RequireAuthorization();                                    // every panel page: signed-in users

    admin.AddEfCoreResource<Customer>(resource => { /* any signed-in user */ });

    admin.AddEfCoreResource<Booking>(resource =>
    {
        resource.RequireAuthorization(policy => policy.RequireRole("Sales"));   // and the Sales role
    });

    admin.ConfigureSidebar(sidebar =>
    {
        sidebar.AddLink("Departures this week", SidebarLinkTarget.Page("/Admin/Departures"), link =>
            link.RequireAuthorization(policy => policy.RequireRole("Sales")));      // hides the link only
    });
});
```

## Where requirements apply

| Call | Protects | Sidebar |
| --- | --- | --- |
| `admin.RequireAuthorization(...)` | Every admin panel route | — |
| `app.MapStellarAdmin().RequireAuthorization(...)` | Every admin panel route (endpoint convention) | — |
| `resource.RequireAuthorization(...)` | Every endpoint of the resource: index, create, edit, view, delete, custom actions, inline rows, row details, lookups, lookup remote sheet, image uploads, dependent fields, and resource widgets | Hides the resource's item |
| `action.RequireAuthorization(...)` | That custom resource or record action's `GET` and `POST` endpoints (on top of the panel's and resource's requirements) | — |
| `widget.RequireAuthorization(...)` | The widget and its loading endpoint (on the home page or a resource page) | — |
| `link.RequireAuthorization(...)` | **Nothing**: the destination is outside the panel | Hides the link |
| `[Authorize]` on a host page or controller | That page | — |

All `RequireAuthorization` methods (panel, resource, custom action, widget and sidebar link) take the same five overloads as endpoint `RequireAuthorization`: none (any authenticated user), policy names (`"Sales"`), an `AuthorizationPolicy`, `IAuthorizeData` (`new AuthorizeAttribute { Roles = "Admin" }`) or a policy-builder callback (`policy => policy.RequireRole("Sales")`). A policy name must be registered with `AddAuthorization(options => options.AddPolicy(...))`. A role check needs no registered policy when written as a callback.

## Requirements

- Requirements are endpoint metadata applied by `MapStellarAdmin`, so the app needs authorization middleware (`UseAuthorization`, after `UseRouting`). `WebApplication` adds the authentication middleware itself when authentication is registered. Only an app that orders its middleware explicitly, for example with `UseCors`, calls `UseAuthentication` before `UseAuthorization`.
- Anonymous users get the authentication challenge, and signed-in users who fail get the forbidden response. With cookie authentication both are redirects, to `LoginPath` and `AccessDeniedPath` (`/Account/Login`, `/Account/AccessDenied` by default). Make sure those pages exist.
- Widgets check their own requirements on top of the panel's (and the resource's, for resource widgets). A user who doesn't meet a widget's requirements doesn't see the widget on the page, and requesting its endpoint directly returns 404 ([widgets](widgets.md#widget-settings)).
- `resource.SidebarItem(item => item.Visible = false)` hides an item but leaves its pages reachable.
- Built-in CRUD operations have no per-operation rules (for example, everyone can view but only managers can delete). To restrict a built-in CRUD operation, leave it disabled for that resource, or enforce the rule in a custom handler or data source and return `ValidationFailed`. Custom actions configured with `resource.Actions(...)` do support per-action `RequireAuthorization(...)` ([actions](actions.md#visibility-and-authorization)).
- Scopes are not access control. Restrict which records a user can see with EF global query filters or a custom data source.

## Signing out

The sidebar's user menu shows the signed-in user from their claims and ends with a log out item, which posts to the panel's logout endpoint (`/stellaradmin/logout`, protected by an antiforgery token and the panel's own requirements). Without configured schemes it signs out of the default authenticate scheme. An app that signs in through several schemes lists them in sign-out order, local cookies first and OpenID Connect last. See [log out](sidebar.md#log-out) in the sidebar reference, which also covers the claims the menu reads.

## What correct protection looks like

A user without the role is refused `/stellaradmin/{slug}` and the host page when requesting them directly (403, or a redirect to the access-denied path with cookie authentication), and the sidebar doesn't show them. A user with the role gets 200.
