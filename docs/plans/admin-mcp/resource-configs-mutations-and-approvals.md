# Sample resource configurations: mutations, staged approvals, insights, and domain actions

This companion document to [admin-mcp.md](../admin-mcp.md) demonstrates `UI != MCP` write boundaries, direct vs. staged MCP mutations, conditional approval policies, custom MCP handlers, Tier 2 operational insights, and Tier 3 domain actions.

## Scenario 7: Full UI CRUD, read-only MCP (`Customer`)

Enabling `AllowCreate`, `AllowEdit`, and `AllowDelete` on the resource enables the human-facing Admin Panel forms and delete dialogs only. Because `EnableMcp(...)` does not opt into any MCP mutations, agents can search and inspect customers but cannot create, modify, or delete them.

```csharp
admin.AddResource<Customer>(resource =>
{
    resource.UseDataSource<CustomerDataSource>();
    resource.UseKey(c => c.Id);
    resource.UseTitle(c => c.Name);

    // Human Admin Panel: full CRUD with PasswordConfirmation and form sections
    resource.AllowCreate<CreateCustomerModel, CreateCustomerHandler>(create =>
        create.Fields(fields =>
        {
            fields.Add(m => m.Name);
            fields.Add(m => m.Email);
            fields.Add(m => m.Password);
            fields.Add(m => m.PasswordConfirmation);
        }));
    resource.AllowEdit<EditCustomerModel, EditCustomerHandler>(edit => ...);
    resource.AllowDelete();

    // MCP world: read-only by default, unaffected by UI AllowCreate/AllowEdit/AllowDelete
    resource.EnableMcp(mcp =>
    {
        mcp.Fields(fields =>
        {
            fields.Add(c => c.Id);
            fields.Add(c => c.Name);
            fields.Add(c => c.Email);
            fields.Add(c => c.Tier);
            fields.Add(c => c.Region);
        });
    });
});
```

## Scenario 8: Low-risk direct MCP create and patch edit (`Tag`)

For low-risk taxonomy resources where immediate edits are acceptable, opt in explicitly inside `EnableMcp(...)` with a dedicated field allowlist and clean domain validation events. Notice there is no `IToastNotifier`, no UI form sections, and no `mcp.AllowDelete()` (so tags can be created and renamed by agents, never deleted).

```csharp
admin.AddEfCoreResource<Tag>(resource =>
{
    resource.Description = "Storefront merchandising tags applied to products.";
    resource.UseTitle(t => t.Name);

    resource.EnableSearch(
        term => t => t.Name.Contains(term) || t.Slug.Contains(term),
        search => search.Placeholder = "Search tags..."
    );

    // UI CRUD configured separately (omitted)
    resource.AllowCreate(create => ...);
    resource.AllowEdit(edit => ...);
    resource.AllowDelete();

    resource.EnableMcp(mcp =>
    {
        mcp.Fields(fields => fields.AddAll());

        mcp.AllowCreate(create =>
        {
            create.Fields(fields =>
            {
                fields.Add(t => t.Name, f => f.Description = "Label shown on product badges.");
                fields.Add(t => t.Slug, f => f.Description = "Lowercase URL slug (e.g. 'summer-sale').");
            });

            create.Events(events =>
            {
                events.OnCreating = (context, _) =>
                {
                    if (context.Entity.Slug.Contains(' '))
                    {
                        context.Fail(t => t.Slug, "Tag slugs must not contain spaces.");
                    }

                    return Task.CompletedTask;
                };
            });
        });

        mcp.AllowEdit(edit =>
        {
            // Patch semantics: agents may update Name only; Slug stays immutable via MCP
            edit.Fields(fields =>
            {
                fields.Add(t => t.Name, f => f.Description = "Updated badge label.");
            });
        });

        // No mcp.AllowDelete(): delete_record rejects 'tags' even though UI AllowDelete() is enabled
    });
});
```

## Scenario 9: Always-staged mutations with mandatory reason (`Product`)

Sensitive catalog edits and deletes never touch the database directly when invoked by an AI agent. Instead, StellarAdmin validates the input immediately (running allowlists, `DataAnnotations`, `IResourceValidator<Product>`, and `OnUpdating` domain rules so invalid proposals fail fast with `isError: true`), then stages a pending change request in the Admin Panel Approvals inbox and returns a `pending_approval` receipt with a `reviewUrl`.

