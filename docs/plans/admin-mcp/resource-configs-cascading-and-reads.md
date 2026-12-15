# Sample resource configurations: cascading rules and read scenarios

This companion document to [admin-mcp.md](../admin-mcp.md) illustrates how the cascading configuration model works across six read-focused scenarios.

## How cascading works

Configuration flows strictly downward from the shared domain level (`resource.*`) into two independent surfaces (`index.*` / UI actions for humans, and `mcp.*` for AI agents). Neither surface ever inherits from the other.

| Setting | Shared (`resource.*`) | UI override (`index.*` / UI actions) | MCP override (`mcp.*`) |
| --- | --- | --- | --- |
| **Identity & metadata** | `SingularLabel`, `PluralLabel`, `Description`, `UseKey`, `UseTitle` | `index.Title`, `index.Subtitle`, `SidebarItem` | `mcp.Description` (agent-tailored guidance) |
| **Base query filtering** | `resource.Events(e => e.OnQuerying = ...)` cascades to all reads, lookups, writes, and deletes on both surfaces | Inherits `OnQuerying` automatically | Inherits `OnQuerying` automatically |
| **Async validation** | `resource.UseValidator<T>()` and DI-registered `IResourceValidator<T>` cascade to both UI and MCP writes | Form-level `create.UseValidator<T>()` / `edit.UseValidator<T>()` | Runs automatically on MCP writes and before staging approvals |
| **Scopes** | `resource.EnableScopes(...)` cascades to both UI and MCP | `index.EnableScopes(...)` replaces scopes for the UI index only | `mcp.EnableScopes(...)` replaces scopes for MCP only |
| **Search** | `resource.EnableSearch(...)` cascades to both UI and MCP | `index.EnableSearch(...)` replaces search for the UI index only | `mcp.EnableSearch(...)` replaces search for MCP only |
| **Authorization** | `resource.RequireAuthorization(...)` applies to both UI and MCP | UI-specific policies on views/actions if needed | `mcp.RequireAuthorization(...)` adds stricter requirements or uses an MCP policy |
| **Fields & layout** | None (UI columns and MCP fields have different jobs) | `table.Columns(...)`, `card.Fields(...)`, `view.Fields(...)` | `mcp.Fields(...)` (explicit `AddAll().Exclude(...)` or `Add(...)`) |
| **Mutations** | None (`UI != MCP`) | `resource.AllowCreate` / `AllowEdit` / `AllowDelete` (UI only) | `mcp.AllowCreate` / `AllowEdit` / `AllowDelete` (MCP only, read-only by default, mirrors `AllowDelete<THandler>()` and EF delete events) |
| **Custom actions** | `resource.Actions(...)` defines shared handlers, `VisibleWhen`, forms, and authorization | Rendered in UI rows and page headers (`Display`, `Placement`, `Confirm`, `Form`) | Opt-in per action via `action.EnableMcp(...)` (never auto-exposed) |

## Scenario 1: Shared scopes and search cascading to both UI and MCP (`Product`)

Define identity, description, scopes, and search once on `resource.*`. The Admin Panel renders a compact 4-column table Data Layout, while MCP exposes the full entity minus internal cost pricing, plus shallow `{ key, title }` References and rich descriptions for `describe_resource`.

