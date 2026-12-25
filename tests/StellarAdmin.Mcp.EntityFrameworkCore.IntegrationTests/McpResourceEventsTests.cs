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

namespace StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests;

public partial class McpResourceEventsTests
{
    [Test]
    public async Task DirectWrites_InvokeResourceLifecycleEventsIncludingReplaceWithAndHandled()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var log = new List<string>();
        var (app, client) = CreateHost(connection, log, requireApproval: false);
        await using var _ = app;
        using var __ = client;

        // Act - create
        var createResponse = await CallToolAsync(
            client,
            "create_record",
            new { resource = "event-items", values = new { name = "  Alpha  ", price = 25.00 } }
        );
        var createPayload = ParseToolPayload(createResponse, out var createError);

        // Assert - OnCreating trimmed name and OnCreated ran
        await Assert.That(createError).IsFalse();
        var createdKey = createPayload.GetProperty("key").GetString()!;
        await Assert
            .That(createPayload.GetProperty("record").GetProperty("name").GetString())
            .IsEqualTo("Alpha");
        await Assert.That(log).Contains("resource:creating");
        await Assert.That(log).Contains("resource:created:Alpha");

        // Act - update rejected by resource OnUpdating
        var badUpdate = await CallToolAsync(
            client,
            "update_record",
            new
            {
                resource = "event-items",
                key = createdKey,
                values = new { price = 5.00 },
            }
        );
        var badUpdatePayload = ParseToolPayload(badUpdate, out var badUpdateError);

        // Assert
        await Assert.That(badUpdateError).IsTrue();
        await Assert
            .That(badUpdatePayload.GetProperty("error").GetString())
            .IsEqualTo("validation_failed");

        // Act - valid update invokes resource OnUpdating and OnUpdated
        var goodUpdate = await CallToolAsync(
            client,
            "update_record",
            new
            {
                resource = "event-items",
                key = createdKey,
                values = new { name = "  Alpha v2  ", price = 30.00 },
            }
        );
        var goodUpdatePayload = ParseToolPayload(goodUpdate, out var goodUpdateError);

        await Assert.That(goodUpdateError).IsFalse();
        await Assert
            .That(goodUpdatePayload.GetProperty("record").GetProperty("name").GetString())
            .IsEqualTo("Alpha v2");
        await Assert.That(log).Contains("resource:updated:Alpha v2");

        // Act - delete uses resource OnDeleting soft-delete (Handled) and OnDeleted
        var deleteResponse = await CallToolAsync(
            client,
            "delete_record",
            new { resource = "event-items", key = createdKey }
        );
        ParseToolPayload(deleteResponse, out var deleteError);

