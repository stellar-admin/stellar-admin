using System.ComponentModel.DataAnnotations;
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

public class McpDataAnnotationsTests
{
    [Test]
    public async Task DescribeResource_PopulatesLabelsDescriptionsFormatsAndConstraintsFromDataAnnotations()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(connection);
        await using var _ = app;
        using var __ = client;

        // Act
        var response = await CallToolAsync(
            client,
            "describe_resource",
            new { resource = "catalog-items" }
        );
        var payload = ParseToolPayload(response, out var isError);

        // Assert
        await Assert.That(isError).IsFalse();

        var readFields = payload
            .GetProperty("fields")
            .EnumerateArray()
            .ToDictionary(
                f => f.GetProperty("name").GetString()!,
                StringComparer.OrdinalIgnoreCase
            );

        await Assert
            .That(readFields["title"].GetProperty("label").GetString())
            .IsEqualTo("Display title");
        await Assert
            .That(readFields["title"].GetProperty("description").GetString())
            .IsEqualTo("Public product title.");

        await Assert
            .That(readFields["supportEmail"].GetProperty("label").GetString())
            .IsEqualTo("Support email");
        await Assert
            .That(readFields["supportEmail"].GetProperty("description").GetString())
            .IsEqualTo("Customer contact address.");
        await Assert
            .That(readFields["supportEmail"].GetProperty("format").GetString())
            .IsEqualTo("email");

        await Assert
            .That(readFields["unitPrice"].GetProperty("label").GetString())
            .IsEqualTo("Unit Price");
        await Assert
            .That(readFields["unitPrice"].GetProperty("format").GetString())
            .IsEqualTo("currency");

        await Assert.That(readFields["skuCode"].GetProperty("label").GetString()).IsEqualTo("SKU");

        var createFields = payload
            .GetProperty("create")
            .GetProperty("fields")
            .EnumerateArray()
            .ToDictionary(
                f => f.GetProperty("name").GetString()!,
                StringComparer.OrdinalIgnoreCase
            );

        await Assert.That(createFields["title"].GetProperty("required").GetBoolean()).IsTrue();
        var titleConstraints = createFields["title"].GetProperty("constraints");
        await Assert.That(titleConstraints.GetProperty("minLength").GetInt32()).IsEqualTo(3);
        await Assert.That(titleConstraints.GetProperty("maxLength").GetInt32()).IsEqualTo(80);

        // Fluent description override wins over [Display(Description)]
        await Assert
            .That(createFields["supportEmail"].GetProperty("description").GetString())
            .IsEqualTo("Override support email for create.");

        var priceConstraints = createFields["unitPrice"].GetProperty("constraints");
        await Assert.That(priceConstraints.GetProperty("minimum").GetDecimal()).IsEqualTo(0.01m);
        await Assert.That(priceConstraints.GetProperty("maximum").GetDecimal()).IsEqualTo(9999.99m);