```csharp
using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;
using StellarAdmin.Resources.Displays;

namespace AdminPlayground.Resources.Products;

internal static class ProductResourceRegistration
{
    internal static void AddProductResource(this StellarAdminBuilder admin)
    {
        admin.AddEfCoreResource<Product>(resource =>
        {
            // 1. Shared domain layer (cascades to both UI and MCP)
            resource.Description = "Storefront catalog products, SKUs, inventory levels, and pricing.";
            resource.UseTitle(p => p.Category != null ? $"{p.Category.Name} / {p.Name}" : p.Name);

            resource.EnableScopes(scopes =>
            {
                scopes.Add("all", "All products", s => s.Description = "Every catalog product regardless of status.");
                scopes.Add("active", "Active", p => p.Status == ProductStatus.Active, s => s.Description = "Published products available for purchase.");
                scopes.Add("low-stock", "Low stock", p => p.Status == ProductStatus.Active && p.StockQuantity < 10, s => s.Description = "Active products with fewer than 10 units in stock.");
                scopes.Add("under-50", "Under 50", p => p.Price < 50, s => s.Description = "Products priced below 50.00.");
                scopes.DefaultScope = "all";
            });

            resource.EnableSearch(
                term => p => p.Name.Contains(term) || p.Details.Sku.Contains(term),
                search => search.Placeholder = "Search by product name or SKU..."
            );

            // 2. Admin Panel layer (narrow human-friendly table, inherits shared scopes and search)
            resource.SidebarItem(item =>
            {
                item.Group = "Commerce";
                item.Icon = "package";
                item.Order = 10;
            });

            resource.Index(index =>
            {
                index.AddTable("catalog", table =>
                {
                    table.Title = "Catalog";
                    table.DefaultSortBy(p => p.Name);
                    table.EnablePaging(paging => paging.PageSize = 10);
                    table.Columns(columns =>
                    {
                        columns.Add(p => p.Details.Sku, c => c.Sortable());
                        columns.Add(p => p.Name, c => c.Sortable());
                        columns.Add(p => p.Category, c => c.Sortable(p => p.Category!.Name));
                        columns.Add(p => p.Price, c =>
                        {
                            c.Sortable();
                            c.UseDisplay<NumberDisplay>(n => n.Format = "0.00");
                        });
                    });
                });
            });

            // 3. MCP layer (inherits shared scopes and search, exposes full record explicitly)
            resource.EnableMcp(mcp =>
            {
                mcp.DefaultSortBy(p => p.Name);
                mcp.DefaultPageSize = 25;

                mcp.Fields(fields =>
                {
                    // Explicit opt-in to all scalar and owned properties, minus sensitive fields
                    fields.AddAll()
                        .Exclude(p => p.InternalCostPrice)
                        .Exclude(p => p.SupplierContractNotes);

                    // Explicit References (serialized as shallow { key, title } objects, never full graphs)
                    fields.Add(p => p.Category);
                    fields.Add(p => p.Tags);

                    // Enrich individual fields with agent hints and query rules
                    fields.Configure(p => p.Details.Sku, f =>
                    {
                        f.Description = "Unique warehouse SKU in AAA-000 format (e.g. WDG-001).";
                    });

                    fields.Configure(p => p.Price, f =>
                    {
                        f.Description = "Customer-facing unit price in USD.";
                    });

                    fields.Configure(p => p.LongDescription, f =>
                    {
                        f.Description = "Full storefront marketing copy (HTML stripped).";
                        f.Filterable = false;
                        f.Sortable = false;
                        f.IncludeInListByDefault = false; // Returned by get_record, or when requested via list_records.fields
                    });
                });
            });
        });
    }
}
```

## Scenario 2: Divergent Admin Panel vs. MCP overrides (`Order`)

Here, `resource.*` provides a sensible baseline, then `index.*` overrides scopes for the warehouse fulfillment team while `mcp.*` overrides both scopes and search with definitions tuned for support and operations agents. Calling `index.EnableScopes(...)` never affects MCP, and calling `mcp.EnableScopes(...)` never affects the Admin Panel.

