using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin;
using StellarAdmin.Mcp;
using StellarAdmin.Mcp.IntegrationTests.Fixtures;

namespace StellarAdmin.Mcp.IntegrationTests;

public class McpCoreServerTests
{
    [Test]
    public async Task StellarAdminMcpAssembly_DoesNotReferenceEntityFrameworkCore()
    {
        // Arrange
        var assembly = typeof(StellarAdminMcpBuilder).Assembly;

        // Act
        var referencedNames = assembly
            .GetReferencedAssemblies()
            .Select(name => name.Name)
            .ToArray();

        // Assert
        await Assert.That(referencedNames).DoesNotContain("Microsoft.EntityFrameworkCore");
        await Assert.That(referencedNames).DoesNotContain("StellarAdmin.EntityFrameworkCore");
    }

    [Test]
    public async Task MapStellarAdminMcp_WithoutEfCorePackage_RespondsToInitializeAndListResources()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        using var initResponse = await SendMcpRequestAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2025-03-26",
                    capabilities = new { },
                    clientInfo = new { name = "core-test", version = "1.0.0" },
                },
            }
        );
        using var listResourcesResponse = await SendMcpRequestAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new { name = "list_resources", arguments = new { } },
            }
        );

        // Assert
        await Assert.That(initResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var initJson = await ReadMcpJsonPayloadAsync(initResponse);
        await Assert
            .That(
                initJson
                    .GetProperty("result")
                    .GetProperty("serverInfo")
                    .GetProperty("name")
                    .GetString()
            )
            .IsEqualTo("Core MCP Test");

        await Assert.That(listResourcesResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var listJson = await ReadMcpJsonPayloadAsync(listResourcesResponse);
        var contentText = listJson
            .GetProperty("result")
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString();
        using var payload = JsonDocument.Parse(contentText!);
        await Assert
            .That(payload.RootElement.GetProperty("resources").GetArrayLength())
            .IsEqualTo(0);
    }

    [Test]
    public async Task ApprovalsUi_WithInMemoryStore_RendersInboxAndReviewPages()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        var store = host.Services.GetRequiredService<IMcpApprovalStore>();
        var request = new McpChangeRequest
        {
            Id = "cr_coretest0001",
            Resource = "customers",
            ResourceSingularLabel = "Customer",
            Operation = McpMutationOperation.Update,
            RecordKey = "42",
            RecordTitle = "Ada Lovelace",
            Summary = "Update Customer #42 tier",
            Reason = "Annual renewal",
            RequestedBy = "agent@example.com",
            ClientName = "TestClient",
            FieldDiffs = [new McpFieldDiff("tier", "Standard", "Enterprise", "Tier")],
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(12),
        };
        await store.AddAsync(request);
        using var client = host.GetTestClient();

        // Act
        using var inboxResponse = await client.GetAsync("/admin/approvals");
        var inboxHtml = await inboxResponse.Content.ReadAsStringAsync();
        using var reviewResponse = await client.GetAsync($"/admin/approvals/review/{request.Id}");
        var reviewHtml = await reviewResponse.Content.ReadAsStringAsync();

        // Assert
        await Assert.That(inboxResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(inboxHtml).Contains("Update Customer #42 tier");
        await Assert.That(reviewResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(reviewHtml).Contains("Annual renewal");
        await Assert.That(reviewHtml).Contains("Enterprise");
    }

    [Test]
    public async Task InMemoryMcpApprovalStore_ListAsync_FiltersExpiredPendingRequests()
    {
        // Arrange
        var sut = new InMemoryMcpApprovalStore();
        var active = new McpChangeRequest
        {
            Id = "cr_active000001",
            Resource = "customers",
            ResourceSingularLabel = "Customer",
            Operation = McpMutationOperation.Create,
            Summary = "Create active customer",
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(2),
        };
        var expired = new McpChangeRequest
        {
            Id = "cr_expired00001",
            Resource = "customers",
            ResourceSingularLabel = "Customer",
            Operation = McpMutationOperation.Delete,
            Summary = "Delete expired customer",
            CreatedAt = DateTimeOffset.UtcNow.AddHours(-3),
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(-1),
        };
        await sut.AddAsync(active);
        await sut.AddAsync(expired);

        // Act
        var pendingList = await sut.ListAsync(McpApprovalStatus.Pending);
        var expiredList = await sut.ListAsync(McpApprovalStatus.Expired);

        // Assert
        await Assert.That(pendingList.Count).IsEqualTo(1);
        await Assert.That(pendingList[0].Id).IsEqualTo(active.Id);
        await Assert.That(expiredList.Count).IsEqualTo(1);
        await Assert.That(expiredList[0].Id).IsEqualTo(expired.Id);
    }

    [Test]
    public async Task AddMcp_InvokesConfigureOnce_AndHonorsEnableApprovalsUiFalse()
    {
        // Arrange
        var configureCalls = 0;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllersWithViews();
        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp =>
            {
                configureCalls++;
                mcp.EnableApprovalsUi = false;
            });
        });

        await using var app = builder.Build();
        app.UseRouting();
        app.MapStellarAdmin("/admin");
        app.MapStellarAdminMcp("/admin/mcp");
        await app.StartAsync();
        using var client = app.GetTestClient();

        // Act
        using var inboxResponse = await client.GetAsync("/admin/approvals");

        // Assert
        await Assert.That(configureCalls).IsEqualTo(1);
        await Assert.That(inboxResponse.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task CallToolAsync_SingleResourceTools_AuthorizeOnlyTargetResourceAndOperation()
    {
        // Arrange
        var evaluatedPolicies = new List<string>();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllersWithViews();
        builder.Services.AddAuthorization(options =>
        {
            foreach (
                var name in new[]
                {
                    "widgets.read",
                    "widgets.create",
                    "widgets.edit",
                    "widgets.delete",
                    "catalog.read",
                }
            )
            {
                var policyName = name;
                options.AddPolicy(
                    policyName,
                    policy =>
                        policy.RequireAssertion(_ =>
                        {
                            evaluatedPolicies.Add(policyName);
                            return true;
                        })
                );
            }
        });
        builder.Services.AddSingleton<InMemoryWidgetStore>();
        builder.Services.AddSingleton<ReadOnlyCatalogDataSource>();
        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp();
            admin.AddResource<Widget>(
                "widgets",
                resource =>
                {
                    resource.UseDataSource<WidgetCrudDataSource>();
                    resource.UseKey(w => w.Id);
                    resource.UseTitle(w => w.Name);
                    resource.EnableMcp(mcp =>
                    {
                        mcp.RequireAuthorization("widgets.read");
                        mcp.AllowCreate(c =>
                        {
                            c.RequireAuthorization("widgets.create");
                            c.Fields(f =>
                            {
                                f.Add(w => w.Name);
                                f.Add(w => w.Category);
                                f.Add(w => w.Price);
                            });
                        });
                        mcp.AllowEdit(e => e.RequireAuthorization("widgets.edit"));
                        mcp.AllowDelete(d => d.RequireAuthorization("widgets.delete"));
                    });
                }
            );
            admin.AddResource<CatalogItem>(
                "catalog",
                resource =>
                {
                    resource.UseDataSource<ReadOnlyCatalogDataSource>();
                    resource.UseKey(c => c.Code);
                    resource.UseTitle(c => c.Title);
                    resource.EnableMcp(mcp => mcp.RequireAuthorization("catalog.read"));
                }
            );
        });

        await using var app = builder.Build();
        app.UseRouting();
        app.MapStellarAdmin("/admin");
        app.MapStellarAdminMcp("/admin/mcp");
        await app.StartAsync();

        var store = app.Services.GetRequiredService<IMcpApprovalStore>();
        await store.AddAsync(
            new McpChangeRequest
            {
                Id = "cr_targeted001",
                Resource = "widgets",
                ResourceSingularLabel = "Widget",
                Operation = McpMutationOperation.Update,
                Summary = "Update Widget",
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
            }
        );

        using var client = app.GetTestClient();

        // Act & Assert 1: list_records checks only widgets.read
        evaluatedPolicies.Clear();
        using var listResponse = await SendMcpRequestAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "tools/call",
                @params = new { name = "list_records", arguments = new { resource = "widgets" } },
            }
        );
        await Assert.That(listResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(evaluatedPolicies).IsEquivalentTo(["widgets.read"]);

        // Act & Assert 2: create_record checks only widgets.read + widgets.create
        evaluatedPolicies.Clear();
        using var createResponse = await SendMcpRequestAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 2,
                method = "tools/call",
                @params = new
                {
                    name = "create_record",
                    arguments = new
                    {
                        resource = "widgets",
                        values = new { name = "Targeted", category = "Test", price = 9.99 },
                    },
                },
            }
        );
        await Assert.That(createResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(evaluatedPolicies).IsEquivalentTo(["widgets.read", "widgets.create"]);

        // Act & Assert 3: get_change_request checks only widgets.read
        evaluatedPolicies.Clear();
        using var crResponse = await SendMcpRequestAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 3,
                method = "tools/call",
                @params = new
                {
                    name = "get_change_request",
                    arguments = new { id = "cr_targeted001" },
                },
            }
        );
        await Assert.That(crResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(evaluatedPolicies).IsEquivalentTo(["widgets.read"]);
    }

    private static async Task<WebApplication> CreateHostAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllersWithViews();
        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp =>
            {
                mcp.ServerName = "Core MCP Test";
                mcp.ServerVersion = "1.0.0";
            });
        });

        var app = builder.Build();
        app.UseRouting();
        app.MapStellarAdmin("/admin");
        app.MapStellarAdminMcp("/admin/mcp");
        await app.StartAsync();
        return app;
    }

    private static async Task<HttpResponseMessage> SendMcpRequestAsync(
        HttpClient client,
        object payload
    )
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"
            ),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> ReadMcpJsonPayloadAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var contentType = response.Content.Headers.ContentType?.MediaType;
        if (string.Equals(contentType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            var dataLine = body.Split('\n')
                .Select(line => line.TrimEnd('\r'))
                .First(line => line.StartsWith("data:", StringComparison.Ordinal));
            body = dataLine["data:".Length..].Trim();
        }

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.Clone();
    }
}
