using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.AspNetCore.Authentication;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;

namespace StellarAdmin.Mcp.IntegrationTests;

public class McpOAuthAuthenticationTests
{
    private const string McpPolicyScheme = "McpComposite";
    private const string TestBearerScheme = "TestBearer";
    private const string McpAgentPolicy = "McpAgentPolicy";

    [Test]
    public async Task UnauthenticatedMcpRequest_Returns401WithProtectedResourceMetadataChallenge_WhileCookieUiStillRedirects()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(connection);
        await using var _ = app;
        using var __ = client;

        // Act
        using var mcpResponse = await SendMcpRequestAsync(client, "tools/list", bearerToken: null);
        using var uiResponse = await client.GetAsync("/admin/ui-protected");

        // Assert
        await Assert.That(mcpResponse.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        var wwwAuthenticate = string.Join(
            ", ",
            mcpResponse.Headers.WwwAuthenticate.Select(h => h.ToString())
        );
        await Assert.That(wwwAuthenticate).Contains("Bearer");
        await Assert.That(wwwAuthenticate).Contains("resource_metadata=");
        await Assert
            .That(wwwAuthenticate)
            .Contains("/.well-known/oauth-protected-resource");

        // Cookie auth remains unaffected for browser UI endpoints
        await Assert.That(uiResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(uiResponse.Headers.Location?.ToString())
            .Contains("/Account/Login");
    }

    [Test]
    public async Task ProtectedResourceMetadataEndpoint_ReturnsConfiguredOAuthDiscoveryDocument()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(connection);
        await using var _ = app;
        using var __ = client;

        // Act
        using var response = await client.GetAsync("/.well-known/oauth-protected-resource");
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        await Assert
            .That(root.GetProperty("resource").GetString())
            .IsEqualTo("http://localhost/admin/mcp");

        var authServers = root
            .GetProperty("authorization_servers")
            .EnumerateArray()
            .Select(e => e.GetString())
            .ToArray();
        await Assert.That(authServers).Contains("https://idp.example.test");

        var scopes = root
            .GetProperty("scopes_supported")
            .EnumerateArray()
            .Select(e => e.GetString())
            .ToArray();
        await Assert.That(scopes).Contains("mcp:tools");
    }

    [Test]
    public async Task BearerTokenWithoutRequiredScope_Returns403ForbiddenWithoutRedirect()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(connection);
        await using var _ = app;
        using var __ = client;

        // Act
        using var response = await SendMcpRequestAsync(
            client,
            "tools/list",
            bearerToken: "no-scope-token"
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task AuthorizedBearerTokens_PruneResourcesAndWriteToolsByRole()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(connection);
        await using var _ = app;
        using var __ = client;

        // Act
        var supportTools = await ListToolNamesAsync(client, "support-token");
        var supportResources = await ListResourceSlugsAsync(client, "support-token");

        var adminTools = await ListToolNamesAsync(client, "admin-token");
        var adminResources = await ListResourceSlugsAsync(client, "admin-token");

        // Assert — Support sees only order-records (read-only) and no update_record tool
        await Assert.That(supportResources).Contains("order-records");
        await Assert.That(supportResources).DoesNotContain("vault-secrets");
        await Assert.That(supportTools).Contains("list_resources");
        await Assert.That(supportTools).DoesNotContain("update_record");

        // Assert — Admin sees both resources and the update_record tool
        await Assert.That(adminResources).Contains("order-records");
        await Assert.That(adminResources).Contains("vault-secrets");
        await Assert.That(adminTools).Contains("update_record");
    }

    private static (WebApplication App, HttpClient Client) CreateHost(SqliteConnection connection)
    {
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { EnvironmentName = "Testing" }
        );
        builder.WebHost.UseTestServer();

        builder.Services.AddDbContext<OAuthTestDbContext>(options =>
            options.UseSqlite(connection)
        );

        builder
            .Services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddScheme<AuthenticationSchemeOptions, TestBearerAuthenticationHandler>(
                TestBearerScheme,
                _ => { }
            )
            .AddMcp(options =>
            {
                options.ResourceMetadata = new()
                {
                    Resource = "http://localhost/admin/mcp",
                    AuthorizationServers = ["https://idp.example.test"],
                    ScopesSupported = ["mcp:tools"],
                };
            })
            .AddPolicyScheme(
                McpPolicyScheme,
                "MCP Bearer + OAuth Challenge",
                options =>
                {
                    options.ForwardAuthenticate = TestBearerScheme;
                    options.ForwardChallenge = McpAuthenticationDefaults.AuthenticationScheme;
                    options.ForwardForbid = TestBearerScheme;
                }
            );

        builder
            .Services.AddAuthorizationBuilder()
            .AddPolicy(
                McpAgentPolicy,
                policy =>
                    policy
                        .AddAuthenticationSchemes(McpPolicyScheme)
                        .RequireAuthenticatedUser()
                        .RequireClaim("scope", "mcp:tools")
            )
            .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