```csharp
using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;

namespace AdminPlayground.Resources.Orders;

internal static class OrderResourceRegistration
{
    internal static void AddOrderResource(this StellarAdminBuilder admin)
    {
        admin.AddEfCoreResource<Order>(resource =>
        {
            // Shared baseline
            resource.Description = "Customer orders, fulfillment state, payment totals, and shipment tracking.";
            resource.UseTitle(o => $"Order #{o.OrderNumber}");

            resource.EnableScopes(scopes =>
            {
                scopes.Add("all", "All orders");
                scopes.Add("open", "Open", o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Processing);
                scopes.DefaultScope = "open";
            });

            resource.EnableSearch(
                term => o => o.OrderNumber.Contains(term) || o.CustomerEmail.Contains(term),
                search => search.Placeholder = "Search by order number or customer email..."
            );

            // UI override: fulfillment queue tabs tailored to warehouse operators
            resource.SidebarItem(item =>
            {
                item.Group = "Commerce";
                item.Icon = "shopping-cart";
                item.Order = 15;
            });

            resource.Index(index =>
            {
                index.EnableScopes(scopes =>
                {
                    scopes.Add("needs-packing", "Needs packing", o => o.Status == OrderStatus.Paid);
                    scopes.Add("in-transit", "In transit", o => o.Status == OrderStatus.Shipped);
                    scopes.Add("delivered", "Delivered", o => o.Status == OrderStatus.Delivered);
                    scopes.Add("all", "All orders");
                    scopes.DefaultScope = "needs-packing";
                });

                index.AddTable("orders", table =>
                {
                    table.DefaultSortByDescending(o => o.CreatedAtUtc);
                    table.Columns(columns =>
                    {
                        columns.Add(o => o.OrderNumber, c => c.Sortable());
                        columns.Add(o => o.CustomerEmail);
                        columns.Add(o => o.Status, c => c.Sortable());
                        columns.Add(o => o.TotalAmount, c => c.Sortable());
                    });
                });
            });

            // MCP override: agent-oriented triage scopes and broader search (adds tracking number)
            resource.EnableMcp(mcp =>
            {
                mcp.Description =
                    "Customer orders. Use the 'sla-at-risk' scope for delayed shipments and " +
                    "'high-value-open' for orders over $500 awaiting fulfillment.";
                mcp.DefaultSortByDescending(o => o.CreatedAtUtc);

                mcp.EnableScopes(scopes =>
                {
                    scopes.Add("all", "All orders", s => s.Description = "Every order including completed and cancelled.");
                    scopes.Add("open", "Open", o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Processing,
                        s => s.Description = "Paid or processing orders not yet shipped.");
                    scopes.Add("sla-at-risk", "SLA at risk",
                        o => (o.Status == OrderStatus.Paid || o.Status == OrderStatus.Processing)
                             && o.CreatedAtUtc < DateTimeOffset.UtcNow.AddDays(-2),
                        s => s.Description = "Unshipped orders older than 48 hours.");
                    scopes.Add("high-value-open", "High-value open",
                        o => o.Status == OrderStatus.Paid && o.TotalAmount >= 500m,
                        s => s.Description = "Unshipped paid orders with total >= $500.");
                    scopes.DefaultScope = "open";
                });

                mcp.EnableSearch(
                    term => o =>
                        o.OrderNumber.Contains(term)
                        || o.CustomerEmail.Contains(term)
                        || (o.TrackingNumber != null && o.TrackingNumber.Contains(term)),
                    search => search.Hint = "Matches order number (e.g. ORD-1042), customer email, or carrier tracking number."
                );

                mcp.Fields(fields =>
                {
                    fields.AddAll()
                        .Exclude(o => o.PaymentGatewayRawPayload)
                        .Exclude(o => o.FraudSignalBlob);
                    fields.Add(o => o.Customer);
                });
            });
        });
    }
}
```

## Scenario 3: Sensitive entity with strict allowlist and cascading auth (`ApplicationUser`)

For identity or compliance-sensitive entities, omit `AddAll()` and list every exposed MCP field explicitly. If a future migration adds `TwoFactorRecoveryCodes` or `SsnHash`, it is never exposed to agents. Authorization also cascades: callers must satisfy both the shared resource policy and any additional MCP-level requirement.