```csharp
admin.AddEfCoreResource<Product>(resource =>
{
    resource.Description = "Storefront catalog products, inventory, and pricing.";
    resource.UseTitle(p => p.Name);

    // UI forms (e.g. EditProductModel with Reason + IToastNotifier) stay strictly UI-only
    resource.AllowEdit<EditProductModel>(model => model.Product, edit => ...);
    resource.AllowDelete();

    resource.EnableMcp(mcp =>
    {
        mcp.Fields(fields =>
        {
            fields.AddAll().Exclude(p => p.InternalCostPrice);
            fields.Add(p => p.Category);
            fields.Add(p => p.Tags);
        });

        // Agents can propose price, stock, or tag changes, but every edit requires human approval
        mcp.AllowEdit(edit =>
        {
            edit.RequireApproval = true;
            edit.RequireReason = true;
            edit.ApprovalExpiration = TimeSpan.FromHours(12);
            edit.ApprovalSummary = ctx =>
                $"Update product {ctx.Original.Details.Sku} ({ctx.Original.Name})";

            edit.Fields(fields =>
            {
                fields.Add(p => p.Price, f => f.Description = "New unit price in USD. Cannot drop by more than 50% in one change.");
                fields.Add(p => p.StockQuantity, f => f.Description = "Updated warehouse stock count.");
                fields.Add(p => p.Tags, f => f.Description = "Replacement list of tag IDs.");
            });

            // Runs BEFORE staging (so invalid edits fail immediately) and again on approval apply
            edit.Events(events =>
            {
                events.OnUpdating = (context, _) =>
                {
                    if (context.Entity.Price < context.Original.Price / 2m)
                    {
                        context.Fail(
                            p => p.Price,
                            "The price cannot drop by more than 50% in a single change.");
                    }

                    return Task.CompletedTask;
                };
            });
        });

        // Deletes are always staged and require a stated reason
        mcp.AllowDelete(delete =>
        {
            delete.RequireApproval = true;
            delete.RequireReason = true;
            delete.ApprovalSummary = ctx =>
                $"Delete product {ctx.Entity.Details.Sku} ({ctx.Entity.Name})";
        });
    });
});
```

## Scenario 10: Conditional, threshold-based, and role-based approval (`Product` / `Order`)

Instead of an all-or-nothing boolean, `RequireApprovalWhen(...)` inspects the caller's `ClaimsPrincipal`, the original entity, and the proposed changes. Small routine updates from trusted operators execute immediately, while high-risk edits or autonomous bot accounts route to the Admin Panel Approval Queue.

```csharp
admin.AddEfCoreResource<Product>(resource =>
{
    resource.Description = "Storefront catalog products, inventory, and pricing.";
    resource.UseTitle(p => p.Name);

    resource.EnableMcp(mcp =>
    {
        mcp.Fields(fields =>
        {
            fields.AddAll().Exclude(p => p.InternalCostPrice);
            fields.Add(p => p.Category);
        });

        mcp.AllowEdit(edit =>
        {
            edit.RequireReason = true;

            // Dynamic approval rule:
            // - Autonomous service accounts always require human approval
            // - Any price change larger than 10% requires human approval
            // - Routine stock quantity updates by an OperationsLead apply immediately
            edit.RequireApprovalWhen(ctx =>
            {
                if (ctx.User.HasClaim("actor_type", "autonomous_agent"))
                {
                    return true;
                }

                if (ctx.IsFieldModified(p => p.Price))
                {
                    var deltaPercent = Math.Abs(ctx.Proposed.Price - ctx.Original.Price)
                                       / Math.Max(ctx.Original.Price, 0.01m);
                    if (deltaPercent > 0.10m || !ctx.User.IsInRole("OperationsLead"))
                    {
                        return true;
                    }
                }

                return false;
            });

            edit.Fields(fields =>
            {
                fields.Add(p => p.Price);
                fields.Add(p => p.StockQuantity);
                fields.Add(p => p.Status);
            });
        });

        // Per-operation authorization: only Administrators can even request an MCP delete
        mcp.AllowDelete(delete =>
        {
            delete.RequireAuthorization(policy => policy.RequireRole("Administrator"));
            delete.RequireApproval = true;
            delete.RequireReason = true;
        });
    });
});
```

## Scenario 11: Custom MCP write model and domain handler (`ApplicationUser`)

In `AdminPlayground`, creating an `ApplicationUser` in the UI uses `CreateUserModel` (including `Password` and `PasswordConfirmation` and `UserManager` events). An AI agent should never pick passwords for humans. Instead, MCP uses a dedicated `McpInviteUserModel` and `McpInviteUserHandler` that creates an invited account and sends a password-setup email once approved.

