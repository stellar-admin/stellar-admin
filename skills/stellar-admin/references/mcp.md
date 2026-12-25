# MCP server (`StellarAdmin.Mcp` and `StellarAdmin.Mcp.EntityFrameworkCore`)

`StellarAdmin.Mcp` hosts the Streamable HTTP Model Context Protocol (MCP) server and staged Approvals UI, and `StellarAdmin.Mcp.EntityFrameworkCore` exposes registered Entity Framework Core resources over that endpoint. Resources are not exposed until you opt them in with `EnableMcp()`, and every opted-in resource is read-only until you explicitly enable `AllowCreate`, `AllowEdit` or `AllowDelete`.

Install package `StellarAdmin.Mcp.EntityFrameworkCore` alongside `StellarAdmin` and `StellarAdmin.EntityFrameworkCore` (it brings in `StellarAdmin.Mcp` transitively). Install `StellarAdmin.Mcp` alone when you do not use Entity Framework Core.

## Register and map

```csharp
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;
using StellarAdmin.Mcp.EntityFrameworkCore;

builder.Services.AddStellarAdmin(admin =>
{
    admin.AddMcp(mcp =>
    {
        mcp.ServerName = "Voyager Travel Admin";
        mcp.ServerVersion = "1.0.0";
        mcp.Instructions = "Prefer the active scope when listing accommodations.";
        mcp.DefaultPageSize = 25;       // default 25
        mcp.MaxPageSize = 100;          // default 100
        mcp.ReadOnly = false;           // set true to disable all write tools server-wide
        mcp.EnableApprovalsUi = true;   // default true; adds Approvals Inbox & Review pages
        mcp.ApprovalsSidebarGroup = "Operations";
        mcp.DefaultApprovalExpiration = TimeSpan.FromHours(24);
        mcp.ResolveClient = ctx => ctx.User.FindFirst("client_id")?.Value;
    });

    admin.AddEfCoreResource<Accommodation>(resource =>
    {
        resource.UseTitle(a => a.Name);
        resource.EnableMcp(mcp =>
        {
            mcp.Description = "Partner hotels and villas.";
            mcp.DefaultSortBy(a => a.Name);
            mcp.Fields(f =>
            {
                f.AddAll().Exclude(a => a.InternalNotes);
                f.Configure(a => a.Description, o => { o.Filterable = false; o.Sortable = false; });
                f.Configure(a => a.NightlyRate, o => o.Description = "Base nightly rate in USD.");
            });
        });
    });
});

var app = builder.Build();
app.MapStellarAdmin();
app.MapStellarAdminMcp("/admin/mcp")       // default pattern is "/admin/mcp"
    .RequireAuthorization("McpAgent");     // returns IEndpointConventionBuilder
```

## Exposing resources, search, scopes and writes

- Calling `resource.EnableMcp()` with no callback exposes all scalar properties as read-only, filterable and sortable.
- **Filter operators** are derived automatically from CLR types: `string` (`eq`, `neq`, `contains`, `startsWith`, `endsWith`, `in`); numeric/date/time (`eq`, `neq`, `gt`, `gte`, `lt`, `lte`, `in`); enum/`Guid` (`eq`, `neq`, `in`); `bool` (`eq`, `neq`); nullable types also allow `isNull`.
- **Search and scopes** configured at the resource level (`resource.EnableSearch`, `resource.EnableScopes`) are inherited automatically by MCP. Override them with `mcp.EnableSearch(...)` / `mcp.EnableScopes(...)` or turn them off with `mcp.DisableSearch()` / `mcp.DisableScopes()`.
- **Write operations** are opt-in per operation (`mcp.AllowCreate(...)`, `mcp.AllowEdit(...)`, `mcp.AllowDelete(...)`). `AllowCreate` and `AllowEdit` require a writable field allow-list via `Fields(...)` (`Add`, `AddAll().Exclude(...)`, `Configure` with `Description` and `Required`). `update_record` uses JSON patch semantics (omitted fields stay unchanged).
- **DataAnnotations, validation and lifecycle events** are shared: DataAnnotations inform `describe_resource` schemas, validation and approval diffs; registered `IResourceValidator<T>` runs on every create/update; resource lifecycle events (`OnCreating`/`OnCreated`/`OnUpdating`/`OnUpdated`/`OnDeleting`/`OnDeleted`) and operation-level `Events(...)` run when mutations apply (not during approval staging dry-runs).