```csharp
using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;

namespace AdminPlayground.Resources.Users;

internal static class UserResourceRegistration
{
    internal static void AddUserResource(this StellarAdminBuilder admin)
    {
        admin.AddEfCoreResource<ApplicationUser>("users", resource =>
        {
            // Shared authorization: applies to both UI and MCP
            resource.RequireAuthorization(policy =>
                policy.RequireRole("Administrator", "User Admin"));

            resource.SingularLabel = "user";
            resource.PluralLabel = "users";
            resource.Description = "Application user accounts, departments, and assigned roles.";
            resource.UseTitle(u => $"{u.FirstName} {u.LastName} ({u.Email})");

            resource.EnableSearch(
                term => u =>
                    (u.Email != null && u.Email.Contains(term))
                    || u.FirstName.Contains(term)
                    || u.LastName.Contains(term),
                search => search.Placeholder = "Search by name or email..."
            );

            // UI layer (omitted for brevity: SidebarItem, Index, AllowCreate, AllowEdit, AllowDelete)
            resource.SidebarItem(item =>
            {
                item.Group = "Identity";
                item.Icon = "users";
            });

            // MCP layer: stricter claim check + explicit allowlist (never uses AddAll on Identity entities)
            resource.EnableMcp(mcp =>
            {
                mcp.RequireAuthorization(policy => policy.RequireClaim("scope", "admin:mcp:users:read"));

                mcp.Fields(fields =>
                {
                    fields.Add(u => u.Id);
                    fields.Add(u => u.FirstName);
                    fields.Add(u => u.LastName);
                    fields.Add(u => u.Email);
                    fields.Add(u => u.EmailConfirmed);
                    fields.Add(u => u.DepartmentId);
                    fields.Add(u => u.Department);
                    fields.Add(u => u.Roles);
                    fields.Add(u => u.PreferredLanguage);
                    fields.Add(u => u.TimeZoneId);
                    // PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumber, LockoutEnd are never exposed
                });
            });
        });
    }
}
```

## Scenario 4: MCP-only resource with no Admin Panel screens (`WebhookDelivery`)

Because `index.*` and `SidebarItem` are strictly Admin Panel UI-only, diagnostic or high-volume operational resources can be exposed exclusively to AI troubleshooting agents without cluttering the human admin sidebar or maintaining table columns.

```csharp
using AdminPlayground.Data;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;

namespace AdminPlayground.Resources.Webhooks;

internal static class WebhookDeliveryResourceRegistration
{
    internal static void AddWebhookDeliveryResource(this StellarAdminBuilder admin)
    {
        // No SidebarItem, no Index, no UI AllowView/AllowEdit/AllowDelete: pure MCP diagnostic resource
        admin.AddEfCoreResource<WebhookDelivery>("webhook-deliveries", resource =>
        {
            resource.Description = "Outbound webhook delivery attempts, HTTP status codes, and retry diagnostics.";
            resource.UseTitle(w => $"{w.EventType} -> {w.TargetHost} ({w.HttpStatusCode})");

            resource.EnableScopes(scopes =>
            {
                scopes.Add("failed-24h", "Failed (last 24h)",
                    w => !w.Succeeded && w.AttemptedAtUtc >= DateTimeOffset.UtcNow.AddHours(-24),
                    s => s.Description = "Failed webhook deliveries in the last 24 hours.");
                scopes.Add("retrying", "Retrying", w => w.NextRetryAtUtc != null,
                    s => s.Description = "Deliveries scheduled for automatic retry.");
                scopes.Add("all", "All deliveries");
                scopes.DefaultScope = "failed-24h";
            });

            resource.EnableSearch(
                term => w => w.EventType.Contains(term) || w.TargetHost.Contains(term) || w.CorrelationId.Contains(term),
                search => search.Placeholder = "Search by event type, target host, or correlation ID..."
            );

            resource.EnableMcp(mcp =>
            {
                mcp.RequireAuthorization(policy => policy.RequireRole("Administrator", "SupportEngineer"));
                mcp.DefaultSortByDescending(w => w.AttemptedAtUtc);
                mcp.DefaultPageSize = 20;
                mcp.MaxPageSize = 50;

                mcp.Fields(fields =>
                {
                    fields.AddAll().Exclude(w => w.SigningSecretHeader);
                    fields.Configure(w => w.ResponseBodySnippet, f =>
                    {
                        f.Filterable = false;
                        f.Sortable = false;
                        f.IncludeInListByDefault = false;
                    });
                });
            });
        });
    }
}
```

