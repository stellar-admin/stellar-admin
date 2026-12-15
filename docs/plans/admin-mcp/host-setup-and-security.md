# Host setup, endpoints, security, and approvals

This companion document to [admin-mcp.md](../admin-mcp.md) demonstrates Host Application C# configuration in `Program.cs` for `StellarAdmin.Mcp`. It covers endpoint mapping, separating Admin Panel authentication from agent MCP authentication, global safety kill-switches, read-only endpoints, audit logging, and the Admin Panel Approval Queue.

> [!NOTE]
> All C# examples in this folder are illustrative design sketches following [options-builders.md](../../conventions/options-builders.md). Exact method and type names remain subject to iteration before implementation.

## 1. Standard setup: Admin Panel (cookies) + Admin MCP (Bearer / OAuth 2.1)

A typical ASP.NET Core Host Application authenticates human admins with Identity cookies on `/stellaradmin`, while AI agents connect to `/stellaradmin/mcp` with OAuth 2.1 / JWT Bearer tokens or scoped API keys. Keeping Admin Panel and MCP endpoints distinct lets each surface enforce its own authentication scheme, authorization policy, and rate limiter.

```csharp
using AdminPlayground.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services
    .AddDefaultIdentity<ApplicationUser>()
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services
    .AddAuthentication()
    .AddJwtBearer("McpBearer", options =>
    {
        options.Authority = builder.Configuration["McpAuth:Authority"];
        options.Audience = "stellaradmin-mcp";
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminUiPolicy", policy =>
        policy.RequireAuthenticatedUser().RequireRole("Administrator", "Operations"));

    options.AddPolicy("McpAgentPolicy", policy =>
        policy
            .AddAuthenticationSchemes("McpBearer")
            .RequireAuthenticatedUser()
            .RequireClaim("scope", "admin:mcp"));
});

builder.Services.AddStellarAdmin(admin =>
{
    admin.RequireAuthorization("AdminUiPolicy");

    // Register the MCP package on StellarAdminBuilder (follows specialized package convention)
    admin.AddMcp(mcp =>
    {
        mcp.ServerName = "Voyager Travel Admin";
        mcp.ServerVersion = "1.0.0";
        mcp.Instructions =
            "You are connected to the Voyager Travel operations admin server. " +
            "Always call describe_resource before querying or modifying a resource for the first time. " +
            "Prefer named scopes and insights over paginating raw records.";

        // Separate auth policy for MCP so cookie auth never accidentally authorizes an agent endpoint
        mcp.RequireAuthorization("McpAgentPolicy");

        // Global payload and query guardrails
        mcp.DefaultPageSize = 25;
        mcp.MaxPageSize = 100;

        // Global kill-switch: even if a resource calls mcp.AllowDelete(), flipping this to false disables all MCP deletes
        mcp.AllowDeletes = true;

        // Structured audit sink for every tool call (succeeded, denied, staged, or failed)
        mcp.UseAuditSink<DatabaseMcpAuditSink>();

        // Optional inline hook for lightweight telemetry or logging
        mcp.Events(events =>
        {
            events.OnToolExecuted = (context, ct) =>
            {
                var logger = context.Services.GetRequiredService<ILogger<Program>>();
                logger.LogInformation(
                    "MCP tool {Tool} on {Resource} by {User} finished with {Outcome} in {ElapsedMs}ms",
                    context.ToolName,
                    context.ResourceSlug ?? "(none)",
                    context.User.Identity?.Name ?? "anonymous",
                    context.Outcome,
                    context.Duration.TotalMilliseconds);

                return Task.CompletedTask;
            };
        });

        // Enable the human-in-the-loop staged approval pipeline and built-in Admin Panel Approvals inbox
        mcp.EnableApprovals(approvals =>
        {
            // Opt-in EF Core store for pending change requests (zero schema impact when approvals are disabled)
            approvals.UseEfCoreStore<ApplicationDbContext>();

            // Base URL used to build reviewUrl links returned in pending_approval receipts
            approvals.PublicBaseUrl = builder.Configuration["StellarAdmin:PublicBaseUrl"];

            // Fail-closed TTL: unreviewed proposals expire automatically and cannot be applied late
            approvals.DefaultExpiration = TimeSpan.FromHours(24);

            // Prevent the user who triggered an MCP request from approving their own change in the UI
            approvals.AllowSelfApproval = false;

            // Who can view and act on the Approvals inbox inside the Admin Panel
            approvals.RequireReviewerAuthorization(policy =>
                policy.RequireRole("Administrator", "OperationsLead"));

            approvals.SidebarItem(item =>
            {
                item.Label = "Approvals";
                item.Icon = "shield-check";
                item.Group = "Governance";
                item.Order = 5;
            });

            // Optional notification hooks (Slack, email, Teams, webhooks)
            approvals.Events(events =>
            {
                events.OnChangeStaged = async (context, ct) =>
                {
                    var notifier = context.Services.GetRequiredService<IOpsSlackNotifier>();
                    await notifier.NotifyPendingApprovalAsync(
                        context.ChangeRequest.Id,
                        context.ChangeRequest.Summary,
                        context.ReviewUrl,
                        ct);
                };

                events.OnChangeDeclined = async (context, ct) =>
                {
                    var logger = context.Services.GetRequiredService<ILogger<Program>>();
                    logger.LogWarning(
                        "Change request {Id} declined by {Reviewer}: {Comment}",
                        context.ChangeRequest.Id,
                        context.ReviewerName,
                        context.Comment);
                    await Task.CompletedTask;
                };
            });
        });
    });

    // Shared resource registrations (each opts into UI, MCP, or both)
    admin.AddProductResource();
    admin.AddOrderResource();
    admin.AddCustomerResource();
    admin.AddUserResource();
    admin.AddWebhookDeliveryResource();
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStellarAdmin();
app.MapStellarAdminMcp("/stellaradmin/mcp")
   .RequireRateLimiting("mcp-per-user");

app.Run();
```