        builder.Services.AddControllersWithViews();

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp =>
            {
                mcp.EnableApprovalsUi = false;
            });

            admin.AddEfCoreResource<OrderRecord>(resource =>
            {
                resource.SingularLabel = "Order";
                resource.PluralLabel = "Orders";
                resource.UseTitle(o => o.Code);

                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(f => f.Add(o => o.Id).Add(o => o.Code).Add(o => o.Status));
                    mcp.AllowEdit(edit =>
                    {
                        edit.RequireAuthorization("AdminOnly");
                        edit.Fields(f => f.Add(o => o.Status));
                    });
                });
            });

            admin.AddEfCoreResource<VaultSecret>(resource =>
            {
                resource.SingularLabel = "Vault Secret";
                resource.PluralLabel = "Vault Secrets";
                resource.UseTitle(s => s.Name);
                resource.RequireAuthorization("AdminOnly");

                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(f => f.Add(s => s.Id).Add(s => s.Name));
                });
            });
        });

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/admin/ui-protected", () => Results.Ok("secret-ui"))
            .RequireAuthorization();

        app.MapStellarAdminMcp("/admin/mcp")
            .RequireAuthorization(McpAgentPolicy);

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OAuthTestDbContext>();
            db.Database.EnsureCreated();
        }

        app.StartAsync().GetAwaiter().GetResult();
        var client = app.GetTestClient();
        return (app, client);
    }

    private static async Task<HttpResponseMessage> SendMcpRequestAsync(
        HttpClient client,
        string method,
        string? bearerToken,
        object? parameters = null
    )
    {
        var rpcPayload = new Dictionary<string, object?>
        {
            ["jsonrpc"] = "2.0",
            ["id"] = 1,
            ["method"] = method,
        };
        if (parameters is not null)
        {
            rpcPayload["params"] = parameters;
        }

        var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(rpcPayload),
                Encoding.UTF8,
                "application/json"
            ),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        return await client.SendAsync(request);
    }

    private static async Task<string[]> ListToolNamesAsync(HttpClient client, string bearerToken)
    {
        using var response = await SendMcpRequestAsync(client, "tools/list", bearerToken);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var rpc = await ParseJsonRpcResultAsync(response);

        return rpc
            .GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .ToArray();
    }

    private static async Task<string[]> ListResourceSlugsAsync(
        HttpClient client,
        string bearerToken
    )
    {
        using var response = await SendMcpRequestAsync(
            client,
            "tools/call",
            bearerToken,
            new { name = "list_resources", arguments = new { } }
        );
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var rpc = await ParseJsonRpcResultAsync(response);
        var text = rpc.GetProperty("content")[0].GetProperty("text").GetString()!;
        using var payloadDoc = JsonDocument.Parse(text);

        return payloadDoc
            .RootElement.GetProperty("resources")
            .EnumerateArray()
            .Select(r => r.GetProperty("resource").GetString()!)
            .ToArray();
    }

    private static async Task<JsonElement> ParseJsonRpcResultAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        string json;
        if (response.Content.Headers.ContentType?.MediaType == "text/event-stream")
        {
            var dataLine = body
                .Split('\n')
                .First(l => l.StartsWith("data:", StringComparison.Ordinal));
            json = dataLine["data:".Length..].Trim();
        }
        else
        {
            json = body;
        }

        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("result").Clone();
    }

    private sealed class TestBearerAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (
                !Request.Headers.TryGetValue("Authorization", out var headerValues)
                || !AuthenticationHeaderValue.TryParse(headerValues.ToString(), out var header)
                || !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(header.Parameter)
            )
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            Claim[]? claims = header.Parameter switch
            {
                "support-token" =>
                [
                    new Claim(ClaimTypes.NameIdentifier, "support-1"),
                    new Claim(ClaimTypes.Name, "support@example.test"),
                    new Claim(ClaimTypes.Role, "Support"),
                    new Claim("scope", "mcp:tools"),
                ],
                "admin-token" =>
                [
                    new Claim(ClaimTypes.NameIdentifier, "admin-1"),
                    new Claim(ClaimTypes.Name, "admin@example.test"),
                    new Claim(ClaimTypes.Role, "Admin"),
                    new Claim("scope", "mcp:tools"),
                ],
                "no-scope-token" =>
                [
                    new Claim(ClaimTypes.NameIdentifier, "basic-1"),
                    new Claim(ClaimTypes.Name, "basic@example.test"),
                ],
                _ => null,
            };

            if (claims is null)
            {
                return Task.FromResult(AuthenticateResult.Fail("Invalid bearer token."));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(
                AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name))
            );
        }
    }

    private sealed class OAuthTestDbContext(DbContextOptions<OAuthTestDbContext> options)
        : DbContext(options)
    {
        public DbSet<OrderRecord> Orders => Set<OrderRecord>();

        public DbSet<VaultSecret> VaultSecrets => Set<VaultSecret>();
    }

    private sealed class OrderRecord
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Status { get; set; } = "Open";
    }

    private sealed class VaultSecret
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }
}
