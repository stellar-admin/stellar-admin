using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;
using StellarAdmin.Mcp.EntityFrameworkCore;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests;

public partial class McpStagedApprovalsTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly WebApplication _app;
    private readonly HttpClient _client;

    public McpStagedApprovalsTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        (_app, _client) = CreateHost(_connection);
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task ToolsList_AndDescribe_AdvertiseApprovalMetadataAndNeverExposeApproveTool()
    {
        // Act
        var listResponse = await SendRpcAsync(
            _client,
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "tools/list",
                @params = new { },
            }
        );
        var describeResponse = await CallToolAsync(
            _client,
            "describe_resource",
            new { resource = "approval-products" }
        );

        // Assert
        var toolNames = listResponse
            .RootElement.GetProperty("result")
            .GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .ToArray();

        await Assert.That(toolNames).Contains("get_change_request");
        await Assert.That(toolNames).Contains("cancel_change_request");
        await Assert.That(toolNames).DoesNotContain("approve_change_request");
        await Assert.That(toolNames).DoesNotContain("decline_change_request");

        var payload = ParseToolPayload(describeResponse, out var isError);
        await Assert.That(isError).IsFalse();
        await Assert
            .That(payload.GetProperty("create").GetProperty("approvalMode").GetString())
            .IsEqualTo("always");
        await Assert
            .That(payload.GetProperty("update").GetProperty("approvalMode").GetString())
            .IsEqualTo("conditional");
        await Assert
            .That(payload.GetProperty("update").GetProperty("requireReason").GetBoolean())
            .IsTrue();
        await Assert
            .That(payload.GetProperty("delete").GetProperty("approvalMode").GetString())
            .IsEqualTo("always");
        await Assert
            .That(payload.GetProperty("delete").GetProperty("requireReason").GetBoolean())
            .IsTrue();
    }

    [Test]
    public async Task UpdateRecord_EnforcesRequireReasonAndValidatesBeforeStaging()
    {
        // Act - missing reason
        var missingReason = await CallToolAsync(
            _client,
            "update_record",
            new
            {
                resource = "approval-products",
                key = "1",
                values = new { price = 150.00 },
            }
        );
        var missingReasonPayload = ParseToolPayload(missingReason, out var missingIsError);

        // Act - violates [Range(0.01, 1_000_000)] DataAnnotations validation even with reason
        var invalidPrice = await CallToolAsync(
            _client,
            "update_record",
            new
            {
                resource = "approval-products",
                key = "1",
                values = new { price = 0.00 },
                reason = "Free giveaway",
            }
        );
        var invalidPricePayload = ParseToolPayload(invalidPrice, out var invalidIsError);

        // Assert - neither created a pending request
        await Assert.That(missingIsError).IsTrue();
        await Assert
            .That(missingReasonPayload.GetProperty("error").GetString())
            .IsEqualTo("reason_required");

        await Assert.That(invalidIsError).IsTrue();
        await Assert
            .That(invalidPricePayload.GetProperty("error").GetString())
            .IsEqualTo("validation_failed");

        var store = _app.Services.GetRequiredService<IMcpApprovalStore>();
        var pending = await store.ListAsync(McpApprovalStatus.Pending);
        await Assert.That(pending.Count).IsEqualTo(0);
    }

    [Test]
    public async Task UpdateRecord_ConditionalApproval_AppliesSmallChangeImmediatelyAndStagesLargeChange()
    {
        // Act - 5% change applies immediately
        var smallChange = await CallToolAsync(
            _client,
            "update_record",
            new
            {
                resource = "approval-products",
                key = "1",
                values = new { price = 105.00 },
                reason = "Minor rounding adjustment",
            }
        );
        var smallPayload = ParseToolPayload(smallChange, out var smallIsError);

        // Assert
        await Assert.That(smallIsError).IsFalse();
        await Assert.That(smallPayload.GetProperty("status").GetString()).IsEqualTo("updated");
        await Assert
            .That(smallPayload.GetProperty("record").GetProperty("price").GetDecimal())
            .IsEqualTo(105.00m);

        // Act - 25% change stages for approval without mutating DB
        var largeChange = await CallToolAsync(
            _client,
            "update_record",
            new
            {
                resource = "approval-products",
                key = "1",
                values = new { price = 131.25 },
                reason = "Q4 supplier increase",
            }
        );
        var largePayload = ParseToolPayload(largeChange, out var largeIsError);

        await Assert.That(largeIsError).IsFalse();
        await Assert
            .That(largePayload.GetProperty("status").GetString())
            .IsEqualTo("pending_approval");
        var changeRequestId = largePayload.GetProperty("changeRequestId").GetString()!;
        await Assert.That(changeRequestId).StartsWith("cr_");
        await Assert
            .That(largePayload.GetProperty("reviewUrl").GetString())
            .Contains($"/admin/approvals/review/{changeRequestId}");

        // DB still has 105.00 until approved
        var current = await CallToolAsync(
            _client,
            "get_record",
            new { resource = "approval-products", key = "1" }
        );
        var currentPayload = ParseToolPayload(current, out _);
        await Assert
            .That(currentPayload.GetProperty("record").GetProperty("price").GetDecimal())
            .IsEqualTo(105.00m);

        // Act - Admin Panel Approve applies the staged update
        var (reviewHtml, token, cookie) = await GetReviewPageAsync(_client, changeRequestId);
        await Assert.That(reviewHtml).Contains("Q4 supplier increase");
        await Assert.That(reviewHtml).Contains("data-slot=\"diff\"");
        await Assert.That(reviewHtml).Contains("data-operation=\"update\"");
        await Assert.That(reviewHtml).Contains("data-slot=\"diff-field\"");
        await Assert.That(reviewHtml).Contains("105");
        await Assert.That(reviewHtml).Contains("131.25");

        var approveResponse = await PostApprovalActionAsync(
            _client,
            $"/admin/approvals/approve/{changeRequestId}",
            token,
            cookie,
            "Approved for Q4"
        );
        await Assert.That(approveResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);

        // Assert - DB is now updated and get_change_request reflects Approved
        var afterApprove = await CallToolAsync(
            _client,
            "get_record",
            new { resource = "approval-products", key = "1" }
        );
        var afterPayload = ParseToolPayload(afterApprove, out _);
        await Assert
            .That(afterPayload.GetProperty("record").GetProperty("price").GetDecimal())
            .IsEqualTo(131.25m);

        var statusCall = await CallToolAsync(
            _client,
            "get_change_request",
            new { id = changeRequestId }
        );
        var statusPayload = ParseToolPayload(statusCall, out var statusIsError);
        await Assert.That(statusIsError).IsFalse();
        await Assert.That(statusPayload.GetProperty("status").GetString()).IsEqualTo("approved");
        await Assert
            .That(statusPayload.GetProperty("reviewComment").GetString())
            .IsEqualTo("Approved for Q4");
    }

    [Test]
    public async Task DeleteRecord_AlwaysStaged_DeclineLeavesDatabaseUntouched()
    {
        // Act - stage delete
        var deleteCall = await CallToolAsync(
            _client,
            "delete_record",
            new
            {
                resource = "approval-products",
                key = "2",
                reason = "Discontinued line",
            }
        );
        var deletePayload = ParseToolPayload(deleteCall, out var deleteIsError);
        await Assert.That(deleteIsError).IsFalse();
        await Assert
            .That(deletePayload.GetProperty("status").GetString())
            .IsEqualTo("pending_approval");
        var changeRequestId = deletePayload.GetProperty("changeRequestId").GetString()!;

        // Act - decline in Admin Panel
        var (reviewHtml, token, cookie) = await GetReviewPageAsync(_client, changeRequestId);
        await Assert.That(reviewHtml).Contains("data-slot=\"diff\"");
        await Assert.That(reviewHtml).Contains("data-operation=\"delete\"");
        var declineResponse = await PostApprovalActionAsync(
            _client,
            $"/admin/approvals/decline/{changeRequestId}",
            token,
            cookie,
            "Still selling remaining stock"
        );
        await Assert.That(declineResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);

        // Assert - record still exists and change request is declined
        var getCall = await CallToolAsync(
            _client,
            "get_record",
            new { resource = "approval-products", key = "2" }
        );
        ParseToolPayload(getCall, out var getIsError);
        await Assert.That(getIsError).IsFalse();

        var statusCall = await CallToolAsync(
            _client,
            "get_change_request",
            new { id = changeRequestId }
        );
        var statusPayload = ParseToolPayload(statusCall, out _);
        await Assert.That(statusPayload.GetProperty("status").GetString()).IsEqualTo("declined");
    }

    [Test]
    public async Task CreateRecord_AlwaysStaged_CancelWithdrawsPendingRequest()
    {
        // Act - stage create
        var createCall = await CallToolAsync(
            _client,
            "create_record",
            new
            {
                resource = "approval-products",
                values = new { name = "Provisional Gadget", price = 49.00 },
                reason = "New SKU proposal",
            }
        );
        var createPayload = ParseToolPayload(createCall, out var createIsError);
        await Assert.That(createIsError).IsFalse();
        await Assert
            .That(createPayload.GetProperty("status").GetString())
            .IsEqualTo("pending_approval");
        var changeRequestId = createPayload.GetProperty("changeRequestId").GetString()!;

        // Act - cancel via MCP
        var cancelCall = await CallToolAsync(
            _client,
            "cancel_change_request",
            new { id = changeRequestId }
        );
        var cancelPayload = ParseToolPayload(cancelCall, out var cancelIsError);

        // Assert
        await Assert.That(cancelIsError).IsFalse();
        await Assert.That(cancelPayload.GetProperty("status").GetString()).IsEqualTo("cancelled");

        // Verify Approvals Index renders cleanly
        var indexResponse = await _client.GetAsync("/admin/approvals?status=all");
        await Assert.That(indexResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var indexHtml = await indexResponse.Content.ReadAsStringAsync();
        await Assert.That(indexHtml).Contains(changeRequestId);
    }

    [Test]
    public async Task ReviewPage_DetectsStaleDataWhenRecordChangesWhilePending()
    {
        // Arrange - stage a >10% price update on product #2 (original price 50.00)
        var staged = await CallToolAsync(
            _client,
            "update_record",
            new
            {
                resource = "approval-products",
                key = "2",
                values = new { price = 70.00 },
                reason = "Repositioning",
            }
        );
        var stagedPayload = ParseToolPayload(staged, out _);
        var changeRequestId = stagedPayload.GetProperty("changeRequestId").GetString()!;

        // Mutate the record directly in the DB while the proposal is pending
        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApprovalsTestDbContext>();
            var product = await db.Products.SingleAsync(p => p.Id == 2);
            product.Price = 55.00m;
            await db.SaveChangesAsync();
        }

        // Act - open Review page
        var (reviewHtml, _, _) = await GetReviewPageAsync(_client, changeRequestId);

        // Assert - stale-data warning is shown
        await Assert.That(reviewHtml).Contains("Record changed since this proposal was staged");
        await Assert.That(reviewHtml).Contains("price");
    }

    private static async Task<(string Html, string Token, string? Cookie)> GetReviewPageAsync(
        HttpClient client,
        string changeRequestId
    )
    {
        var response = await client.GetAsync($"/admin/approvals/review/{changeRequestId}");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync();

        var match = AntiForgeryTokenRegex().Match(html);
        var token = match.Success ? match.Groups[1].Value : string.Empty;
        string? cookie = null;
        if (response.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            cookie = string.Join("; ", setCookies.Select(c => c.Split(';')[0]));
        }

        return (html, token, cookie);
    }

    private static async Task<HttpResponseMessage> PostApprovalActionAsync(
        HttpClient client,
        string url,
        string token,
        string? cookie,
        string? comment
    )
    {
        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["comment"] = comment ?? string.Empty,
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(form),
        };
        if (!string.IsNullOrWhiteSpace(cookie))
        {
            request.Headers.Add("Cookie", cookie);
        }

        return await client.SendAsync(request);
    }

    [Test]
    public async Task StagedChangeRequest_RecordsClientNameFromUserAgentFallback_AndDisplaysInApprovalsUi()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(connection);
        await using var _ = app;
        using var __ = client;
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Antigravity-CLI/1.2");

        // Act
        var stageResponse = await CallToolAsync(
            client,
            "create_record",
            new
            {
                resource = "approval-products",
                values = new { name = "Client Tracked Lamp", price = 42.00m },
            }
        );
        var stagePayload = ParseToolPayload(stageResponse, out var stageIsError);
        var changeRequestId = stagePayload.GetProperty("changeRequestId").GetString()!;

        var getResponse = await CallToolAsync(
            client,
            "get_change_request",
            new { id = changeRequestId }
        );
        var getPayload = ParseToolPayload(getResponse, out var getIsError);

        var indexHtml = await client.GetStringAsync("/admin/approvals");
        var reviewHtml = await client.GetStringAsync($"/admin/approvals/review/{changeRequestId}");

        // Assert
        await Assert.That(stageIsError).IsFalse();
        await Assert.That(getIsError).IsFalse();
        await Assert
            .That(getPayload.GetProperty("clientName").GetString())
            .IsEqualTo("Antigravity-CLI/1.2");
        await Assert.That(indexHtml).Contains("via Antigravity-CLI/1.2");
        await Assert.That(reviewHtml).Contains("Client");
        await Assert.That(reviewHtml).Contains("Antigravity-CLI/1.2");
    }

    [Test]
    public async Task StagedChangeRequest_PrefersConfiguredResolveClientCallbackOverUserAgent()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(
            connection,
            mcp =>
                mcp.ResolveClient = http =>
                    http.Request.Headers["X-Verified-Client"].FirstOrDefault()
        );
        await using var _ = app;
        using var __ = client;
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Fallback-Agent/1.0");
        client.DefaultRequestHeaders.Add("X-Verified-Client", "Voyager Ops Bot");

        // Act
        var stageResponse = await CallToolAsync(
            client,
            "create_record",
            new
            {
                resource = "approval-products",
                values = new { name = "Resolved Client Lamp", price = 55.00m },
            }
        );
        var stagePayload = ParseToolPayload(stageResponse, out var stageIsError);
        var changeRequestId = stagePayload.GetProperty("changeRequestId").GetString()!;

        var getResponse = await CallToolAsync(
            client,
            "get_change_request",
            new { id = changeRequestId }
        );
        var getPayload = ParseToolPayload(getResponse, out var getIsError);

        // Assert
        await Assert.That(stageIsError).IsFalse();
        await Assert.That(getIsError).IsFalse();
        await Assert
            .That(getPayload.GetProperty("clientName").GetString())
            .IsEqualTo("Voyager Ops Bot");
    }

    private static (WebApplication App, HttpClient Client) CreateHost(
        SqliteConnection connection,
        Action<StellarAdminMcpBuilder>? configureMcp = null
    )
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        builder.Services.AddDbContext<ApprovalsTestDbContext>(options =>
            options.UseSqlite(connection)
        );
        builder.Services.AddControllersWithViews();
        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(configureMcp);

            admin.AddEfCoreResource<ApprovalProduct>(resource =>
            {
                resource.UseTitle(p => p.Name);
                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields => fields.AddAll());
                    mcp.AllowCreate(create =>
                    {
                        create.RequireApproval = true;
                        create.Fields(fields =>
                        {
                            fields.Add(p => p.Name);
                            fields.Add(p => p.Price, f => f.Required = true);
                        });
                    });
                    mcp.AllowEdit(edit =>
                    {
                        edit.RequireReason = true;
                        edit.RequireApprovalWhen(ctx =>
                            ctx.IsFieldModified(p => p.Price)
                            && Math.Abs(ctx.Proposed.Price - ctx.Original.Price)
                                / Math.Max(ctx.Original.Price, 0.01m)
                                > 0.10m
                        );
                        edit.Fields(fields =>
                        {
                            fields.Add(p => p.Name);
                            fields.Add(p => p.Price);
                        });
                        edit.Events(events =>
                        {
                            events.OnUpdating = (context, _) =>
                            {
                                var originalPrice = context.Entry.OriginalValues.GetValue<decimal>(
                                    nameof(ApprovalProduct.Price)
                                );
                                if (originalPrice > 0 && context.Entity.Price < originalPrice / 2m)
                                {
                                    context.Fail(
                                        p => p.Price,
                                        "Price cannot drop by more than 50%."
                                    );
                                }

                                return Task.CompletedTask;
                            };
                        });
                    });
                    mcp.AllowDelete(delete =>
                    {
                        delete.RequireApproval = true;
                        delete.RequireReason = true;
                    });
                });
            });
        });

        var app = builder.Build();
        app.UseRouting();
        app.MapStellarAdmin("/admin");
        app.MapStellarAdminMcp("/admin/mcp");

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApprovalsTestDbContext>();
            db.Database.EnsureCreated();
            db.Products.AddRange(
                new ApprovalProduct
                {
                    Id = 1,
                    Name = "Alpha Lamp",
                    Price = 100.00m,
                },
                new ApprovalProduct
                {
                    Id = 2,
                    Name = "Beta Stand",
                    Price = 50.00m,
                }
            );
            db.SaveChanges();
        }

        app.StartAsync().GetAwaiter().GetResult();
        var client = app.GetTestServer().CreateClient();
        return (app, client);
    }

    [Test]
    public async Task ApplyApprovedAsync_ReturnsOperationNotAllowed_WhenMcpIsReadOnly()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<ApprovalsTestDbContext>(options =>
            options.UseSqlite(connection)
        );
        builder.Services.AddControllersWithViews();

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp => mcp.ReadOnly = true);
            admin.AddEfCoreResource<ApprovalProduct>(
                "approval-products",
                resource =>
                {
                    resource.EnableMcp(mcp =>
                    {
                        mcp.Fields(f => f.AddAll());
                        mcp.AllowCreate(c => c.Fields(f => f.AddAll()));
                    });
                }
            );
        });

        await using var app = builder.Build();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApprovalsTestDbContext>();
        db.Database.EnsureCreated();

        var adapter = scope
            .ServiceProvider.GetServices<IMcpResourceAdapter>()
            .Single(a => a.Slug == "approval-products");
        var staged = new McpChangeRequest
        {
            Id = Guid.NewGuid().ToString("N"),
            Resource = "approval-products",
            ResourceSingularLabel = "Approval Product",
            Operation = McpMutationOperation.Create,
            Summary = "Create Blocked",
            PayloadJson = """{"name":"Blocked","price":12.50}""",
        };

        // Act
        var outcome = await adapter.ApplyApprovedAsync(staged, CancellationToken.None);

        // Assert
        await Assert.That(outcome.IsSuccess).IsFalse();
        await Assert.That(outcome.Error!.Error).IsEqualTo("operation_not_allowed");
    }

    private static async Task<JsonDocument> CallToolAsync(
        HttpClient client,
        string name,
        object arguments
    ) =>
        await SendRpcAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "tools/call",
                @params = new { name, arguments },
            }
        );

    private static async Task<JsonDocument> SendRpcAsync(HttpClient client, object payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"
            ),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await client.SendAsync(request);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync();

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (string.Equals(mediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            var dataLine = raw.Split('\n')
                .FirstOrDefault(line => line.StartsWith("data:", StringComparison.Ordinal));
            var json = dataLine is not null ? dataLine["data:".Length..].Trim() : raw;
            return JsonDocument.Parse(json);
        }

        return JsonDocument.Parse(raw);
    }

    private static JsonElement ParseToolPayload(JsonDocument rpcResponse, out bool isError)
    {
        var result = rpcResponse.RootElement.GetProperty("result");
        isError =
            result.TryGetProperty("isError", out var errProp)
            && errProp.ValueKind == JsonValueKind.True;
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    [GeneratedRegex(
        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex AntiForgeryTokenRegex();

    private sealed class ApprovalsTestDbContext(DbContextOptions<ApprovalsTestDbContext> options)
        : DbContext(options)
    {
        public DbSet<ApprovalProduct> Products => Set<ApprovalProduct>();
    }

    private sealed class ApprovalProduct
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0.01, 1_000_000)]
        public decimal Price { get; set; }
    }
}
