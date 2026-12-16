using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AdminPlayground.Data;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ModelContextProtocol.AspNetCore.Authentication;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Validation.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AdminPlayground.OAuth;

internal static class PlaygroundMcpOAuthExtensions
{
    internal const string McpAgentPolicy = "McpAgentPolicy";
    internal const string McpScope = "mcp:tools";

    private const string McpCompositeScheme = "McpAuthComposite";
    private static readonly string[] McpResourceUris =
    [
        "http://localhost:5191/admin/mcp",
        "https://localhost:7188/admin/mcp",
    ];

    internal static IServiceCollection AddPlaygroundMcpOAuth(
        this IServiceCollection services,
        IWebHostEnvironment environment
    )
    {
        // Keep OpenIddict tables in a separate local SQLite file so app.db stays untouched
        // while registered MCP clients and refresh tokens survive restarts.
        var openIddictDbPath = Path.Combine(environment.ContentRootPath, "openiddict.db");
        var openIddictConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = openIddictDbPath,
        }.ToString();

        services.AddDbContext<OpenIddictDbContext>(options =>
        {
            options.UseSqlite(openIddictConnectionString);
            options.UseOpenIddict();
        });

        var (encryptionKey, signingKey) = LoadOrCreatePersistentKeys(
            Path.Combine(environment.ContentRootPath, "openiddict-keys.json")
        );

