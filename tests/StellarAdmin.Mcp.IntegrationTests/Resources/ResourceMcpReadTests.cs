using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Mcp.IntegrationTests.Fixtures;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.IntegrationTests.Resources;

public sealed class ResourceMcpReadTests
{
    [Test]
    public async Task ListResources_ExposesNonEfCoreResourcesWithExpectedCapabilities()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var payload = await CallToolAsync(client, "list_resources", new { });
        var resources = payload.GetProperty("resources").EnumerateArray().ToArray();

        // Assert
        await Assert.That(resources.Length).IsEqualTo(2);

        var widgets = resources.Single(r => r.GetProperty("resource").GetString() == "widgets");
        await Assert.That(widgets.GetProperty("capabilities").GetProperty("read").GetBoolean()).IsTrue();
        await Assert.That(widgets.GetProperty("capabilities").GetProperty("create").GetBoolean()).IsFalse();

        var catalog = resources.Single(r => r.GetProperty("resource").GetString() == "catalog");
        await Assert.That(catalog.GetProperty("capabilities").GetProperty("read").GetBoolean()).IsTrue();
    }

    [Test]
    public async Task DescribeResource_DefaultsFilterableAndSortableToFalseAndHonorsOptInAndAllowedOperators()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var payload = await CallToolAsync(
            client,
            "describe_resource",
            new { resource = "widgets" }
        );
        var fields = payload
            .GetProperty("fields")
            .EnumerateArray()
            .ToDictionary(f => f.GetProperty("name").GetString()!, StringComparer.OrdinalIgnoreCase);

        // Assert
        await Assert.That(fields.ContainsKey("secretCode")).IsFalse();

        await Assert.That(fields["name"].GetProperty("filterable").GetBoolean()).IsFalse();
        await Assert.That(fields["name"].GetProperty("sortable").GetBoolean()).IsTrue();

        await Assert.That(fields["category"].GetProperty("filterable").GetBoolean()).IsTrue();
        var categoryOps = fields["category"]
            .GetProperty("filterOperators")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToArray();
        await Assert.That(categoryOps).IsEquivalentTo(["eq", "in"]);

        await Assert.That(fields["price"].GetProperty("filterable").GetBoolean()).IsTrue();
        await Assert.That(fields["price"].GetProperty("sortable").GetBoolean()).IsTrue();

        await Assert.That(fields["notes"].GetProperty("filterable").GetBoolean()).IsTrue();
        var notesOps = fields["notes"]
            .GetProperty("filterOperators")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToArray();
        await Assert.That(notesOps).Contains("isNull");

        var scopes = payload.GetProperty("scopes").EnumerateArray().ToArray();
        await Assert.That(scopes.Length).IsEqualTo(2);
        await Assert.That(payload.GetProperty("search").GetProperty("enabled").GetBoolean()).IsTrue();
    }

    [Test]
    public async Task ListRecords_AppliesScopeSearchFiltersSortAndPaging()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var payload = await CallToolAsync(
            client,
            "list_records",
            new
            {
                resource = "widgets",
                scope = "active",
                filters = new object[]
                {
                    new { field = "category", op = "eq", value = "Hardware" },
                    new { field = "price", op = "gte", value = 10 },
                },
                sort = new { field = "price", direction = "desc" },
                page = 1,
                pageSize = 1,
            }
        );

        // Assert
        await Assert.That(payload.GetProperty("scope").GetString()).IsEqualTo("active");
        await Assert.That(payload.GetProperty("totalCount").GetInt64()).IsEqualTo(2);
        await Assert.That(payload.GetProperty("hasMore").GetBoolean()).IsTrue();

        var records = payload.GetProperty("records").EnumerateArray().ToArray();
        await Assert.That(records.Length).IsEqualTo(1);
        await Assert.That(records[0].GetProperty("name").GetString()).IsEqualTo("Cogwheel");
        await Assert.That(records[0].GetProperty("price").GetDecimal()).IsEqualTo(45.00m);
    }

    [Test]
    public async Task ListRecords_RejectsNonFilterableFieldAndDisallowedOperatorWithHelpfulHint()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var nonFilterable = await CallToolAsync(
            client,
            "list_records",
            new
            {
                resource = "widgets",
                filters = new object[] { new { field = "name", op = "eq", value = "Sprocket" } },
            }
        );
        var badOperator = await CallToolAsync(
            client,
            "list_records",
            new
            {
                resource = "widgets",
                filters = new object[]
                {
                    new { field = "category", op = "contains", value = "Hard" },
                },
            }
        );

        // Assert
        await Assert.That(nonFilterable.GetProperty("error").GetString()).IsEqualTo("field_not_filterable");
        await Assert.That(nonFilterable.GetProperty("hint").GetString()).Contains("category");

        await Assert.That(badOperator.GetProperty("error").GetString()).IsEqualTo("invalid_filter_operator");
        await Assert.That(badOperator.GetProperty("hint").GetString()).Contains("eq, in");
    }

    [Test]
    public async Task ListRecords_RejectsNonSortableFieldWithHelpfulHint()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var result = await CallToolAsync(
            client,
            "list_records",
            new
            {
                resource = "widgets",
                sort = new { field = "category", direction = "asc" },
            }
        );

        // Assert
        await Assert.That(result.GetProperty("error").GetString()).IsEqualTo("field_not_sortable");
        await Assert.That(result.GetProperty("hint").GetString()).Contains("price");
    }

    [Test]
    public async Task GetRecord_UsesFindAsyncWhenDataSourceImplementsViewHandler()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        var store = host.Services.GetRequiredService<InMemoryWidgetStore>();
        using var client = host.GetTestClient();

        // Act
        var payload = await CallToolAsync(
            client,
            "get_record",
            new { resource = "widgets", key = "2" }
        );

        // Assert
        await Assert.That(store.FindCalls).IsEqualTo(1);
        await Assert.That(payload.GetProperty("key").GetString()).IsEqualTo("2");
        await Assert.That(payload.GetProperty("title").GetString()).IsEqualTo("Cogwheel");
        await Assert
            .That(payload.GetProperty("record").GetProperty("category").GetString())
            .IsEqualTo("Hardware");
    }

    [Test]
    public async Task GetRecord_FallsBackToListAsyncWithKeysWhenNoViewHandler()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var found = await CallToolAsync(
            client,
            "get_record",
            new { resource = "catalog", key = "CAT-02" }
        );
        var missing = await CallToolAsync(
            client,
            "get_record",
            new { resource = "catalog", key = "NOPE" }
        );

        // Assert
        await Assert.That(found.GetProperty("key").GetString()).IsEqualTo("CAT-02");
        await Assert.That(found.GetProperty("title").GetString()).IsEqualTo("Beta");
        await Assert.That(missing.GetProperty("error").GetString()).IsEqualTo("not_found");
    }

    [Test]
    public async Task GetRecord_UsesExplicitViewHandlerWhenConfigured()
    {
        // Arrange
        await using var host = await CreateHostAsync(useExplicitViewHandler: true);
        var tracker = host.Services.GetRequiredService<HandlerInvocationTracker>();
        using var client = host.GetTestClient();

        // Act
        var payload = await CallToolAsync(
            client,
            "get_record",
            new { resource = "widgets", key = "1" }
        );

        // Assert
        await Assert.That(tracker.ViewCalled).IsTrue();
        await Assert.That(payload.GetProperty("title").GetString()).IsEqualTo("Sprocket");
    }

    [Test]
    public async Task ListRecords_UnknownFieldAndDisabledSearch_UseCanonicalErrorCodes()
    {
        // Arrange
        await using var host = await CreateHostAsync();
        using var client = host.GetTestClient();

        // Act
        var unknownFieldPayload = await CallToolAsync(
            client,
            "list_records",
            new { resource = "catalog", fields = new[] { "doesNotExist" } }
        );
        var disabledSearchPayload = await CallToolAsync(
            client,
            "list_records",
            new { resource = "catalog", search = "bolt" }
        );

        // Assert
        await Assert
            .That(unknownFieldPayload.GetProperty("error").GetString())
            .IsEqualTo("invalid_fields");
        await Assert
            .That(disabledSearchPayload.GetProperty("error").GetString())
            .IsEqualTo("search_not_enabled");
    }

    private static async Task<WebApplication> CreateHostAsync(bool useExplicitViewHandler = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllersWithViews();
        builder.Services.AddSingleton<InMemoryWidgetStore>();
        builder.Services.AddSingleton<HandlerInvocationTracker>();

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp =>
            {
                mcp.ServerName = "Read Test MCP";
                mcp.ServerVersion = "1.0.0";
            });

            admin.AddResource<Widget>(
                "widgets",
                resource =>
                {
                    resource.UseDataSource<WidgetCrudDataSource>();
                    resource.UseKey(w => w.Id);
                    resource.UseTitle(w => w.Name);
                    resource.EnableMcp(mcp =>
                    {
                        mcp.Description = "In-memory widgets.";
                        mcp.DefaultSortBy(w => w.Name);
                        if (useExplicitViewHandler)
                        {
                            mcp.UseViewHandler<CustomWidgetViewHandler>();
                        }

                        mcp.Fields(fields =>
                        {
                            fields.AddAll().Exclude(w => w.SecretCode);
                            fields.Configure(w => w.Name, f => f.Sortable = true);
                            fields.Configure(
                                w => w.Category,
                                f =>
                                {
                                    f.Filterable = true;
                                    f.AllowedOperators =
                                    [
                                        ResourceFilterOperator.Eq,
                                        ResourceFilterOperator.In,
                                    ];
                                }
                            );
                            fields.Configure(
                                w => w.Price,
                                f =>
                                {
                                    f.Filterable = true;
                                    f.Sortable = true;
                                }
                            );
                            fields.Configure(w => w.Notes, f => f.Filterable = true);
                        });
                        mcp.EnableScopes(scopes =>
                        {
                            scopes.Add("active", "Active");
                            scopes.Add("draft", "Draft");
                        });
                        mcp.EnableSearch(s => s.Description = "Searches name and category.");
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
                    resource.EnableMcp();
                }
            );
        });

        var app = builder.Build();
        app.UseRouting();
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
}
