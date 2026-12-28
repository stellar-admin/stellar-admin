using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StellarAdmin.Mcp.IntegrationTests.Fixtures;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.IntegrationTests.Resources;

public sealed class ResourceMcpWriteAndApprovalTests
{
    [Test]
    public async Task CreateUpdateDelete_WithCrudDataSource_PersistsAndReturnsProjectedRecords()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var created = await CallToolAsync(
            client,
            "create_record",
            new
            {
                resource = "widgets",
                values = new
                {
                    name = "Turbo Gear",
                    category = "Hardware",
                    price = 19.95,
                    status = "Active",
                },
            }
        );
        var createdKey = created.GetProperty("key").GetString()!;

        var updated = await CallToolAsync(
            client,
            "update_record",
            new
            {
                resource = "widgets",
                key = createdKey,
                values = new { price = 24.50 },
            }
        );

        var deleted = await CallToolAsync(
            client,
            "delete_record",
            new { resource = "widgets", key = createdKey }
        );

        var afterDelete = await CallToolAsync(
            client,
            "get_record",
            new { resource = "widgets", key = createdKey }
        );

        // Assert
        await Assert.That(created.GetProperty("status").GetString()).IsEqualTo("created");
        await Assert.That(created.GetProperty("record").GetProperty("name").GetString()).IsEqualTo("Turbo Gear");

        await Assert.That(updated.GetProperty("status").GetString()).IsEqualTo("updated");
        await Assert.That(updated.GetProperty("record").GetProperty("name").GetString()).IsEqualTo("Turbo Gear");
        await Assert.That(updated.GetProperty("record").GetProperty("price").GetDecimal()).IsEqualTo(24.50m);