```csharp
public sealed class McpInviteUserModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    public int? DepartmentId { get; set; }

    public List<string> RoleIds { get; set; } = [];
}

public sealed class McpInviteUserHandler(
    UserManager<ApplicationUser> userManager,
    IUserInviteEmailSender inviteSender) : IResourceCreateHandler<McpInviteUserModel>
{
    public async Task<ResourceOperationResult> CreateAsync(
        McpInviteUserModel model,
        CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FirstName = model.FirstName,
            LastName = model.LastName,
            DepartmentId = model.DepartmentId,
            EmailConfirmed = false
        };

        var result = await userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .Select(e => new ResourceValidationError(nameof(model.Email), e.Description))
                .ToList();
            return ResourceOperationResult.Invalid(errors);
        }

        await inviteSender.SendAccountSetupLinkAsync(user, cancellationToken);
        return ResourceOperationResult.Succeeded(user.Id);
    }
}
```

And the registration keeps UI and MCP cleanly separated:

```csharp
admin.AddEfCoreResource<ApplicationUser>("users", resource =>
{
    resource.RequireAuthorization(policy => policy.RequireRole("Administrator", "User Admin"));

    // UI create form uses CreateUserModel with Password + PasswordConfirmation
    resource.AllowCreate<CreateUserModel>(model => model.User, create => ...);

    // MCP create uses McpInviteUserModel + McpInviteUserHandler, always staged for approval
    resource.EnableMcp(mcp =>
    {
        mcp.Fields(fields =>
        {
            fields.Add(u => u.Id);
            fields.Add(u => u.FirstName);
            fields.Add(u => u.LastName);
            fields.Add(u => u.Email);
            fields.Add(u => u.Department);
            fields.Add(u => u.Roles);
        });

        mcp.AllowCreate<McpInviteUserModel, McpInviteUserHandler>(create =>
        {
            create.RequireApproval = true;
            create.RequireReason = true;
            create.ApprovalSummary = ctx => $"Invite new user {ctx.Model.FirstName} {ctx.Model.LastName} ({ctx.Model.Email})";
            create.Fields(fields =>
            {
                fields.Add(m => m.Email, f => f.Description = "Corporate email address for the invited user.");
                fields.Add(m => m.FirstName);
                fields.Add(m => m.LastName);
                fields.Add(m => m.DepartmentId, f => f.Description = "Optional department ID from the departments resource.");
                fields.Add(m => m.RoleIds, f => f.Description = "Role IDs to assign upon account creation.");
            });
        });
    });
});
```

## Scenario 12: Tier 2 operational insights and Tier 3 shared domain actions

### Tier 2: Exposing Widgets and summary Data Layouts as read-only MCP insights

Existing `IWidgetHandler` Widgets and custom summary Data Layouts already return typed C# models independent of their Razor views. Opting them into MCP lets agents answer aggregate questions (`"What is our average price by category?"`) in a single compact call instead of paginating hundreds of records.

```csharp
// Home page Widgets opted into MCP insights
admin.ConfigureHomePage(home =>
    home.Widgets(widgets =>
    {
        widgets.Add<CatalogStatsHandler>("Catalog", "_CatalogWidget", widget =>
        {
            widget.Span = 8;
            widget.EnableMcp(mcp =>
            {
                mcp.Slug = "catalog-stats";
                mcp.Description = "High-level catalog counts: total products, active categories, low-stock count, and average unit price.";
            });
        });

        widgets.Add<TopCategoriesHandler>("Top categories", "_TopCategoriesWidget", widget =>
        {
            widget.Span = 6;
            widget.Parameters(_ => new TopCategoriesParameters(Count: 5));
            widget.EnableMcp(mcp =>
            {
                mcp.Slug = "top-categories";
                mcp.Description = "Top categories ranked by product count and average price. Accepts optional 'count' (1-20).";
            });
        });
    }));

// Resource index Widgets and custom summary Data Layouts opted into MCP insights
admin.AddEfCoreResource<Product>(resource =>
{
    resource.Index(index =>
    {
        index.Widgets(widgets =>
        {
            widgets.Add<ProductPriceSummaryHandler>("Price summary", "_ProductPriceSummaryWidget", widget =>
            {
                widget.Parameters(ctx => new ProductPriceSummaryParameters(ctx.Scope, ctx.Search));
                widget.EnableMcp(mcp =>
                {
                    mcp.Slug = "product-price-summary";
                    mcp.Description = "Min, max, average, and count of product prices for an optional scope and search term.";
                });
            });
        });

        index.AddTable<CategorySummary, CategorySummaryHandler>("category-summary", table =>
        {
            table.Title = "Category summary";
            table.Columns(columns => ...);
            table.EnableMcp(mcp =>
            {
                mcp.Slug = "category-summary";
                mcp.Description = "Per-category product counts and average prices, optionally filtered by product scope and search.";
            });
        });
    });
});
```