## Scenario 5: Admin Panel-only resource invisible to MCP (`FieldEditorGallery`)

Omitting `EnableMcp(...)` guarantees the resource never appears in `list_resources`, never appears in any tool's `resource` enum, and cannot be queried or described through MCP.

```csharp
admin.AddResource<FieldEditorGalleryItem>("field-editor-gallery", resource =>
{
    resource.SidebarItem(item =>
    {
        item.Group = "Showcase";
        item.Icon = "sliders-horizontal";
    });
    resource.UseDataSource<FieldEditorGalleryDataSource>();
    resource.Index(index => ...);
    // No EnableMcp(...) call: completely absent from the MCP surface
});
```

## Scenario 6: Custom non-EF Core `IResourceDataSource<T>` (`Customer`)

Resources backed by a REST API, gRPC service, or custom repository do not have an EF Core `IEntityType` to translate arbitrary LINQ filter trees automatically. Shared scopes and search still work through `ResourceListRequest`, while MCP lets the developer either keep queries to `scope` + `search` only or explicitly mark which fields the custom data source handles in `filters` and `sort`.

```csharp
using AdminPlayground.Resources.Customers;
using StellarAdmin;
using StellarAdmin.Mcp;

namespace AdminPlayground.Resources.Customers;

internal static class CustomerResourceRegistration
{
    internal static void AddCustomerResource(this StellarAdminBuilder admin)
    {
        admin.AddResource<Customer>(resource =>
        {
            resource.Description = "External CRM customer records synchronized from the billing provider.";
            resource.UseDataSource<CustomerDataSource>();
            resource.UseKey(c => c.Id);
            resource.UseTitle(c => $"{c.Name} <{c.Email}>");

            resource.EnableScopes(scopes =>
            {
                scopes.Add("all", "All customers");
                scopes.Add("vip", "VIP", c => c.Tier == CustomerTier.Enterprise,
                    s => s.Description = "Enterprise tier customers with dedicated support.");
                scopes.DefaultScope = "all";
            });

            resource.EnableSearch(
                term => c => c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                             || c.Email.Contains(term, StringComparison.OrdinalIgnoreCase),
                search => search.Placeholder = "Search by customer name or email..."
            );

            // UI layer (table + create/edit forms omitted for brevity)
            resource.SidebarItem(item =>
            {
                item.Group = "Commerce";
                item.Icon = "contact";
            });

            // MCP layer: custom data source explicitly opts in only the fields it can filter and sort
            resource.EnableMcp(mcp =>
            {
                mcp.Fields(fields =>
                {
                    fields.Add(c => c.Id);
                    fields.Add(c => c.Name, f => f.Sortable = true);
                    fields.Add(c => c.Email, f =>
                    {
                        f.Filterable = true; // CustomerDataSource implements IFilterableResourceDataSource<Customer>
                        f.AllowedOperators = [McpFilterOperator.Eq, McpFilterOperator.Contains];
                    });
                    fields.Add(c => c.Tier, f =>
                    {
                        f.Filterable = true; // Enum values are reflected automatically into describe_resource
                        f.AllowedOperators = [McpFilterOperator.Eq, McpFilterOperator.In];
                    });
                    fields.Add(c => c.Region, f =>
                    {
                        f.Filterable = true;
                        f.Sortable = true;
                    });
                    fields.Add(c => c.Notes, f =>
                    {
                        f.Filterable = false;
                        f.Sortable = false;
                    });
                });
            });
        });
    }
}
```
