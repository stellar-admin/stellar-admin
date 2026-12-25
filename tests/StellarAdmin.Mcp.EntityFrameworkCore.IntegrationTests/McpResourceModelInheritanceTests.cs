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

namespace StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests;

public class McpResourceModelInheritanceTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly WebApplication _app;
    private readonly HttpClient _client;

    public McpResourceModelInheritanceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<TestMcpDbContext>(options => options.UseSqlite(_connection));
        builder.Services.AddControllersWithViews();

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp();

            // Inherits scopes & search directly from resource.*
            admin.AddEfCoreResource<TestProduct>(
                "inherited-products",
                resource =>
                {
                    resource.EnableScopes(scopes =>
                    {
                        scopes.Add(
                            "all",
                            "All products",
                            s => s.Description = "Every catalog product."
                        );
                        scopes.Add(
                            "under-50",
                            "Under 50",
                            p => p.Price < 50m,
                            s => s.Description = "Affordable products."
                        );
                        scopes.DefaultScope = "under-50";
                    });
                    resource.EnableSearch(
                        term => p => p.Name.Contains(term),
                        search => search.Description = "Matches product name."
                    );
                    resource.EnableMcp(mcp =>
                    {
                        mcp.DefaultSortBy(p => p.Name);
                        mcp.Fields(fields => fields.AddAll().Exclude(p => p.IsDeleted));
                    });
                }
            );

            // Overrides scopes & search at mcp.* level
            admin.AddEfCoreResource<TestCategory>(
                "overridden-categories",
                resource =>
                {
                    resource.EnableScopes(scopes =>
                    {
                        scopes.Add("resource-only", "Resource only", c => c.Name == "Hardware");
                        scopes.DefaultScope = "resource-only";
                    });
                    resource.EnableSearch(
                        term => c => false,
                        search => search.Description = "Resource search."
                    );
                    resource.EnableMcp(mcp =>
                    {
                        mcp.DefaultSortBy(c => c.Name);
                        mcp.Fields(fields => fields.AddAll());
                        mcp.EnableScopes(scopes =>
                        {
                            scopes.Add(
                                "mcp-only",
                                "MCP only",
                                c => c.Name.StartsWith("A"),
                                s => s.Description = "Starts with A."
                            );
                            scopes.DefaultScope = "mcp-only";
                        });
                        mcp.EnableSearch(
                            term => c => c.Name.Contains(term),
                            search => search.Description = "MCP search."
                        );
                    });
                }
            );

            // Explicitly disables inherited scopes & search on MCP
            admin.AddEfCoreResource<TestTag>(
                "disabled-tags",
                resource =>
                {
                    resource.EnableScopes(scopes =>
                    {
                        scopes.Add("featured", "Featured", t => t.Name == "Featured");
                        scopes.DefaultScope = "featured";
                    });
                    resource.EnableSearch(
                        term => t => t.Name.Contains(term),
                        search => search.Description = "Tag search."
                    );
                    resource.EnableMcp(mcp =>
                    {
                        mcp.DefaultSortBy(t => t.Name);
                        mcp.Fields(fields => fields.AddAll());
                        mcp.DisableScopes();
                        mcp.DisableSearch();
                    });
                }
            );
        });

        _app = builder.Build();
        _app.UseRouting();
        _app.MapControllers();
        _app.MapStellarAdminMcp();
        _app.StartAsync().GetAwaiter().GetResult();

        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TestMcpDbContext>();
            db.Database.EnsureCreated();

            var hardware = new TestCategory { Name = "Hardware" };
            var accessories = new TestCategory { Name = "Accessories" };
            db.Categories.AddRange(hardware, accessories);

            db.Tags.AddRange(new TestTag { Name = "Featured" }, new TestTag { Name = "Clearance" });

            db.Products.AddRange(
                new TestProduct
                {
                    Name = "USB Cable",
                    Price = 15m,
                    Category = accessories,
                },
                new TestProduct
                {
                    Name = "Pro Monitor",
                    Price = 399m,
                    Category = hardware,
                }
            );
            db.SaveChanges();
        }

        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task McpInheritsResourceLevelScopesAndSearch()
    {
        // Act 1: describe_resource reflects inherited scopes (with descriptions/default) and search
        var (describeError, describePayload) = await CallToolAsync(
            "describe_resource",
            new { resource = "inherited-products" }
        );

        // Assert 1
        await Assert.That(describeError).IsFalse();
        using (describePayload)
        {
            var root = describePayload.RootElement;
            await Assert
                .That(root.GetProperty("search").GetProperty("enabled").GetBoolean())
                .IsTrue();
            await Assert
                .That(root.GetProperty("search").GetProperty("description").GetString())
                .IsEqualTo("Matches product name.");

            var scopes = root.GetProperty("scopes").EnumerateArray().ToArray();
            await Assert.That(scopes.Length).IsEqualTo(2);
            var under50 = scopes.Single(s => s.GetProperty("key").GetString() == "under-50");
            await Assert
                .That(under50.GetProperty("description").GetString())
                .IsEqualTo("Affordable products.");
            await Assert.That(under50.GetProperty("isDefault").GetBoolean()).IsTrue();
        }

        // Act 2: list_records applies inherited default scope ("under-50")
        var (listError, listPayload) = await CallToolAsync(
            "list_records",
            new { resource = "inherited-products" }
        );

        // Assert 2
        await Assert.That(listError).IsFalse();
        using (listPayload)
        {
            var root = listPayload.RootElement;
            await Assert.That(root.GetProperty("scope").GetString()).IsEqualTo("under-50");
            await Assert.That(root.GetProperty("totalCount").GetInt64()).IsEqualTo(1);
        }

        // Act 3: list_records applies inherited search with explicit "all" scope
        var (searchError, searchPayload) = await CallToolAsync(
            "list_records",
            new
            {
                resource = "inherited-products",
                scope = "all",
                search = "Monitor",
            }
        );

        // Assert 3
        await Assert.That(searchError).IsFalse();
        using (searchPayload)
        {
            await Assert
                .That(searchPayload.RootElement.GetProperty("totalCount").GetInt32())
                .IsEqualTo(1);
        }
    }

    [Test]
    public async Task McpOverridesResourceLevelScopesAndSearch()
    {
        // Act 1: describe_resource returns MCP-overridden scopes and search
        var (describeError, describePayload) = await CallToolAsync(
            "describe_resource",
            new { resource = "overridden-categories" }
        );

        // Assert 1
        await Assert.That(describeError).IsFalse();
        using (describePayload)
        {
            var root = describePayload.RootElement;
            await Assert
                .That(root.GetProperty("search").GetProperty("description").GetString())
                .IsEqualTo("MCP search.");
            var scopeKeys = root.GetProperty("scopes")
                .EnumerateArray()
                .Select(s => s.GetProperty("key").GetString()!)
                .ToArray();
            await Assert.That(scopeKeys).IsEquivalentTo(["mcp-only"]);
        }

        // Act 2: list_records uses MCP override scope ("mcp-only") and MCP override search
        var (listError, listPayload) = await CallToolAsync(
            "list_records",
            new { resource = "overridden-categories", search = "Access" }
        );

        // Assert 2
        await Assert.That(listError).IsFalse();
        using (listPayload)
        {
            await Assert
                .That(listPayload.RootElement.GetProperty("scope").GetString())
                .IsEqualTo("mcp-only");
            await Assert
                .That(listPayload.RootElement.GetProperty("totalCount").GetInt64())
                .IsEqualTo(1);
        }
    }

    [Test]
    public async Task McpDisableScopesAndDisableSearchOptOutOfResourceLevelDefaults()
    {
        // Act 1: describe_resource reports no scopes and search disabled
        var (describeError, describePayload) = await CallToolAsync(
            "describe_resource",
            new { resource = "disabled-tags" }
        );

        // Assert 1
        await Assert.That(describeError).IsFalse();
        using (describePayload)
        {
            var root = describePayload.RootElement;
            await Assert
                .That(root.GetProperty("search").GetProperty("enabled").GetBoolean())
                .IsFalse();
            await Assert.That(root.GetProperty("scopes").GetArrayLength()).IsEqualTo(0);
        }

        // Act 2: list_records returns all tags (no default scope applied)
        var (listError, listPayload) = await CallToolAsync(
            "list_records",
            new { resource = "disabled-tags" }
        );

        // Assert 2
        await Assert.That(listError).IsFalse();
        using (listPayload)
        {
            await Assert
                .That(listPayload.RootElement.GetProperty("totalCount").GetInt32())
                .IsEqualTo(2);
        }

        // Act 3: passing search returns search_not_enabled
        var (searchError, searchPayload) = await CallToolAsync(
            "list_records",
            new { resource = "disabled-tags", search = "Feat" }
        );

        // Assert 3
        await Assert.That(searchError).IsTrue();
        using (searchPayload)
        {
            await Assert
                .That(searchPayload.RootElement.GetProperty("error").GetString())
                .IsEqualTo("search_not_enabled");
        }
    }

    private async Task<(bool IsError, JsonDocument Payload)> CallToolAsync(
        string toolName,
        object arguments
    )
    {
        using var response = await SendMcpRequestAsync(
            "tools/call",
            new { name = toolName, arguments }
        );
        var result = response.RootElement.GetProperty("result");
        var isError =
            result.TryGetProperty("isError", out var isErrorProp) && isErrorProp.GetBoolean();
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        return (isError, JsonDocument.Parse(text));
    }

    private async Task<JsonDocument> SendMcpRequestAsync(string method, object parameters)
    {
        var payload = JsonSerializer.Serialize(
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method,
                @params = parameters,
            }
        );

        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await _client.SendAsync(request);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (string.Equals(mediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            var dataLines = body.Split('\n')
                .Where(line => line.StartsWith("data:", StringComparison.Ordinal))
                .Select(line => line["data:".Length..].Trim())
                .Where(line => line.Length > 0);
            body = string.Join('\n', dataLines);
        }

        return JsonDocument.Parse(body);
    }
}