        await Assert.That(deleteError).IsFalse();
        await Assert.That(log).Contains("resource:deleting");
        await Assert.That(log).Contains("resource:deleted");

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EventsTestDbContext>();
        var softDeleted = await db.Items.SingleAsync(item => item.Id == int.Parse(createdKey));
        await Assert.That(softDeleted.IsDeleted).IsTrue();
    }

    [Test]
    public async Task StagedApprovals_SkipPersistenceEventsOnDryRunAndRunThemOnApprove()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var log = new List<string>();
        var (app, client) = CreateHost(connection, log, requireApproval: true);
        await using var _ = app;
        using var __ = client;

        // Act - stage create, update, and delete
        var stagedCreate = ParseToolPayload(
            await CallToolAsync(
                client,
                "create_record",
                new
                {
                    resource = "event-items",
                    values = new { name = "  Staged  ", price = 50.00 },
                }
            ),
            out var createError
        );
        var stagedUpdate = ParseToolPayload(
            await CallToolAsync(
                client,
                "update_record",
                new
                {
                    resource = "event-items",
                    key = "1",
                    values = new { name = "  Seeded Updated  ", price = 110.00 },
                }
            ),
            out var updateError
        );
        var stagedDelete = ParseToolPayload(
            await CallToolAsync(
                client,
                "delete_record",
                new { resource = "event-items", key = "1" }
            ),
            out var deleteError
        );

        // Assert - all staged cleanly and NO persistence events ran during dry-runs
        await Assert.That(createError).IsFalse();
        await Assert.That(updateError).IsFalse();
        await Assert.That(deleteError).IsFalse();
        await Assert
            .That(stagedCreate.GetProperty("status").GetString())
            .IsEqualTo("pending_approval");
        await Assert
            .That(stagedUpdate.GetProperty("status").GetString())
            .IsEqualTo("pending_approval");
        await Assert
            .That(stagedDelete.GetProperty("status").GetString())
            .IsEqualTo("pending_approval");
        await Assert.That(log).IsEmpty();

        // Act - approve the staged create in the Admin Panel
        var createRequestId = stagedCreate.GetProperty("changeRequestId").GetString()!;
        var (_, token, cookie) = await GetReviewPageAsync(client, createRequestId);
        var approveResponse = await PostApprovalActionAsync(
            client,
            $"/admin/approvals/approve/{createRequestId}",
            token,
            cookie
        );

        // Assert - persistence events ran on approval apply
        await Assert.That(approveResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(log).Contains("mcp:creating");
        await Assert.That(log).Contains("resource:creating");
        await Assert.That(log).Contains("resource:created:Staged");
    }

    private static (WebApplication App, HttpClient Client) CreateHost(
        SqliteConnection connection,
        List<string> log,
        bool requireApproval
    )
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        builder.Services.AddDbContext<EventsTestDbContext>(options =>
            options.UseSqlite(connection)
        );
        builder.Services.AddControllersWithViews();
        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp();

            admin.AddEfCoreResource<EventItem>(resource =>
            {
                resource.UseTitle(item => item.Name);
                resource.Events(events =>
                {
                    events.OnQuerying = (context, _) =>
                    {
                        context.Query = context.Query.Where(item => !item.IsDeleted);
                        return Task.CompletedTask;
                    };
                    events.OnCreating = (context, _) =>
                    {
                        log.Add("resource:creating");
                        context.Entity.Name = context.Entity.Name.Trim();
                        return Task.CompletedTask;
                    };
                    events.OnCreated = (context, _) =>
                    {
                        log.Add($"resource:created:{context.Entity.Name}");
                        return Task.CompletedTask;
                    };
                    events.OnUpdating = (context, _) =>
                    {
                        log.Add("resource:updating");
                        var originalPrice = context
                            .Entry.Property(item => item.Price)
                            .OriginalValue;
                        if (originalPrice > 0 && context.Entity.Price < originalPrice / 2m)
                        {
                            context.Fail(item => item.Price, "Price cannot drop by more than 50%.");
                        }

                        context.Entity.Name = context.Entity.Name.Trim();
                        return Task.CompletedTask;
                    };
                    events.OnUpdated = (context, _) =>
                    {
                        log.Add($"resource:updated:{context.Entity.Name}");
                        return Task.CompletedTask;
                    };
                    events.OnDeleting = async (context, cancellationToken) =>
                    {
                        log.Add("resource:deleting");
                        context.Entity.IsDeleted = true;
                        await context.Db.SaveChangesAsync(cancellationToken);
                        context.Handled();
                    };
                    events.OnDeleted = (_, _) =>
                    {
                        log.Add("resource:deleted");
                        return Task.CompletedTask;
                    };
                });

                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields => fields.AddAll().Exclude(item => item.IsDeleted));
                    mcp.AllowCreate(create =>
                    {
                        create.RequireApproval = requireApproval;
                        create.Fields(fields =>
                        {
                            fields.Add(item => item.Name);
                            fields.Add(item => item.Price);
                        });
                        create.Events(events =>
                            events.OnCreating = (_, _) =>
                            {
                                log.Add("mcp:creating");
                                return Task.CompletedTask;
                            }
                        );
                    });
                    mcp.AllowEdit(edit =>
                    {
                        edit.RequireApproval = requireApproval;
                        edit.Fields(fields =>
                        {
                            fields.Add(item => item.Name);
                            fields.Add(item => item.Price);
                        });
                        edit.Events(events =>
                            events.OnUpdating = (_, _) =>
                            {
                                log.Add("mcp:updating");
                                return Task.CompletedTask;
                            }
                        );
                    });
                    mcp.AllowDelete(delete =>
                    {
                        delete.RequireApproval = requireApproval;
                        delete.Events(events =>
                            events.OnDeleting = (_, _) =>
                            {
                                log.Add("mcp:deleting");
                                return Task.CompletedTask;
                            }
                        );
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
            var db = scope.ServiceProvider.GetRequiredService<EventsTestDbContext>();
            db.Database.EnsureCreated();
            db.Items.Add(
                new EventItem
                {
                    Id = 1,
                    Name = "Seeded",
                    Price = 100.00m,
                }
            );
            db.SaveChanges();
        }

        app.StartAsync().GetAwaiter().GetResult();
        return (app, app.GetTestServer().CreateClient());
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
        string? cookie
    )
    {
        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["comment"] = "Approved",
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

    private static async Task<JsonDocument> CallToolAsync(
        HttpClient client,
        string name,
        object arguments
    )
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(
                    new
                    {
                        jsonrpc = "2.0",
                        id = 1,
                        method = "tools/call",
                        @params = new { name, arguments },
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

    private sealed class EventsTestDbContext(DbContextOptions<EventsTestDbContext> options)
        : DbContext(options)
    {
        public DbSet<EventItem> Items => Set<EventItem>();
    }

    private sealed class EventItem
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0.01, 1_000_000)]
        public decimal Price { get; set; }

        public bool IsDeleted { get; set; }
    }
}
