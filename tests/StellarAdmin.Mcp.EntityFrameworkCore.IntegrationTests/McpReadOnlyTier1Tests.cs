using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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

public class McpReadOnlyTier1Tests : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly WebApplication _app;
    private readonly HttpClient _client;

    public McpReadOnlyTier1Tests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<TestMcpDbContext>(options => options.UseSqlite(_connection));
        builder
            .Services.AddAuthorizationBuilder()
            .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
        builder.Services.AddControllersWithViews();

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp =>
            {
                mcp.ServerName = "Test Admin MCP";
                mcp.ServerVersion = "1.2.3";
                mcp.DefaultPageSize = 10;
                mcp.MaxPageSize = 25;
            });

            admin.AddEfCoreResource<TestCategory>(resource =>
            {
                resource.UseTitle(c => c.Name);
                resource.EnableMcp(mcp =>
                {
                    mcp.Description = "Product categories.";
                    mcp.DefaultSortBy(c => c.Name);
                    mcp.Fields(fields => fields.AddAll());
                });
            });

            admin.AddEfCoreResource<TestTag>(resource =>
            {
                resource.UseTitle(t => t.Name);
            });

            admin.AddEfCoreResource<TestProduct>(resource =>
            {
                resource.UseTitle(p =>
                    p.Category != null ? $"{p.Category.Name} / {p.Name}" : p.Name
                );
                resource.Events(events =>
                    events.OnQuerying = (ctx, _) =>
                    {
                        ctx.Query = ctx.Query.Where(p => !p.IsDeleted);
                        return Task.CompletedTask;
                    }
                );
                resource.EnableMcp(mcp =>
                {
                    mcp.Description = "Catalog products.";
                    mcp.DefaultSortBy(p => p.Name);
                    mcp.Fields(fields =>
                    {
                        fields.AddAll().Exclude(p => p.InternalCostPrice).Exclude(p => p.IsDeleted);
                        fields.Add(p => p.Category);
                        fields.Add(p => p.Tags);
                        fields.Configure(p => p.Details.Sku, f => f.Description = "Warehouse SKU.");
                    });
                    mcp.EnableScopes(scopes =>
                    {
                        scopes.Add("all", "All products");
                        scopes.Add("under-50", "Under 50", p => p.Price < 50m);
                        scopes.Add("premium", "Premium", p => p.Price >= 100m);
                        scopes.DefaultScope = "all";
                    });
                    mcp.EnableSearch(
                        term =>
                            p =>
                                p.Name.Contains(term)
                                || (p.Details.Sku != null && p.Details.Sku.Contains(term)),
                        search => search.Description = "Search by product name or SKU."
                    );
                });
            });

            // Registered in StellarAdmin, NOT enabled for MCP
            admin.AddEfCoreResource<TestSecretNote>(_ => { });

            // Enabled for MCP, but gated behind AdminOnly policy (anonymous caller won't see it)
            admin.AddEfCoreResource<TestAuditEntry>(resource =>
            {
                resource.EnableMcp(mcp =>
                {
                    mcp.RequireAuthorization("AdminOnly");
                    mcp.Fields(fields => fields.AddAll());
                });
            });
        });

        _app = builder.Build();
        _app.UseRouting();
        _app.UseAuthorization();
        _app.MapStellarAdmin();
        _app.MapStellarAdminMcp("/admin/mcp");

        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestMcpDbContext>();
            db.Database.EnsureCreated();

            var hardware = new TestCategory { Name = "Hardware" };
            var software = new TestCategory { Name = "Software" };
            var featured = new TestTag { Name = "Featured" };
            var clearance = new TestTag { Name = "Clearance" };

            db.Categories.AddRange(hardware, software);
            db.Tags.AddRange(featured, clearance);
            db.Products.AddRange(
                new TestProduct
                {
                    Name = "Alpha Widget",
                    Price = 25m,
                    InternalCostPrice = 5m,
                    Details = new() { Sku = "WDG-001" },
                    Category = hardware,
                    Tags = [featured],
                },
                new TestProduct
                {
                    Name = "Beta Gadget",
                    Price = 75m,
                    InternalCostPrice = 20m,
                    Details = new() { Sku = "GDG-002" },
                    Category = hardware,
                    Tags = [featured, clearance],
                },
                new TestProduct
                {
                    Name = "Gamma Suite",
                    Price = 199m,
                    InternalCostPrice = 10m,
                    Details = new() { Sku = "SFT-003" },
                    Category = software,
                    Tags = [],
                },
                new TestProduct
                {
                    Name = "Deleted Prototype",
                    Price = 10m,
                    InternalCostPrice = 1m,
                    IsDeleted = true,
                    Details = new() { Sku = "DEL-999" },
                    Category = hardware,
                }
            );
            db.SaveChanges();
        }

        _app.StartAsync().GetAwaiter().GetResult();
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task Initialize_ReturnsServerInfoAndInstructions()
    {
        // Act
        using var response = await SendMcpRequestAsync(
            "initialize",
            new
            {
                protocolVersion = "2025-03-26",
                capabilities = new { },
                clientInfo = new { name = "test-client", version = "1.0.0" },
            }
        );

        // Assert
        var result = response.RootElement.GetProperty("result");
        var serverInfo = result.GetProperty("serverInfo");
        await Assert.That(serverInfo.GetProperty("name").GetString()).IsEqualTo("Test Admin MCP");
        await Assert.That(serverInfo.GetProperty("version").GetString()).IsEqualTo("1.2.3");
        await Assert
            .That(result.GetProperty("instructions").GetString())
            .Contains("list_resources");
    }

    [Test]
    public async Task ListTools_ReturnsReadOnlyTier1ToolsWithDynamicResourceEnum()
    {
        // Act
        using var response = await SendMcpRequestAsync("tools/list", new { });

        // Assert
        var tools = response.RootElement.GetProperty("result").GetProperty("tools");
        var names = tools
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .ToArray();

        await Assert
            .That(names)
            .IsEquivalentTo(["list_resources", "describe_resource", "list_records", "get_record"]);

        foreach (var tool in tools.EnumerateArray())
        {
            var annotations = tool.GetProperty("annotations");
            await Assert.That(annotations.GetProperty("readOnlyHint").GetBoolean()).IsTrue();
            await Assert.That(annotations.GetProperty("destructiveHint").GetBoolean()).IsFalse();
            await Assert.That(annotations.GetProperty("idempotentHint").GetBoolean()).IsTrue();
        }

        var listRecordsTool = tools
            .EnumerateArray()
            .Single(t => t.GetProperty("name").GetString() == "list_records");
        var resourceEnum = listRecordsTool
            .GetProperty("inputSchema")
            .GetProperty("properties")
            .GetProperty("resource")
            .GetProperty("enum")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToArray();

        // Only authorized MCP-enabled resources appear; TestSecretNote (not enabled) and TestAuditEntry (AdminOnly) are pruned
        await Assert.That(resourceEnum).IsEquivalentTo(["test-categories", "test-products"]);
    }

    [Test]
    public async Task DescribeResource_ReturnsFieldsScopesSearchAndExcludesHiddenProperties()
    {
        // Act
        var (isError, payload) = await CallToolAsync(
            "describe_resource",
            new { resource = "test-products" }
        );

        // Assert
        await Assert.That(isError).IsFalse();
        using (payload)
        {
            var root = payload.RootElement;
            await Assert.That(root.GetProperty("resource").GetString()).IsEqualTo("test-products");
            await Assert
                .That(root.GetProperty("search").GetProperty("enabled").GetBoolean())
                .IsTrue();

            var scopes = root.GetProperty("scopes")
                .EnumerateArray()
                .Select(s => s.GetProperty("key").GetString()!)
                .ToArray();
            await Assert.That(scopes).IsEquivalentTo(["all", "under-50", "premium"]);

            var fields = root.GetProperty("fields").EnumerateArray().ToArray();
            var fieldNames = fields.Select(f => f.GetProperty("name").GetString()!).ToArray();

            await Assert.That(fieldNames).Contains("name");
            await Assert.That(fieldNames).Contains("price");
            await Assert.That(fieldNames).Contains("details.sku");
            await Assert.That(fieldNames).Contains("category");
            await Assert.That(fieldNames).Contains("tags");
            await Assert.That(fieldNames).DoesNotContain("internalCostPrice");
            await Assert.That(fieldNames).DoesNotContain("isDeleted");

            var categoryField = fields.Single(f => f.GetProperty("name").GetString() == "category");
            await Assert.That(categoryField.GetProperty("type").GetString()).IsEqualTo("reference");
            await Assert
                .That(categoryField.GetProperty("referenceResource").GetString())
                .IsEqualTo("test-categories");
            await Assert.That(categoryField.GetProperty("filterable").GetBoolean()).IsFalse();
        }
    }

    [Test]
    public async Task ListRecords_CascadesOnQuerying_AndSupportsScopesSearchFiltersSortAndProjection()
    {
        // Act 1: Default list excludes soft-deleted record via OnQuerying and hides excluded fields
        var (isError1, payload1) = await CallToolAsync(
            "list_records",
            new
            {
                resource = "test-products",
                sort = new { field = "price", direction = "desc" },
                fields = new[] { "name", "price", "details.sku", "category", "tags" },
            }
        );

        // Assert 1
        await Assert.That(isError1).IsFalse();
        using (payload1)
        {
            var root = payload1.RootElement;
            await Assert.That(root.GetProperty("totalCount").GetInt64()).IsEqualTo(3);
            await Assert.That(root.GetProperty("hasMore").GetBoolean()).IsFalse();

            var records = root.GetProperty("records").EnumerateArray().ToArray();
            await Assert.That(records.Length).IsEqualTo(3);
            await Assert.That(records[0].GetProperty("name").GetString()).IsEqualTo("Gamma Suite");
            await Assert.That(records[2].GetProperty("name").GetString()).IsEqualTo("Alpha Widget");
            await Assert
                .That(records[2].GetProperty("title").GetString())
                .IsEqualTo("Hardware / Alpha Widget");
            await Assert
                .That(records[2].GetProperty("details.sku").GetString())
                .IsEqualTo("WDG-001");
            await Assert
                .That(records[2].GetProperty("category").GetProperty("title").GetString())
                .IsEqualTo("Hardware");
            await Assert.That(records[2].TryGetProperty("internalCostPrice", out _)).IsFalse();
        }

        // Act 2: Scope + filter + search
        var (isError2, payload2) = await CallToolAsync(
            "list_records",
            new
            {
                resource = "test-products",
                scope = "under-50",
                search = "WDG",
                filters = new object[]
                {
                    new
                    {
                        field = "price",
                        op = "gte",
                        value = 20,
                    },
                },
            }
        );

        // Assert 2
        await Assert.That(isError2).IsFalse();
        using (payload2)
        {
            var records = payload2.RootElement.GetProperty("records").EnumerateArray().ToArray();
            await Assert.That(records.Length).IsEqualTo(1);
            await Assert.That(records[0].GetProperty("name").GetString()).IsEqualTo("Alpha Widget");
        }
    }

    [Test]
    public async Task GetRecord_ReturnsSingleRecord_AndHidesSoftDeletedRecord()
    {
        // Arrange: find Alpha Widget key and Deleted Prototype key
        int activeId;
        int deletedId;
        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestMcpDbContext>();
            activeId = db.Products.Single(p => p.Name == "Alpha Widget").Id;
            deletedId = db.Products.Single(p => p.Name == "Deleted Prototype").Id;
        }

        // Act 1: active record
        var (isError1, payload1) = await CallToolAsync(
            "get_record",
            new { resource = "test-products", key = activeId.ToString() }
        );

        // Assert 1
        await Assert.That(isError1).IsFalse();
        using (payload1)
        {
            var root = payload1.RootElement;
            await Assert.That(root.GetProperty("key").GetString()).IsEqualTo(activeId.ToString());
            await Assert
                .That(root.GetProperty("title").GetString())
                .IsEqualTo("Hardware / Alpha Widget");
            var record = root.GetProperty("record");
            await Assert.That(record.GetProperty("details.sku").GetString()).IsEqualTo("WDG-001");
            await Assert
                .That(
                    record
                        .GetProperty("tags")
                        .EnumerateArray()
                        .Single()
                        .GetProperty("title")
                        .GetString()
                )
                .IsEqualTo("Featured");
        }

        // Act 2: soft-deleted record should be not_found due to OnQuerying
        var (isError2, payload2) = await CallToolAsync(
            "get_record",
            new { resource = "test-products", key = deletedId.ToString() }
        );

        // Assert 2
        await Assert.That(isError2).IsTrue();
        using (payload2)
        {
            await Assert
                .That(payload2.RootElement.GetProperty("error").GetString())
                .IsEqualTo("not_found");
        }
    }

    [Test]
    public async Task InvalidScopeOrOperator_ReturnsSelfCorrectingErrorWithHint()
    {
        // Act 1: invalid scope
        var (isError1, payload1) = await CallToolAsync(
            "list_records",
            new { resource = "test-products", scope = "nonexistent" }
        );

        // Assert 1
        await Assert.That(isError1).IsTrue();
        using (payload1)
        {
            await Assert
                .That(payload1.RootElement.GetProperty("error").GetString())
                .IsEqualTo("invalid_scope");
            await Assert
                .That(payload1.RootElement.GetProperty("hint").GetString())
                .Contains("under-50");
        }

        // Act 2: invalid operator on numeric field
        var (isError2, payload2) = await CallToolAsync(
            "list_records",
            new
            {
                resource = "test-products",
                filters = new object[]
                {
                    new
                    {
                        field = "price",
                        op = "contains",
                        value = "50",
                    },
                },
            }
        );

        // Assert 2
        await Assert.That(isError2).IsTrue();
        using (payload2)
        {
            await Assert
                .That(payload2.RootElement.GetProperty("error").GetString())
                .IsEqualTo("invalid_filter_operator");
            await Assert.That(payload2.RootElement.GetProperty("hint").GetString()).Contains("gte");
        }
    }

    [Test]
    public async Task ListRecords_FiltersShortAndByteFields_AndHonorsConfiguredAllowedOperators()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<SmallIntMcpDbContext>(options =>
            options.UseSqlite(connection)
        );
        builder.Services.AddControllersWithViews();

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp();
            admin.AddEfCoreResource<SmallIntMetric>(
                "metrics",
                resource =>
                {
                    resource.EnableMcp(mcp =>
                    {
                        mcp.DefaultSortBy(m => m.Id);
                        mcp.Fields(fields =>
                        {
                            fields.AddAll();
                            fields.Configure(
                                m => m.Code,
                                f =>
                                {
                                    f.AllowedOperators =
                                    [
                                        ResourceFilterOperator.Eq,
                                        ResourceFilterOperator.In,
                                    ];
                                }
                            );
                        });
                    });
                }
            );
        });

        await using var app = builder.Build();
        app.UseRouting();
        app.MapStellarAdmin("/admin");
        app.MapStellarAdminMcp("/admin/mcp");

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmallIntMcpDbContext>();
            db.Database.EnsureCreated();
            db.Metrics.AddRange(
                new SmallIntMetric
                {
                    Id = 1,
                    Code = "ALPHA",
                    Priority = 10,
                    Level = 2,
                },
                new SmallIntMetric
                {
                    Id = 2,
                    Code = "BETA",
                    Priority = 25,
                    Level = 5,
                }
            );
            db.SaveChanges();
        }

        await app.StartAsync();
        using var client = app.GetTestClient();

        // Act
        var (describeError, describePayload) = await CallToolOnClientAsync(
            client,
            "describe_resource",
            new { resource = "metrics" }
        );
        var (numericError, numericPayload) = await CallToolOnClientAsync(
            client,
            "list_records",
            new
            {
                resource = "metrics",
                filters = new object[]
                {
                    new
                    {
                        field = "priority",
                        op = "gte",
                        value = 20,
                    },
                    new
                    {
                        field = "level",
                        op = "eq",
                        value = 5,
                    },
                },
            }
        );
        var (disallowedOpError, disallowedOpPayload) = await CallToolOnClientAsync(
            client,
            "list_records",
            new
            {
                resource = "metrics",
                filters = new object[]
                {
                    new
                    {
                        field = "code",
                        op = "contains",
                        value = "ALP",
                    },
                },
            }
        );

        // Assert
        using (describePayload)
        using (numericPayload)
        using (disallowedOpPayload)
        {
            await Assert.That(describeError).IsFalse();
            var codeField = describePayload
                .RootElement.GetProperty("fields")
                .EnumerateArray()
                .Single(f => f.GetProperty("name").GetString() == "code");
            var codeOps = codeField
                .GetProperty("filterOperators")
                .EnumerateArray()
                .Select(e => e.GetString()!)
                .ToArray();
            await Assert.That(codeOps).IsEquivalentTo(["eq", "in"]);

            await Assert.That(numericError).IsFalse();
            var records = numericPayload.RootElement.GetProperty("records").EnumerateArray().ToArray();
            await Assert.That(records.Length).IsEqualTo(1);
            await Assert.That(records[0].GetProperty("code").GetString()).IsEqualTo("BETA");

            await Assert.That(disallowedOpError).IsTrue();
            await Assert
                .That(disallowedOpPayload.RootElement.GetProperty("error").GetString())
                .IsEqualTo("invalid_filter_operator");
        }
    }

    private static async Task<(bool IsError, JsonDocument Payload)> CallToolOnClientAsync(
        HttpClient client,
        string name,
        object arguments
    )
    {
        var rpcBody = JsonSerializer.Serialize(
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "tools/call",
                @params = new { name, arguments },
            }
        );

        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(rpcBody, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await client.SendAsync(request);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var body = await response.Content.ReadAsStringAsync();
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        var json = string.Equals(mediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase)
            ? body.Split('\n')
                .Select(l => l.Trim())
                .First(l => l.StartsWith("data:", StringComparison.Ordinal))["data:".Length..]
                .Trim()
            : body;

        using var envelope = JsonDocument.Parse(json);
        var result = envelope.RootElement.GetProperty("result");
        var isError =
            result.TryGetProperty("isError", out var errProp)
            && errProp.ValueKind == JsonValueKind.True;
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;

        return (isError, JsonDocument.Parse(text));
    }

    private sealed class SmallIntMcpDbContext(DbContextOptions<SmallIntMcpDbContext> options)
        : DbContext(options)
    {
        public DbSet<SmallIntMetric> Metrics => Set<SmallIntMetric>();
    }

    private sealed class SmallIntMetric
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public short Priority { get; set; }
        public byte Level { get; set; }
    }

    private async Task<(bool IsError, JsonDocument Payload)> CallToolAsync(
        string name,
        object arguments
    )
    {
        using var response = await SendMcpRequestAsync("tools/call", new { name, arguments });
        var result = response.RootElement.GetProperty("result");
        var isError =
            result.TryGetProperty("isError", out var errProp)
            && errProp.ValueKind == JsonValueKind.True;
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;

        return (isError, JsonDocument.Parse(text));
    }

    private async Task<JsonDocument> SendMcpRequestAsync(string method, object @params)
    {
        var rpcBody = JsonSerializer.Serialize(
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method,
                @params,
            }
        );

        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(rpcBody, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await _client.SendAsync(request);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var body = await response.Content.ReadAsStringAsync();
        var mediaType = response.Content.Headers.ContentType?.MediaType;

        if (string.Equals(mediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            var dataLine = body.Split('\n')
                .Select(l => l.Trim())
                .First(l => l.StartsWith("data:", StringComparison.Ordinal));
            return JsonDocument.Parse(dataLine["data:".Length..].Trim());
        }

        return JsonDocument.Parse(body);
    }
}