        services
            .AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore().UseDbContext<OpenIddictDbContext>();
            })
            .AddServer(options =>
            {
                options
                    .SetConfigurationEndpointUris(
                        "/.well-known/openid-configuration",
                        "/.well-known/oauth-authorization-server"
                    )
                    .SetAuthorizationEndpointUris("/connect/authorize")
                    .SetTokenEndpointUris("/connect/token");

                options
                    .AllowAuthorizationCodeFlow()
                    .RequireProofKeyForCodeExchange()
                    .AllowRefreshTokenFlow();

                options.RegisterScopes(
                    Scopes.OpenId,
                    Scopes.Profile,
                    Scopes.Email,
                    Scopes.OfflineAccess,
                    McpScope
                );
                options.RegisterResources(McpResourceUris);

                options.AddEncryptionKey(encryptionKey).AddSigningKey(signingKey);

                var aspNetCore = options
                    .UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough();

                if (environment.IsDevelopment())
                {
                    aspNetCore.DisableTransportSecurityRequirement();
                }

                // Advertise the Dynamic Client Registration endpoint (RFC 7591) for MCP clients.
                options.AddEventHandler<OpenIddictServerEvents.HandleConfigurationRequestContext>(
                    builder =>
                        builder.UseInlineHandler(context =>
                        {
                            var baseUri = context.BaseUri?.ToString().TrimEnd('/');
                            if (!string.IsNullOrEmpty(baseUri))
                            {
                                context.Metadata["registration_endpoint"] =
                                    $"{baseUri}/connect/register";
                            }

                            return default;
                        })
                );
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.UseAspNetCore();
                options.AddAudiences(McpResourceUris);
            });

        services
            .AddAuthentication()
            .AddMcp(options =>
            {
                options.Events.OnResourceMetadataRequest = context =>
                {
                    var request = context.HttpContext.Request;
                    var origin = $"{request.Scheme}://{request.Host}{request.PathBase}";
                    context.ResourceMetadata = new()
                    {
                        Resource = $"{origin}/admin/mcp",
                        ResourceName = "Voyager Travel Admin MCP",
                        AuthorizationServers = [origin],
                        ScopesSupported = [McpScope],
                    };
                    return Task.CompletedTask;
                };
            })
            .AddPolicyScheme(
                McpCompositeScheme,
                "MCP OAuth + Bearer",
                options =>
                {
                    options.ForwardAuthenticate =
                        OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
                    options.ForwardChallenge = McpAuthenticationDefaults.AuthenticationScheme;
                    options.ForwardForbid =
                        OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
                }
            );

        services
            .AddAuthorizationBuilder()
            .AddPolicy(
                McpAgentPolicy,
                policy =>
                    policy
                        .AddAuthenticationSchemes(McpCompositeScheme)
                        .RequireAuthenticatedUser()
                        .RequireAssertion(context => context.User.HasScope(McpScope))
            );

        return services;
    }

    internal static WebApplication MapPlaygroundMcpOAuth(this WebApplication app)
    {
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OpenIddictDbContext>();
            db.Database.EnsureCreated();
        }

        app.MapGet("/connect/authorize", HandleAuthorizeGetAsync);
        app.MapPost("/connect/authorize", HandleAuthorizePostAsync);
        app.MapPost("/connect/register", HandleDynamicClientRegistrationAsync);

        return app;
    }

    private static async Task<IResult> HandleAuthorizeGetAsync(
        HttpContext httpContext,
        IOpenIddictApplicationManager applicationManager,
        UserManager<ApplicationUser> userManager
    )
    {
        var request =
            httpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException(
                "The OpenIddict authorization request could not be retrieved."
            );

        var authResult = await httpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (!authResult.Succeeded || authResult.Principal is null)
        {
            return Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri =
                        httpContext.Request.PathBase
                        + httpContext.Request.Path
                        + httpContext.Request.QueryString,
                },
                [IdentityConstants.ApplicationScheme]
            );
        }

        var user = await userManager.GetUserAsync(authResult.Principal);
        if (user is null)
        {
            return Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri =
                        httpContext.Request.PathBase
                        + httpContext.Request.Path
                        + httpContext.Request.QueryString,
                },
                [IdentityConstants.ApplicationScheme]
            );
        }

        var application =
            request.ClientId is not null
                ? await applicationManager.FindByClientIdAsync(request.ClientId)
                : null;
        var clientName =
            application is not null
                ? await applicationManager.GetDisplayNameAsync(application)
                : request.ClientId ?? "MCP Client";

        var roles = await userManager.GetRolesAsync(user);
        var requestedScopes = request.GetScopes();
        var scopesDisplay =
            requestedScopes.Length > 0 ? string.Join(", ", requestedScopes) : McpScope;
        var rolesDisplay = roles.Count > 0 ? string.Join(", ", roles) : "(none)";

        var actionUrl = WebUtility.HtmlEncode(
            httpContext.Request.PathBase + httpContext.Request.Path
        );
        var hiddenInputs = string.Join(
            "\n",
            httpContext.Request.Query.SelectMany(pair =>
                pair.Value.Select(v =>
                    $"<input type=\"hidden\" name=\"{WebUtility.HtmlEncode(pair.Key)}\" value=\"{WebUtility.HtmlEncode(v ?? string.Empty)}\" />"
                )
            )
        );
        var encodedClientName = WebUtility.HtmlEncode(clientName);
        var encodedUser = WebUtility.HtmlEncode(user.Email ?? user.UserName ?? user.Id);
        var encodedRoles = WebUtility.HtmlEncode(rolesDisplay);
        var encodedScopes = WebUtility.HtmlEncode(scopesDisplay);

        var html = $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1" />
              <title>Authorize MCP Client — Voyager Travel Admin</title>
              <style>
                body { font-family: system-ui, -apple-system, sans-serif; background: #f8fafc; color: #0f172a; display: grid; place-items: center; min-height: 100vh; margin: 0; padding: 1rem; }
                .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; max-width: 440px; width: 100%; padding: 1.75rem; box-shadow: 0 4px 16px rgba(15, 23, 42, 0.06); }
                h1 { font-size: 1.25rem; margin: 0 0 0.5rem; }
                p { color: #475569; margin: 0 0 1.25rem; line-height: 1.5; font-size: 0.95rem; }
                dl { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 0.75rem 1rem; margin: 0 0 1.5rem; font-size: 0.875rem; }
                dt { color: #64748b; font-weight: 600; margin-top: 0.5rem; }
                dt:first-child { margin-top: 0; }
                dd { margin: 0.15rem 0 0; color: #0f172a; }
                .actions { display: flex; gap: 0.75rem; }
                button { flex: 1; padding: 0.65rem 1rem; border-radius: 8px; font-weight: 600; font-size: 0.925rem; cursor: pointer; border: 1px solid transparent; }
                .allow { background: #0f172a; color: #fff; }
                .allow:hover { background: #1e293b; }
                .deny { background: #fff; color: #334155; border-color: #cbd5e1; }
                .deny:hover { background: #f1f5f9; }
              </style>
            </head>
            <body>
              <main class="card">
                <h1>Authorize MCP access</h1>
                <p><strong>{{encodedClientName}}</strong> is requesting access to Voyager Travel Admin MCP on your behalf.</p>
                <dl>
                  <dt>Signed in as</dt>
                  <dd>{{encodedUser}}</dd>
                  <dt>Roles</dt>
                  <dd>{{encodedRoles}}</dd>
                  <dt>Requested scopes</dt>
                  <dd>{{encodedScopes}}</dd>
                </dl>
                <form method="post" action="{{actionUrl}}" class="actions">
                  {{hiddenInputs}}
                  <button type="submit" name="decision" value="deny" class="deny">Deny</button>
                  <button type="submit" name="decision" value="allow" class="allow">Allow</button>
                </form>
              </main>
            </body>
            </html>
            """;

        return Results.Content(html, "text/html; charset=utf-8");
    }

    private static async Task<IResult> HandleAuthorizePostAsync(
        HttpContext httpContext,
        IOpenIddictApplicationManager applicationManager,
        UserManager<ApplicationUser> userManager
    )
    {
        var request =
            httpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException(
                "The OpenIddict authorization request could not be retrieved."
            );

        var authResult = await httpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (!authResult.Succeeded || authResult.Principal is null)
        {
            return Results.Forbid(
                new AuthenticationProperties(
                    new Dictionary<string, string?>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] =
                            Errors.LoginRequired,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] =
                            "The user is not signed in.",
                    }
                ),
                [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]
            );
        }

        var form = await httpContext.Request.ReadFormAsync();
        if (!string.Equals(form["decision"], "allow", StringComparison.OrdinalIgnoreCase))
        {
            return Results.Forbid(
                new AuthenticationProperties(
                    new Dictionary<string, string?>
                    {
                        [OpenIddictServerAspNetCoreConstants.Properties.Error] =
                            Errors.AccessDenied,
                        [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] =
                            "The user denied the authorization request.",
                    }
                ),
                [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]
            );
        }

        var user = await userManager.GetUserAsync(authResult.Principal);
        if (user is null)
        {
            return Results.Forbid(
                authenticationSchemes: [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]
            );
        }

        var identity = new ClaimsIdentity(
            authenticationType: TokenValidationParameters.DefaultAuthenticationType,
            nameType: Claims.Name,
            roleType: Claims.Role
        );

        identity.SetClaim(Claims.Subject, user.Id);
        identity.SetClaim(Claims.Name, user.UserName ?? user.Email ?? user.Id);
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            identity.SetClaim(Claims.Email, user.Email);
        }

        var roles = await userManager.GetRolesAsync(user);
        foreach (var role in roles)
        {
            identity.AddClaim(new Claim(Claims.Role, role));
        }

        var application =
            request.ClientId is not null
                ? await applicationManager.FindByClientIdAsync(request.ClientId)
                : null;
        var clientName =
            application is not null
                ? await applicationManager.GetDisplayNameAsync(application)
                : request.ClientId;
        if (!string.IsNullOrWhiteSpace(clientName))
        {
            identity.SetClaim("client_name", clientName);
        }

        var scopes = request.GetScopes();
        identity.SetScopes(scopes.Length > 0 ? scopes : [McpScope]);

        var resources = request.GetResources();
        if (resources.Length > 0)
        {
            identity.SetResources(resources);
        }

        // Include all identity claims in the access token so StellarAdmin.Mcp receives Name, Email, and Roles.
        identity.SetDestinations(_ => [Destinations.AccessToken, Destinations.IdentityToken]);

        return Results.SignIn(
            new ClaimsPrincipal(identity),
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme
        );
    }

    private static async Task<IResult> HandleDynamicClientRegistrationAsync(
        DynamicClientRegistrationRequest payload,
        IOpenIddictApplicationManager applicationManager,
        CancellationToken cancellationToken
    )
    {
        if (payload.RedirectUris is null || payload.RedirectUris.Count == 0)
        {
            return Results.BadRequest(
                new
                {
                    error = "invalid_redirect_uri",
                    error_description = "At least one redirect_uri is required.",
                }
            );
        }

        var redirectUris = new List<Uri>();
        foreach (var rawUri in payload.RedirectUris)
        {
            if (!Uri.TryCreate(rawUri, UriKind.Absolute, out var uri))
            {
                return Results.BadRequest(
                    new
                    {
                        error = "invalid_redirect_uri",
                        error_description = $"Invalid redirect_uri '{rawUri}'.",
                    }
                );
            }

            redirectUris.Add(uri);
        }

        var clientId = $"mcp-{Guid.NewGuid():N}";
        var clientName = string.IsNullOrWhiteSpace(payload.ClientName)
            ? "MCP Client"
            : payload.ClientName.Trim();

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Explicit,
            DisplayName = clientName,
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile,
                Permissions.Scopes.Email,
                Permissions.Prefixes.Scope + Scopes.OpenId,
                Permissions.Prefixes.Scope + Scopes.OfflineAccess,
                Permissions.Prefixes.Scope + McpScope,
            },
            Requirements = { Requirements.Features.ProofKeyForCodeExchange },
        };

        foreach (var resourceUri in McpResourceUris)
        {
            descriptor.Permissions.Add(Permissions.Prefixes.Resource + resourceUri);
        }

        foreach (var uri in redirectUris)
        {
            descriptor.RedirectUris.Add(uri);
        }

        await applicationManager.CreateAsync(descriptor, cancellationToken);

        return Results.Json(
            new
            {
                client_id = clientId,
                client_name = clientName,
                redirect_uris = payload.RedirectUris,
                grant_types = new[] { "authorization_code", "refresh_token" },
                response_types = new[] { "code" },
                token_endpoint_auth_method = "none",
            },
            statusCode: StatusCodes.Status201Created
        );
    }

    private static (SecurityKey EncryptionKey, SecurityKey SigningKey) LoadOrCreatePersistentKeys(
        string keysPath
    )
    {
        PersistedKeys? stored = null;
        if (File.Exists(keysPath))
        {
            stored = JsonSerializer.Deserialize<PersistedKeys>(File.ReadAllText(keysPath));
        }

        if (
            stored is null
            || string.IsNullOrWhiteSpace(stored.EncryptionKey)
            || string.IsNullOrWhiteSpace(stored.SigningKey)
        )
        {
            using var generatedRsa = RSA.Create(2048);
            stored = new PersistedKeys(
                Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                Convert.ToBase64String(generatedRsa.ExportPkcs8PrivateKey())
            );
            File.WriteAllText(
                keysPath,
                JsonSerializer.Serialize(
                    stored,
                    new JsonSerializerOptions { WriteIndented = true }
                )
            );
        }

        var encryptionKey = new SymmetricSecurityKey(Convert.FromBase64String(stored.EncryptionKey));
        var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(stored.SigningKey), out _);
        var signingKey = new RsaSecurityKey(rsa);

        return (encryptionKey, signingKey);
    }

    private sealed record PersistedKeys(
        [property: JsonPropertyName("encryption_key")] string EncryptionKey,
        [property: JsonPropertyName("signing_key")] string SigningKey
    );

    private sealed record DynamicClientRegistrationRequest(
        [property: JsonPropertyName("client_name")] string? ClientName,
        [property: JsonPropertyName("redirect_uris")] List<string>? RedirectUris
    );
}