## Staged approvals

Stage mutations for human review in the admin panel's Approvals Inbox and Review page (rendered with `<sa-diff>`):

```csharp
mcp.AllowEdit(edit =>
{
    edit.Fields(f => f.Add(a => a.NightlyRate).Add(a => a.IsActive));
    edit.RequireReason = true;
    edit.RequireApprovalWhen(ctx =>
        ctx.IsFieldModified(a => a.NightlyRate)
        && ctx.Proposed.NightlyRate > ctx.Original.NightlyRate * 1.20m);
    edit.ApprovalExpiration = TimeSpan.FromHours(12);
    edit.ApprovalSummary = ctx => $"Raise rate for {ctx.Original.Name} to {ctx.Proposed.NightlyRate:C}";
});

mcp.AllowDelete(delete =>
{
    delete.RequireApproval = true;
    delete.RequireReason = true;
});
```

- Context types: `McpCreateApprovalContext<T>` (`User`, `Proposed`, `ProvidedFields`, `Reason`, `IsFieldProvided`), `McpEditApprovalContext<T>` (`User`, `Original`, `Proposed`, `ModifiedFields`, `Reason`, `IsFieldModified`), `McpDeleteApprovalContext<T>` (`User`, `Entity`, `Reason`).
- When staged, the tool returns `status: "pending_approval"` with `changeRequestId` and `reviewUrl`. Agents poll with `get_change_request` or withdraw with `cancel_change_request`.
- `AddMcp()` registers `InMemoryMcpApprovalStore` via `TryAddSingleton<IMcpApprovalStore, InMemoryMcpApprovalStore>()`. Register your own `IMcpApprovalStore` before `AddMcp()` for durable or multi-instance storage.
- The built-in Approvals UI inherits the admin panel's global `RequireAuthorization()` policy (per-resource reviewer checks and self-approval guards are not yet enforced automatically).

## Authentication and authorization

- `MapStellarAdminMcp()` is unsecured by default; chain `.RequireAuthorization(...)` for non-local environments. `StellarAdmin.Mcp` is auth-mechanism-agnostic and works with OAuth 2.1, JWT bearer tokens or API keys alongside cookie auth for the browser admin panel.
- For OAuth 2.1 Protected Resource Metadata (`/.well-known/oauth-protected-resource` + `401` `WWW-Authenticate` challenges), use `AddAuthentication().AddMcp(...)` from `ModelContextProtocol.AspNetCore.Authentication` together with a bearer scheme and a policy scheme forwarding `Authenticate`/`Forbid` to bearer and `Challenge` to `McpAuthenticationDefaults.AuthenticationScheme`.
- **Three-tier authorization**: `resource.RequireAuthorization(...)` applies to MCP automatically; `mcp.RequireAuthorization("Policy")` adds MCP-specific resource policies; `create`/`edit`/`delete.RequireAuthorization("Policy")` restricts individual write operations. Unauthorized resources and write tools are hidden from `list_resources`, `describe_resource` and `tools/list`.
- Client attribution on staged approvals resolves via `mcp.ResolveClient(httpContext)` -> MCP `ClientInfo` -> HTTP `User-Agent`.

## Built-in MCP tools

`list_resources`, `describe_resource`, `list_records`, `get_record`, plus (when authorized and enabled) `create_record`, `update_record`, `delete_record`, `get_change_request`, `cancel_change_request`.