internal sealed class TestMcpDbContext(DbContextOptions<TestMcpDbContext> options)
    : DbContext(options)
{
    public DbSet<TestProduct> Products => Set<TestProduct>();
    public DbSet<TestCategory> Categories => Set<TestCategory>();
    public DbSet<TestTag> Tags => Set<TestTag>();
    public DbSet<TestSecretNote> SecretNotes => Set<TestSecretNote>();
    public DbSet<TestAuditEntry> AuditEntries => Set<TestAuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TestProduct>().OwnsOne(p => p.Details);
    }
}

internal sealed class TestCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

internal sealed class TestTag
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<TestProduct> Products { get; set; } = [];
}

internal sealed class TestProductDetails
{
    public string? Sku { get; set; }
}

internal sealed class TestProduct
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal InternalCostPrice { get; set; }
    public bool IsDeleted { get; set; }
    public TestProductDetails Details { get; set; } = new();
    public int CategoryId { get; set; }
    public TestCategory? Category { get; set; }
    public List<TestTag> Tags { get; set; } = [];
}

internal sealed class TestSecretNote
{
    public int Id { get; set; }
    public string Body { get; set; } = "";
}

internal sealed class TestAuditEntry
{
    public int Id { get; set; }
    public string Action { get; set; } = "";
}