## 2. Dual endpoints: read-only MCP alongside full MCP

Following the pattern used by Linear (`/mcp/readonly`) and Salesforce (`sobject-reads` vs. `sobject-all`), an application can mount a strictly read-only endpoint for support triage bots or analysts while keeping a separate, more tightly gated endpoint for operational write agents.

```csharp
// Read-only endpoint: guarantees create_record, update_record, delete_record, and mutating actions
// are never advertised in tools/list and can never be invoked, regardless of per-resource config.
app.MapStellarAdminMcp("/stellaradmin/mcp/readonly", endpoint =>
{
    endpoint.ReadOnly = true;
    endpoint.RequireAuthorization("McpReadOnlyPolicy");
});

// Full operational endpoint: advertises opted-in writes, deletes, and actions authorized for the caller.
app.MapStellarAdminMcp("/stellaradmin/mcp", endpoint =>
{
    endpoint.RequireAuthorization("McpOperatorPolicy");
});
```

## 3. Global read-only mode (environment-gated safety)

Production deployments often start with read-only MCP before enabling writes or staged approvals. A single configuration flag on `AddMcp` overrides every per-resource `AllowCreate`, `AllowEdit`, `AllowDelete`, and mutating action globally.

```csharp
admin.AddMcp(mcp =>
{
    // Driven from appsettings.json or an environment variable as an emergency kill-switch
    mcp.ReadOnly = builder.Configuration.GetValue("StellarAdmin:Mcp:ReadOnly", defaultValue: true);
    mcp.AllowDeletes = builder.Configuration.GetValue("StellarAdmin:Mcp:AllowDeletes", defaultValue: false);
});
```

## 4. Custom audit sink and approval store contracts

Both observability and approval persistence stay pluggable so Host Applications can route audit records to Serilog, OpenTelemetry, or a dedicated audit table, and store staged proposals in SQL, Redis, or an external workflow engine.

```csharp
public sealed class DatabaseMcpAuditSink(ApplicationDbContext db) : IMcpAuditSink
{
    public async Task WriteAsync(McpAuditEntry entry, CancellationToken cancellationToken = default)
    {
        db.McpAuditLogs.Add(new McpAuditLog
        {
            OccurredAtUtc = entry.OccurredAtUtc,
            UserId = entry.UserId,
            UserName = entry.UserName,
            ToolName = entry.ToolName,
            ResourceSlug = entry.ResourceSlug,
            RecordKey = entry.RecordKey,
            Outcome = entry.Outcome.ToString(), // Succeeded, PendingApproval, Denied, ValidationFailed, Failed
            ChangeRequestId = entry.ChangeRequestId,
            DurationMs = (int)entry.Duration.TotalMilliseconds,
            ArgumentsSummary = entry.RedactedArgumentsJson
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
```