        await Assert.That(deleted.GetProperty("status").GetString()).IsEqualTo("deleted");
        await Assert.That(afterDelete.GetProperty("error").GetString()).IsEqualTo("not_found");
    }

    [Test]
    public async Task CreateRecord_WithValidationErrors_ReportsDataAnnotationsValidatorAndHandlerErrors()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var annotationError = await CallToolAsync(
            client,
            "create_record",
            new
            {
                resource = "widgets",
                values = new { name = "A", category = "Hardware", price = 0 },
            }
        );
        var validatorError = await CallToolAsync(
            client,
            "create_record",
            new
            {
                resource = "widgets",
                values = new { name = "Forbidden", category = "Hardware", price = 15 },
            }
        );
        var handlerError = await CallToolAsync(
            client,
            "create_record",
            new
            {
                resource = "widgets",
                values = new { name = "Valid Name", category = "Blocked", price = 15 },
            }
        );

        // Assert
        await Assert.That(annotationError.GetProperty("error").GetString()).IsEqualTo("validation_failed");
        await Assert.That(annotationError.GetProperty("validationErrors").GetArrayLength()).IsGreaterThanOrEqualTo(2);

        await Assert.That(validatorError.GetProperty("error").GetString()).IsEqualTo("validation_failed");
        await Assert
            .That(validatorError.GetProperty("validationErrors")[0].GetProperty("field").GetString())
            .IsEqualTo("name");

        await Assert.That(handlerError.GetProperty("error").GetString()).IsEqualTo("validation_failed");
        await Assert
            .That(handlerError.GetProperty("validationErrors")[0].GetProperty("field").GetString())
            .IsEqualTo("category");
    }

    [Test]
    public async Task CreateUpdateDelete_WithDedicatedHandlerOverrides_InvokesConfiguredHandlers()
    {
        // Arrange
        await using var host = await CreateHostAsync(useDedicatedHandlers: true);
        var tracker = host.Services.GetRequiredService<HandlerInvocationTracker>();
        using var client = host.GetTestClient();

        // Act
        var created = await CallToolAsync(
            client,
            "create_record",
            new
            {
                resource = "widgets",
                values = new { name = "Custom Handled", category = "Hardware", price = 10 },
            }
        );
        var key = created.GetProperty("key").GetString()!;

        await CallToolAsync(
            client,
            "update_record",
            new
            {
                resource = "widgets",
                key,
                values = new { price = 11 },
            }
        );
        await CallToolAsync(client, "delete_record", new { resource = "widgets", key });

        // Assert
        await Assert.That(tracker.CreateCalled).IsTrue();
        await Assert.That(tracker.EditCalled).IsTrue();
        await Assert.That(tracker.DeleteCalled).IsTrue();
    }

    [Test]
    public async Task ThreeTierAuthorization_HidesUnauthorizedOperationsAndBlocksDirectCalls()
    {
        // Arrange
        await using var host = await CreateHostAsync(requirePolicies: true);
        using var readerClient = host.GetTestClient();
        readerClient.DefaultRequestHeaders.Add("X-Test-Roles", "McpReader");
        using var writerClient = host.GetTestClient();
        writerClient.DefaultRequestHeaders.Add("X-Test-Roles", "McpReader,McpWriter");

        // Act
        var readerResources = await CallToolAsync(readerClient, "list_resources", new { });
        var readerDeleteAttempt = await CallToolAsync(
            readerClient,
            "delete_record",
            new { resource = "widgets", key = "1" }
        );
        var writerResources = await CallToolAsync(writerClient, "list_resources", new { });

        // Assert
        var readerCaps = readerResources
            .GetProperty("resources")[0]
            .GetProperty("capabilities");
        await Assert.That(readerCaps.GetProperty("read").GetBoolean()).IsTrue();
        await Assert.That(readerCaps.GetProperty("delete").GetBoolean()).IsFalse();
        await Assert.That(readerDeleteAttempt.GetProperty("error").GetString()).IsEqualTo("operation_not_allowed");

        var writerCaps = writerResources
            .GetProperty("resources")[0]
            .GetProperty("capabilities");
        await Assert.That(writerCaps.GetProperty("delete").GetBoolean()).IsTrue();
    }

    [Test]
    public async Task Approvals_ConditionalUpdateAndAlwaysDelete_StagesDetectsStaleAndApplies()
    {
        // Arrange
        await using var host = await CreateHostAsync(enableApprovals: true);
        var store = host.Services.GetRequiredService<InMemoryWidgetStore>();
        var approvalStore = host.Services.GetRequiredService<IMcpApprovalStore>();
        using var client = host.GetTestClient();

        // Act
        var smallUpdate = await CallToolAsync(
            client,
            "update_record",
            new
            {
                resource = "widgets",
                key = "1",
                values = new { price = 15.00 },
                reason = "Minor adjustment",
            }
        );

        var largeUpdate = await CallToolAsync(
            client,
            "update_record",
            new
            {
                resource = "widgets",
                key = "1",
                values = new { price = 500.00 },
                reason = "Major repricing",
            }
        );
        var changeRequestId = largeUpdate.GetProperty("changeRequestId").GetString()!;

        var missingReasonDelete = await CallToolAsync(
            client,
            "delete_record",
            new { resource = "widgets", key = "2" }
        );

        var stagedDelete = await CallToolAsync(
            client,
            "delete_record",
            new
            {
                resource = "widgets",
                key = "2",
                reason = "Retiring SKU",
            }
        );
        var deleteRequestId = stagedDelete.GetProperty("changeRequestId").GetString()!;

        // Mutate record #1 directly to test stale detection before approval
        var drifted = store.Find("1")!;
        drifted.Price = 18.00m;
        store.Update("1", drifted);

        var adapter = host.Services.CreateScope().ServiceProvider.GetRequiredService<IEnumerable<IMcpResourceAdapter>>().Single();
        var pendingUpdate = (await approvalStore.GetAsync(changeRequestId))!;
        var staleCheck = await adapter.CheckStaleAsync(pendingUpdate, CancellationToken.None);
        var applyUpdate = await adapter.ApplyApprovedAsync(pendingUpdate, CancellationToken.None);

        var pendingDelete = (await approvalStore.GetAsync(deleteRequestId))!;
        var applyDelete = await adapter.ApplyApprovedAsync(pendingDelete, CancellationToken.None);

        // Assert
        await Assert.That(smallUpdate.GetProperty("status").GetString()).IsEqualTo("updated");

        await Assert.That(largeUpdate.GetProperty("status").GetString()).IsEqualTo("pending_approval");
        await Assert.That(largeUpdate.GetProperty("summary").GetString()).Contains("Reprice Sprocket");
        await Assert.That(store.Find("1")!.Price).IsEqualTo(500.00m);

        await Assert.That(staleCheck.IsStale).IsTrue();
        await Assert.That(staleCheck.ChangedFields).Contains("price");
        await Assert.That(applyUpdate.IsSuccess).IsTrue();

        await Assert.That(missingReasonDelete.GetProperty("error").GetString()).IsEqualTo("reason_required");
        await Assert.That(stagedDelete.GetProperty("status").GetString()).IsEqualTo("pending_approval");
        await Assert.That(applyDelete.IsSuccess).IsTrue();
        await Assert.That(store.Find("2")).IsNull();
    }

    private static async Task<WebApplication> CreateHostAsync(
        bool useDedicatedHandlers = false,
        bool requirePolicies = false,
        bool enableApprovals = false
    )
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllersWithViews();
        builder.Services.AddSingleton<InMemoryWidgetStore>();
        builder.Services.AddSingleton<HandlerInvocationTracker>();

        if (requirePolicies)
        {
            builder
                .Services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, HeaderRoleAuthHandler>("Test", _ => { });
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("McpReader", p => p.RequireRole("McpReader"));
                options.AddPolicy("McpWriter", p => p.RequireRole("McpWriter"));
            });
        }

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp =>
            {
                mcp.ServerName = "Write Test MCP";
                mcp.ServerVersion = "1.0.0";
            });

            admin.AddResource<Widget>(
                "widgets",
                resource =>
                {
                    resource.UseDataSource<WidgetCrudDataSource>();
                    resource.UseKey(w => w.Id);
                    resource.UseTitle(w => w.Name);
                    resource.UseValidator<WidgetValidator>();

                    resource.EnableMcp(mcp =>
                    {
                        if (requirePolicies)
                        {
                            mcp.RequireAuthorization("McpReader");
                        }

                        mcp.Fields(f => f.AddAll().Exclude(w => w.SecretCode));

                        Action<ResourceMcpCreateBuilder<Widget>> configureCreate = create =>
                        {
                            create.Fields(f => f.AddAll().Exclude(w => w.SecretCode));
                            if (requirePolicies)
                            {
                                create.RequireAuthorization("McpWriter");
                            }
                        };

                        Action<ResourceMcpEditBuilder<Widget>> configureEdit = edit =>
                        {
                            edit.Fields(f =>
                            {
                                f.Add(w => w.Name);
                                f.Add(w => w.Category);
                                f.Add(w => w.Price);
                                f.Add(w => w.Status);
                                f.Add(w => w.Notes);
                            });
                            if (requirePolicies)
                            {
                                edit.RequireAuthorization("McpWriter");
                            }

                            if (enableApprovals)
                            {
                                edit.RequireApprovalWhen(ctx =>
                                    ctx.IsFieldModified(w => w.Price)
                                    && Math.Abs(ctx.Proposed.Price - ctx.Original.Price) >= 100m
                                );
                                edit.ApprovalSummary = ctx =>
                                    $"Reprice {ctx.Original.Name} from {ctx.Original.Price} to {ctx.Proposed.Price}";
                            }
                        };

                        Action<ResourceMcpDeleteBuilder<Widget>> configureDelete = delete =>
                        {
                            if (requirePolicies)
                            {
                                delete.RequireAuthorization("McpWriter");
                            }

                            if (enableApprovals)
                            {
                                delete.RequireApproval = true;
                                delete.RequireReason = true;
                            }
                        };

                        if (useDedicatedHandlers)
                        {
                            mcp.AllowCreate<CustomWidgetCreateHandler>(configureCreate);
                            mcp.AllowEdit<CustomWidgetEditHandler>(configureEdit);
                            mcp.AllowDelete<CustomWidgetDeleteHandler>(configureDelete);
                        }
                        else
                        {
                            mcp.AllowCreate(configureCreate);
                            mcp.AllowEdit(configureEdit);
                            mcp.AllowDelete(configureDelete);
                        }
                    });
                }
            );
        });

        var app = builder.Build();
        app.UseRouting();
        if (requirePolicies)
        {
            app.UseAuthentication();
            app.UseAuthorization();
        }

        app.MapStellarAdmin("/admin");
        app.MapStellarAdminMcp("/admin/mcp");
        await app.StartAsync();
        return app;
    }

    private static async Task<JsonElement> CallToolAsync(
        HttpClient client,
        string toolName,
        object arguments
    )
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(
                    new
                    {
                        jsonrpc = "2.0",
                        id = 1,
                        method = "tools/call",
                        @params = new { name = toolName, arguments },
                    }
                ),
                Encoding.UTF8,
                "application/json"
            ),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await client.SendAsync(request);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var body = await response.Content.ReadAsStringAsync();
        if (
            string.Equals(
                response.Content.Headers.ContentType?.MediaType,
                "text/event-stream",
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            var dataLine = body.Split('\n')
                .Select(line => line.TrimEnd('\r'))
                .First(line => line.StartsWith("data:", StringComparison.Ordinal));
            body = dataLine["data:".Length..].Trim();
        }

        using var envelope = JsonDocument.Parse(body);
        var text = envelope
            .RootElement.GetProperty("result")
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString()!;
        using var payload = JsonDocument.Parse(text);
        return payload.RootElement.Clone();
    }

    private sealed class HeaderRoleAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Roles", out var header))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var claims = new List<Claim> { new(ClaimTypes.Name, "test-user") };
            foreach (
                var role in header
                    .ToString()
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            )
            {
                claims.Add(new(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            return Task.FromResult(
                AuthenticateResult.Success(new AuthenticationTicket(new(identity), Scheme.Name))
            );
        }
    }
}