        var skuConstraints = createFields["skuCode"].GetProperty("constraints");
        await Assert
            .That(skuConstraints.GetProperty("pattern").GetString())
            .IsEqualTo("^[A-Z]{2}-[0-9]{4}$");
    }

    [Test]
    public async Task StagedApprovals_FormatDiffsWithLabelsDisplayFormatsAndEnumNames_AndRenderLabelsInReviewUi()
    {
        // Arrange
        await using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var (app, client) = CreateHost(connection);
        await using var _ = app;
        using var __ = client;

        int itemId;
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AnnotationsTestDbContext>();
            var item = new CatalogItem
            {
                Title = "Starter Widget",
                SupportEmail = "help@example.com",
                UnitPrice = 10m,
                SkuCode = "AB-1234",
                OwnerName = null,
                Tier = CatalogTier.StandardTier,
            };
            db.Items.Add(item);
            await db.SaveChangesAsync();
            itemId = item.Id;
        }

        // Act - stage an update touching formatted price, null-display owner, and enum tier
        var stagePayload = ParseToolPayload(
            await CallToolAsync(
                client,
                "update_record",
                new
                {
                    resource = "catalog-items",
                    key = itemId.ToString(),
                    values = new
                    {
                        unitPrice = 25.5,
                        ownerName = "Alice",
                        tier = "EnterprisePlan",
                    },
                }
            ),
            out var stageError
        );

        await Assert.That(stageError).IsFalse();
        var changeRequestId = stagePayload.GetProperty("changeRequestId").GetString()!;

        var detailPayload = ParseToolPayload(
            await CallToolAsync(client, "get_change_request", new { id = changeRequestId }),
            out var detailError
        );

        // Assert - MCP change request diffs carry labels and formatted values
        await Assert.That(detailError).IsFalse();
        var diffs = detailPayload
            .GetProperty("fieldDiffs")
            .EnumerateArray()
            .ToDictionary(
                d => d.GetProperty("field").GetString()!,
                StringComparer.OrdinalIgnoreCase
            );

        await Assert
            .That(diffs["unitPrice"].GetProperty("label").GetString())
            .IsEqualTo("Unit Price");
        await Assert.That(diffs["unitPrice"].GetProperty("before").GetString()).IsEqualTo("10.00");
        await Assert.That(diffs["unitPrice"].GetProperty("after").GetString()).IsEqualTo("25.50");

        await Assert
            .That(diffs["ownerName"].GetProperty("label").GetString())
            .IsEqualTo("Owner Name");
        await Assert
            .That(diffs["ownerName"].GetProperty("before").GetString())
            .IsEqualTo("Unassigned");
        await Assert.That(diffs["ownerName"].GetProperty("after").GetString()).IsEqualTo("Alice");

        await Assert.That(diffs["tier"].GetProperty("label").GetString()).IsEqualTo("Service Tier");
        await Assert
            .That(diffs["tier"].GetProperty("before").GetString())
            .IsEqualTo("Standard Tier");
        await Assert
            .That(diffs["tier"].GetProperty("after").GetString())
            .IsEqualTo("Enterprise Plan");

        // Act - fetch Approvals Review page HTML
        var reviewUrl = stagePayload.GetProperty("reviewUrl").GetString()!;
        var reviewResponse = await client.GetAsync(reviewUrl);
        var reviewHtml = await reviewResponse.Content.ReadAsStringAsync();

        // Assert - Review page renders human-friendly labels and formatted before/after values
        await Assert.That(reviewResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(reviewHtml).Contains("Unit Price");
        await Assert.That(reviewHtml).Contains("10.00");
        await Assert.That(reviewHtml).Contains("25.50");
        await Assert.That(reviewHtml).Contains("Owner Name");
        await Assert.That(reviewHtml).Contains("Unassigned");
        await Assert.That(reviewHtml).Contains("Service Tier");
        await Assert.That(reviewHtml).Contains("Standard Tier");
        await Assert.That(reviewHtml).Contains("Enterprise Plan");
    }

    private static (WebApplication App, HttpClient Client) CreateHost(SqliteConnection connection)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        builder.Services.AddDbContext<AnnotationsTestDbContext>(options =>
            options.UseSqlite(connection)
        );
        builder.Services.AddControllersWithViews();
        builder.Services.AddStellarAdmin(admin =>
        {
            admin.AddMcp(mcp => mcp.ReadOnly = false);
            admin.AddEfCoreResource<CatalogItem>(resource =>
            {
                resource.UseTitle(item => item.Title);
                resource.EnableMcp(mcp =>
                {
                    mcp.Fields(fields => fields.AddAll());
                    mcp.AllowCreate(create =>
                    {
                        create.Fields(fields =>
                        {
                            fields.Add(item => item.Title);
                            fields.Add(
                                item => item.SupportEmail,
                                f => f.Description = "Override support email for create."
                            );
                            fields.Add(item => item.UnitPrice);
                            fields.Add(item => item.SkuCode);
                            fields.Add(item => item.OwnerName);
                            fields.Add(item => item.Tier);
                        });
                    });
                    mcp.AllowEdit(edit =>
                    {
                        edit.RequireApproval = true;
                        edit.Fields(fields =>
                        {
                            fields.Add(item => item.Title);
                            fields.Add(item => item.SupportEmail);
                            fields.Add(item => item.UnitPrice);
                            fields.Add(item => item.SkuCode);
                            fields.Add(item => item.OwnerName);
                            fields.Add(item => item.Tier);
                        });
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
            scope
                .ServiceProvider.GetRequiredService<AnnotationsTestDbContext>()
                .Database.EnsureCreated();
        }

        app.StartAsync().GetAwaiter().GetResult();
        return (app, app.GetTestServer().CreateClient());
    }

    private static async Task<JsonDocument> CallToolAsync(
        HttpClient client,
        string toolName,
        object arguments
    )
    {
        var body = JsonSerializer.Serialize(
            new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "tools/call",
                @params = new { name = toolName, arguments },
            }
        );

        using var request = new HttpRequestMessage(HttpMethod.Post, "/admin/mcp")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await client.SendAsync(request);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync();

        var jsonLine = raw.Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            )
            .FirstOrDefault(line => line.StartsWith("data:", StringComparison.Ordinal));
        var payload = jsonLine is not null ? jsonLine["data:".Length..].Trim() : raw.Trim();

        return JsonDocument.Parse(payload);
    }

    private static JsonElement ParseToolPayload(JsonDocument rpcResponse, out bool isError)
    {
        var result = rpcResponse.RootElement.GetProperty("result");
        isError =
            result.TryGetProperty("isError", out var isErrorProp)
            && isErrorProp.ValueKind == JsonValueKind.True;
        var text = result.GetProperty("content")[0].GetProperty("text").GetString()!;
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private enum CatalogTier
    {
        StandardTier = 0,

        [Display(Name = "Enterprise Plan")]
        EnterprisePlan = 1,
    }

    private sealed class CatalogItem
    {
        public int Id { get; set; }

        [Required]
        [StringLength(80, MinimumLength = 3)]
        [Display(Name = "Display title", Description = "Public product title.")]
        public string Title { get; set; } = "";

        [EmailAddress]
        [Display(Name = "Support email", Description = "Customer contact address.")]
        public string? SupportEmail { get; set; }

        [Range(typeof(decimal), "0.01", "9999.99")]
        [DataType(DataType.Currency)]
        [DisplayFormat(DataFormatString = "{0:0.00}")]
        public decimal UnitPrice { get; set; }

        [RegularExpression("^[A-Z]{2}-[0-9]{4}$")]
        [Display(Name = "SKU")]
        public string? SkuCode { get; set; }

        [DisplayFormat(NullDisplayText = "Unassigned")]
        public string? OwnerName { get; set; }

        [Display(Name = "Service Tier")]
        public CatalogTier Tier { get; set; }
    }

    private sealed class AnnotationsTestDbContext(
        DbContextOptions<AnnotationsTestDbContext> options
    ) : DbContext(options)
    {
        public DbSet<CatalogItem> Items => Set<CatalogItem>();
    }
}