### Tier 3: Shared domain action promoted to a named MCP tool (`refund_order`)

When a workflow involves irreversible financial side effects, external API calls, or state transitions, model it once as a custom resource action (`resource.Actions(...)`) using StellarAdmin's key-only `IRecordActionHandler<TResource, TInput>` contract rather than exposing raw status field writes. In the Admin Panel it renders as a record action button plus modal dialog (`action.Form(...)`), while in MCP it is explicitly opted in via `action.EnableMcp(...)` and promoted as a focused, strongly typed named tool (`refund_order`) with `destructiveHint: true` and a conditional approval policy.

```csharp
public sealed class RefundOrderInput
{
    [Required, Range(0.01, 100_000)]
    public decimal Amount { get; set; }

    [Required, StringLength(500)]
    public string Reason { get; set; } = string.Empty;

    public bool RestockItems { get; set; } = true;
}

public sealed class RefundOrderHandler(IPaymentGateway payments, ApplicationDbContext db)
    : IRecordActionHandler<Order, RefundOrderInput>
{
    public async Task<ResourceActionResult> ExecuteAsync(
        RecordActionContext<RefundOrderInput> context,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(context.Key, out var orderId))
        {
            return ResourceActionResult.NotFound();
        }

        var order = await db.Orders.FindAsync([orderId], cancellationToken);
        if (order is null)
        {
            return ResourceActionResult.NotFound();
        }

        if (order.Status is not (OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered))
        {
            return ResourceActionResult.ValidationFailed(
                null,
                "Only paid or fulfilled orders can be refunded.");
        }

        var input = context.Input;
        if (input.Amount > order.RefundableBalance)
        {
            return ResourceActionResult.ValidationFailed(
                nameof(input.Amount),
                $"Refund amount ({input.Amount:0.00}) exceeds refundable balance ({order.RefundableBalance:0.00}).");
        }

        var receipt = await payments.RefundAsync(order.PaymentIntentId, input.Amount, input.Reason, cancellationToken);
        order.RecordRefund(receipt.RefundId, input.Amount, input.Reason);
        await db.SaveChangesAsync(cancellationToken);

        // Proposed optional structured Data payload on ResourceActionResult.Success:
        // the Admin Panel displays the toast message while MCP serializes Data as JSON.
        return ResourceActionResult.Success(
            $"Refunded ${input.Amount:0.00} on order #{order.OrderNumber}.",
            data: new
            {
                receipt.RefundId,
                order.OrderNumber,
                RefundedAmount = input.Amount,
                RemainingBalance = order.RefundableBalance
            });
    }
}
```

Registering the action on `Order` so it works in both the Admin Panel and MCP (promoted to a dedicated `refund_order` tool):

```csharp
admin.AddEfCoreResource<Order>(resource =>
{
    // Shared custom resource action (UI modal form + explicit opt-in for MCP)
    resource.Actions(actions =>
    {
        actions.AddRecordAction<RefundOrderInput, RefundOrderHandler>("refund", action =>
        {
            action.Label = "Issue refund";
            action.Destructive = true;
            action.Icon = "rotate-ccw";
            action.VisibleWhen(o => o.Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Delivered);

            // Admin Panel modal form fields (also defines the input schema for MCP)
            action.Form(form =>
            {
                form.Title = "Issue refund";
                form.Description = "Issues a full or partial payment refund for a paid order via the payment gateway.";
                form.SubmitLabel = "Issue refund";
                form.Fields(fields =>
                {
                    fields.Add(i => i.Amount);
                    fields.Add(i => i.Reason).UseTextareaEditor();
                    fields.Add(i => i.RestockItems);
                });
            });

            // Explicitly opt into MCP as a named tool with conditional approval over $100
            action.EnableMcp(mcp =>
            {
                mcp.ToolName = "refund_order";
                mcp.Description = "Issues a full or partial payment refund for a paid order via the payment gateway.";
                mcp.RequireAuthorization(policy => policy.RequireRole("Administrator", "SupportLead"));
                mcp.RequireApprovalWhen(ctx => ctx.Input.Amount >= 100m);
                mcp.ApprovalSummary = ctx =>
                    $"Refund ${ctx.Input.Amount:0.00} on order #{ctx.Key} ({ctx.Input.Reason})";
            });
        });
    });
});
```
