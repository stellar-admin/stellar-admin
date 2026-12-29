using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin;
using StellarAdmin.EntityFrameworkCore;
using StellarAdmin.Mcp;
using StellarAdmin.Mcp.EntityFrameworkCore;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp.EntityFrameworkCore.IntegrationTests;

public class McpWriteTier1Tests : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly WebApplication _app;
    private readonly HttpClient _client;

    public McpWriteTier1Tests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        (_app, _client) = CreateHost(_connection, readOnly: false);
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task ToolsList_IncludesOnlyEnabledWriteToolsWithScopedResourceEnums()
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

        // Assert
        var tools = listResponse.RootElement.GetProperty("result").GetProperty("tools");
        var byName = tools
            .EnumerateArray()
            .ToDictionary(t => t.GetProperty("name").GetString()!, t => t);

        await Assert.That(byName.Keys).Contains("create_record");
        await Assert.That(byName.Keys).Contains("update_record");
        await Assert.That(byName.Keys).Contains("delete_record");

        var createEnum = GetResourceEnum(byName["create_record"]);
        await Assert.That(createEnum).Contains("write-categories");
        await Assert.That(createEnum).DoesNotContain("write-products");
        await Assert.That(createEnum).DoesNotContain("write-tags");

        var updateEnum = GetResourceEnum(byName["update_record"]);
        await Assert.That(updateEnum).Contains("write-categories");
        await Assert.That(updateEnum).Contains("write-products");
        await Assert.That(updateEnum).Contains("write-versioned-items");
        await Assert.That(updateEnum).DoesNotContain("write-tags");

        var deleteEnum = GetResourceEnum(byName["delete_record"]);
        await Assert.That(deleteEnum).Contains("write-categories");
        await Assert.That(deleteEnum).Contains("write-soft-items");
        await Assert.That(deleteEnum).DoesNotContain("write-products");
        await Assert.That(deleteEnum).DoesNotContain("write-tags");

        await Assert
            .That(
                byName["create_record"]
                    .GetProperty("annotations")
                    .GetProperty("destructiveHint")
                    .GetBoolean()
            )
            .IsFalse();
        await Assert
            .That(
                byName["update_record"]
                    .GetProperty("annotations")
                    .GetProperty("destructiveHint")
                    .GetBoolean()
            )
            .IsFalse();
        await Assert
            .That(
                byName["delete_record"]
                    .GetProperty("annotations")
                    .GetProperty("destructiveHint")
                    .GetBoolean()
            )
            .IsTrue();
    }

    [Test]
    public async Task DescribeResource_ExposesCapabilitiesAndWriteSchemas()
    {
        // Act
        var catPayload = await CallToolJsonAsync(
            _client,
            "describe_resource",
            new { resource = "write-categories" }
        );
        var prodPayload = await CallToolJsonAsync(
            _client,
            "describe_resource",
            new { resource = "write-products" }
        );

        // Assert
        var catCaps = catPayload.RootElement.GetProperty("capabilities");
        await Assert.That(catCaps.GetProperty("read").GetBoolean()).IsTrue();
        await Assert.That(catCaps.GetProperty("create").GetBoolean()).IsTrue();
        await Assert.That(catCaps.GetProperty("update").GetBoolean()).IsTrue();
        await Assert.That(catCaps.GetProperty("delete").GetBoolean()).IsTrue();
        await Assert
            .That(catPayload.RootElement.TryGetProperty("create", out var catCreate))
            .IsTrue();
        await Assert.That(catCreate.GetProperty("fields").GetArrayLength()).IsEqualTo(1);

        var prodCaps = prodPayload.RootElement.GetProperty("capabilities");
        await Assert.That(prodCaps.GetProperty("create").GetBoolean()).IsFalse();
        await Assert.That(prodCaps.GetProperty("update").GetBoolean()).IsTrue();
        await Assert.That(prodCaps.GetProperty("delete").GetBoolean()).IsFalse();
        await Assert.That(prodPayload.RootElement.TryGetProperty("create", out _)).IsFalse();

        var updateFields = prodPayload
            .RootElement.GetProperty("update")
            .GetProperty("fields")
            .EnumerateArray()
            .ToDictionary(f => f.GetProperty("name").GetString()!, f => f);

        await Assert
            .That(updateFields["categoryId"].GetProperty("referenceResource").GetString())
            .IsEqualTo("write-categories");
        await Assert
            .That(updateFields["tags"].GetProperty("type").GetString())
            .IsEqualTo("string[]");
        await Assert
            .That(updateFields["tags"].GetProperty("referenceResource").GetString())
            .IsEqualTo("write-tags");
    }

    [Test]
    public async Task CreateRecord_PersistsEntityAndEnforcesAllowlistAndValidation()
    {
        // Act 1: valid create
        var created = await CallToolJsonAsync(
            _client,
            "create_record",
            new { resource = "write-categories", values = new { name = "Accessories" } }
        );

        // Assert 1
        await Assert
            .That(created.RootElement.GetProperty("status").GetString())
            .IsEqualTo("created");
        await Assert
            .That(created.RootElement.GetProperty("title").GetString())
            .IsEqualTo("Accessories");
        var key = created.RootElement.GetProperty("key").GetString()!;
        await Assert.That(string.IsNullOrWhiteSpace(key)).IsFalse();

        // Act 2: disallowed field
        var badField = await CallToolErrorAsync(
            _client,
            "create_record",
            new
            {
                resource = "write-categories",
                values = new { name = "Valid", internalCode = "X" },
            }
        );
        await Assert
            .That(badField.RootElement.GetProperty("error").GetString())
            .IsEqualTo("field_not_writable");

        // Act 3: validator failure (reserved name rejected by WriteCategoryValidator)
        var validationError = await CallToolErrorAsync(
            _client,
            "create_record",
            new { resource = "write-categories", values = new { name = "FORBIDDEN" } }
        );
        await Assert
            .That(validationError.RootElement.GetProperty("error").GetString())
            .IsEqualTo("validation_failed");
        var valErrors = validationError.RootElement.GetProperty("validationErrors");
        await Assert.That(valErrors.GetArrayLength()).IsGreaterThanOrEqualTo(1);
        await Assert.That(valErrors[0].GetProperty("field").GetString()).IsEqualTo("name");

        // Act 4: UI AllowCreate enabled on write-products, but MCP AllowCreate NOT enabled
        var notAllowed = await CallToolErrorAsync(
            _client,
            "create_record",
            new { resource = "write-products", values = new { name = "Sneaky" } }
        );
        await Assert
            .That(notAllowed.RootElement.GetProperty("error").GetString())
            .IsEqualTo("operation_not_allowed");
    }

    [Test]
    public async Task UpdateRecord_PatchesSuppliedFieldsSupportsOwnedTypesTagsEventsAndReplaceWith()
    {
        // Act 1: patch price, nested owned details.sku, and tags on product 1
        var updated = await CallToolJsonAsync(
            _client,
            "update_record",
            new
            {
                resource = "write-products",
                key = "1",
                values = new
                {
                    price = 35.50m,
                    details = new { sku = "WDG-999" },
                    tags = new[] { "2" },
                },
            }
        );

        // Assert 1: untouched Name preserved, patched fields updated
        await Assert
            .That(updated.RootElement.GetProperty("status").GetString())
            .IsEqualTo("updated");
        var record = updated.RootElement.GetProperty("record");
        await Assert.That(record.GetProperty("name").GetString()).IsEqualTo("Alpha Widget");
        await Assert.That(record.GetProperty("price").GetDecimal()).IsEqualTo(35.50m);
        await Assert.That(record.GetProperty("details.sku").GetString()).IsEqualTo("WDG-999");
        await Assert.That(record.GetProperty("tags").GetArrayLength()).IsEqualTo(1);
        await Assert
            .That(record.GetProperty("tags")[0].GetProperty("title").GetString())
            .IsEqualTo("Clearance");

        // Act 2: OnUpdating rejects > 50% price drop
        var rejected = await CallToolErrorAsync(
            _client,
            "update_record",
            new
            {
                resource = "write-products",
                key = "1",
                values = new { price = 10m },
            }
        );
        await Assert
            .That(rejected.RootElement.GetProperty("error").GetString())
            .IsEqualTo("validation_failed");

        // Act 3: OnUpdating with ReplaceWith returns replacement key
        var versioned = await CallToolJsonAsync(
            _client,
            "update_record",
            new
            {
                resource = "write-versioned-items",
                key = "1",
                values = new { label = "v2" },
            }
        );
        await Assert
            .That(versioned.RootElement.GetProperty("status").GetString())
            .IsEqualTo("updated");
        await Assert.That(versioned.RootElement.GetProperty("key").GetString()).IsNotEqualTo("1");
        await Assert
            .That(versioned.RootElement.GetProperty("record").GetProperty("label").GetString())
            .IsEqualTo("v2");
    }

    [Test]
    public async Task DeleteRecord_SupportsHardDeleteSoftDeleteAndRespectsUiNotMcp()
    {
        // Arrange: create a disposable category
        var created = await CallToolJsonAsync(
            _client,
            "create_record",
            new { resource = "write-categories", values = new { name = "Disposable" } }
        );
        var key = created.RootElement.GetProperty("key").GetString()!;

        // Act 1: hard delete category
        var deleted = await CallToolJsonAsync(
            _client,
            "delete_record",
            new { resource = "write-categories", key }
        );

        // Assert 1
        await Assert
            .That(deleted.RootElement.GetProperty("status").GetString())
            .IsEqualTo("deleted");
        var missing = await CallToolErrorAsync(
            _client,
            "get_record",
            new { resource = "write-categories", key }
        );
        await Assert
            .That(missing.RootElement.GetProperty("error").GetString())
            .IsEqualTo("not_found");

        // Act 2: soft delete via OnDeleting + Handled()
        var softDeleted = await CallToolJsonAsync(
            _client,
            "delete_record",
            new { resource = "write-soft-items", key = "1" }
        );
        await Assert
            .That(softDeleted.RootElement.GetProperty("status").GetString())
            .IsEqualTo("deleted");

        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WriteTestDbContext>();
            var row = await db.SoftItems.SingleAsync(x => x.Id == 1);
            await Assert.That(row.IsArchived).IsTrue();
        }

        // Act 3: delete blocked on write-products (UI AllowDelete enabled, MCP AllowDelete NOT enabled)
        var notAllowed = await CallToolErrorAsync(
            _client,
            "delete_record",
            new { resource = "write-products", key = "1" }
        );
        await Assert
            .That(notAllowed.RootElement.GetProperty("error").GetString())
            .IsEqualTo("operation_not_allowed");
    }

    [Test]
    public async Task GlobalReadOnlyMode_SuppressesAllWriteToolsAndBlocksWrites()
    {
        // Arrange
        await using var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var (roApp, roClient) = CreateHost(conn, readOnly: true);
        await using var _ = roApp;
        using var __ = roClient;

        // Act
        var listResponse = await SendRpcAsync(
            roClient,
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "tools/list",
                @params = new { },
            }
        );
        var createError = await CallToolErrorAsync(
            roClient,
            "create_record",
            new { resource = "write-categories", values = new { name = "Blocked" } }
        );

        // Assert
        var toolNames = listResponse
            .RootElement.GetProperty("result")
            .GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .ToArray();

        await Assert.That(toolNames).DoesNotContain("create_record");
        await Assert.That(toolNames).DoesNotContain("update_record");
        await Assert.That(toolNames).DoesNotContain("delete_record");
        await Assert
            .That(createError.RootElement.GetProperty("error").GetString())
            .IsEqualTo("operation_not_allowed");
    }

    [Test]
    public async Task UpdateRecord_CollectionReference_BatchesRelatedKeyLookupAndReportsMissingKeys()
    {
        // Arrange
        await using var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var sqlCapture = new SqlCaptureInterceptor();
        var (app, client) = CreateHost(conn, readOnly: false, sqlCapture);

        try
        {
            sqlCapture.Commands.Clear();

            // Act 1: assign multiple tags in one update
            var updated = await CallToolJsonAsync(
                client,
                "update_record",
                new
                {
                    resource = "write-products",
                    key = "1",
                    values = new { tags = new[] { "2", "1" } },
                }
            );

            // Assert 1: single batched tag lookup query (no per-key N+1)
            var tagSelects = sqlCapture
                .Commands.Where(sql =>
                    sql.Contains("FROM \"Tags\"", StringComparison.Ordinal)
                    && !sql.Contains("JOIN", StringComparison.Ordinal)
                )
                .ToArray();
            await Assert.That(tagSelects.Length).IsEqualTo(1);
            await Assert.That(updated.RootElement.GetProperty("record").GetProperty("tags").GetArrayLength()).IsEqualTo(2);

            // Act 2: mix of valid, missing, and malformed keys
            var missing = await CallToolErrorAsync(
                client,
                "update_record",
                new
                {
                    resource = "write-products",
                    key = "1",
                    values = new { tags = new[] { "1", "999", "not-an-int" } },
                }
            );

            // Assert 2: both missing and malformed keys reported
            await Assert
                .That(missing.RootElement.GetProperty("error").GetString())
                .IsEqualTo("invalid_reference");
            var message = missing.RootElement.GetProperty("message").GetString()!;
            await Assert.That(message).Contains("999");
            await Assert.That(message).Contains("not-an-int");
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }

    [Test]
    public async Task ListRecords_InvalidSortSkipsCountQuery_AndOutOfRangePageSkipsDataQuery()
    {
        // Arrange
        await using var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var sqlCapture = new SqlCaptureInterceptor();
        var (app, client) = CreateHost(conn, readOnly: false, sqlCapture);

        try
        {
            sqlCapture.Commands.Clear();

            // Act 1: invalid sort field should fail before LongCountAsync
            var invalidSort = await CallToolErrorAsync(
                client,
                "list_records",
                new
                {
                    resource = "write-products",
                    sort = new { field = "nonExistent", direction = "asc" },
                }
            );

            // Assert 1: zero SQL commands executed
            await Assert
                .That(invalidSort.RootElement.GetProperty("error").GetString())
                .IsEqualTo("invalid_sort_field");
            await Assert.That(sqlCapture.Commands.Count).IsEqualTo(0);

            // Act 2: out-of-range page should execute count only and skip data query
            var outOfRange = await CallToolJsonAsync(
                client,
                "list_records",
                new { resource = "write-products", page = 99 }
            );

            // Assert 2: only the COUNT(*) query ran
            await Assert.That(sqlCapture.Commands.Count).IsEqualTo(1);
            await Assert.That(sqlCapture.Commands[0]).Contains("COUNT(*)");
            await Assert.That(outOfRange.RootElement.GetProperty("totalCount").GetInt64()).IsEqualTo(1);
            await Assert.That(outOfRange.RootElement.GetProperty("records").GetArrayLength()).IsEqualTo(0);
            await Assert.That(outOfRange.RootElement.GetProperty("hasMore").GetBoolean()).IsFalse();
        }
        finally
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }

    private static (WebApplication App, HttpClient Client) CreateHost(
        SqliteConnection connection,
        bool readOnly,
        SqlCaptureInterceptor? sqlCapture = null
    )
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDbContext<WriteTestDbContext>(options =>
        {
            options.UseSqlite(connection);
            if (sqlCapture is not null)
            {
                options.AddInterceptors(sqlCapture);
            }
        });
        builder
            .Services.AddAuthorizationBuilder()
            .AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
        builder.Services.AddControllersWithViews();
        builder.Services.AddScoped<WriteCategoryValidator>();

        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp =>
            {
                mcp.ServerName = "Write Test MCP";
                mcp.ReadOnly = readOnly;
            });

            admin.AddEfCoreResource<WriteCategory>(resource =>
            {
                resource.UseTitle(c => c.Name);
                resource.UseValidator<WriteCategoryValidator>();
                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields => fields.AddAll());
                    mcp.AllowCreate(create => create.Fields(fields => fields.Add(c => c.Name)));
                    mcp.AllowEdit(edit => edit.Fields(fields => fields.Add(c => c.Name)));
                    mcp.AllowDelete();
                });
            });

            admin.AddEfCoreResource<WriteTag>(resource =>
            {
                resource.UseTitle(t => t.Name);
                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields => fields.AddAll());
                    // Delete gated behind AdminOnly (anonymous caller won't get delete capability)
                    mcp.AllowDelete(delete => delete.RequireAuthorization("AdminOnly"));
                });
            });

            admin.AddEfCoreResource<WriteProduct>(resource =>
            {
                resource.UseTitle(p => p.Name);
                // UI allows Create and Delete — MCP intentionally allows Edit only!
                resource.AllowCreate(create => create.Fields(f => f.Add(p => p.Name)));
                resource.AllowDelete();
                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields =>
                    {
                        fields.AddAll().Exclude(p => p.InternalCostPrice);
                        fields.Add(p => p.Category);
                        fields.Add(p => p.Tags);
                    });
                    mcp.AllowEdit(edit =>
                    {
                        edit.Fields(fields =>
                        {
                            fields.Add(p => p.Price);
                            fields.Add(p => p.CategoryId);
                            fields.Add(p => p.Details.Sku);
                            fields.Add(p => p.Tags);
                        });
                        edit.Events(events =>
                        {
                            events.OnUpdating = (ctx, _) =>
                            {
                                var orig = ctx.Entry.OriginalValues.GetValue<decimal>(
                                    nameof(WriteProduct.Price)
                                );
                                if (ctx.Entity.Price < orig / 2m)
                                {
                                    ctx.Fail(p => p.Price, "Cannot drop price by more than 50%.");
                                }

                                return Task.CompletedTask;
                            };
                        });
                    });
                });
            });

            admin.AddEfCoreResource<WriteSoftItem>(resource =>
            {
                resource.UseTitle(i => i.Title);
                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields => fields.AddAll());
                    mcp.AllowDelete(delete =>
                        delete.Events(events =>
                            events.OnDeleting = async (ctx, ct) =>
                            {
                                ctx.Entity.IsArchived = true;
                                await ctx.Db.SaveChangesAsync(ct);
                                ctx.Handled();
                            }
                        )
                    );
                });
            });

            admin.AddEfCoreResource<WriteVersionedItem>(resource =>
            {
                resource.UseTitle(i => i.Label);
                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields => fields.AddAll());
                    mcp.AllowEdit(edit =>
                    {
                        edit.Fields(fields => fields.Add(i => i.Label));
                        edit.Events(events =>
                            events.OnUpdating = (ctx, _) =>
                            {
                                var newLabel = ctx.Entity.Label;
                                ctx.Entry.Property(i => i.Label).CurrentValue = ctx
                                    .Entry.Property(i => i.Label)
                                    .OriginalValue;
                                var replacement = new WriteVersionedItem { Label = newLabel };
                                ctx.Db.Add(replacement);
                                ctx.ReplaceWith(replacement);
                                return Task.CompletedTask;
                            }
                        );
                    });
                });
            });
        });

        var app = builder.Build();
        app.UseRouting();
        app.UseAuthorization();
        app.MapStellarAdmin();
        app.MapStellarAdminMcp("/admin/mcp");

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WriteTestDbContext>();
            db.Database.EnsureCreated();

            var hardware = new WriteCategory { Name = "Hardware" };
            var featured = new WriteTag { Name = "Featured" };
            var clearance = new WriteTag { Name = "Clearance" };

            db.Categories.Add(hardware);
            db.Tags.AddRange(featured, clearance);
            db.Products.Add(
                new WriteProduct
                {
                    Name = "Alpha Widget",
                    Price = 40m,
                    InternalCostPrice = 10m,
                    Details = new() { Sku = "WDG-001" },
                    Category = hardware,
                    Tags = [featured],
                }
            );
            db.SoftItems.Add(new WriteSoftItem { Title = "Keep Me" });
            db.VersionedItems.Add(new WriteVersionedItem { Label = "v1" });
            db.SaveChanges();
        }

        app.StartAsync().GetAwaiter().GetResult();
        return (app, app.GetTestClient());
    }

    private static string[] GetResourceEnum(JsonElement tool) =>
        tool.GetProperty("inputSchema")
            .GetProperty("properties")
            .GetProperty("resource")
            .GetProperty("enum")
            .EnumerateArray()
            .Select(e => e.GetString()!)
            .ToArray();

    private static async Task<JsonDocument> CallToolJsonAsync(
        HttpClient client,
        string name,
        object arguments
    )
    {
        var response = await SendRpcAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 10,
                method = "tools/call",
                @params = new { name, arguments },
            }
        );

        var result = response.RootElement.GetProperty("result");
        var isError =
            result.TryGetProperty("isError", out var isErrorProp) && isErrorProp.GetBoolean();
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        await Assert.That(isError).IsFalse();

        return JsonDocument.Parse(text);
    }

    private static async Task<JsonDocument> CallToolErrorAsync(
        HttpClient client,
        string name,
        object arguments
    )
    {
        var response = await SendRpcAsync(
            client,
            new
            {
                jsonrpc = "2.0",
                id = 11,
                method = "tools/call",
                @params = new { name, arguments },
            }
        );

        var result = response.RootElement.GetProperty("result");
        var isError =
            result.TryGetProperty("isError", out var isErrorProp) && isErrorProp.GetBoolean();
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        await Assert.That(isError).IsTrue();

        return JsonDocument.Parse(text);
    }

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

        var body = await response.Content.ReadAsStringAsync();
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (string.Equals(mediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
        {
            var dataLine = body.Split('\n')
                .Select(l => l.Trim())
                .First(l => l.StartsWith("data:", StringComparison.Ordinal));
            body = dataLine["data:".Length..].Trim();
        }

        return JsonDocument.Parse(body);
    }

    private sealed class WriteTestDbContext(DbContextOptions<WriteTestDbContext> options)
        : DbContext(options)
    {
        public DbSet<WriteCategory> Categories => Set<WriteCategory>();
        public DbSet<WriteProduct> Products => Set<WriteProduct>();
        public DbSet<WriteTag> Tags => Set<WriteTag>();
        public DbSet<WriteSoftItem> SoftItems => Set<WriteSoftItem>();
        public DbSet<WriteVersionedItem> VersionedItems => Set<WriteVersionedItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WriteProduct>(b =>
            {
                b.OwnsOne(p => p.Details);
                b.HasMany(p => p.Tags).WithMany();
            });
        }
    }

    private sealed class WriteCategoryValidator : IResourceValidator<WriteCategory>
    {
        public Task ValidateAsync(
            ResourceValidationContext<WriteCategory> context,
            CancellationToken cancellationToken
        )
        {
            if (
                string.Equals(
                    context.Resource.Name,
                    "FORBIDDEN",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                context.Fail(c => c.Name, "The name 'FORBIDDEN' is reserved.");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class WriteCategory
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;
    }

    private sealed class WriteTag
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class WriteProduct
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal InternalCostPrice { get; set; }
        public WriteProductDetails Details { get; set; } = new();
        public int? CategoryId { get; set; }
        public WriteCategory? Category { get; set; }
        public List<WriteTag> Tags { get; set; } = [];
    }

    private sealed class WriteProductDetails
    {
        public string? Sku { get; set; }
    }

    private sealed class WriteSoftItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public bool IsArchived { get; set; }
    }

    private sealed class WriteVersionedItem
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    private sealed class SqlCaptureInterceptor : DbCommandInterceptor
    {
        public List<string> Commands { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            Commands.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<object> result,
            CancellationToken cancellationToken = default
        )
        {
            Commands.Add(command.CommandText);
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
