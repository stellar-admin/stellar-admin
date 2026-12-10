using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using TUnit.Assertions.Enums;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

// Reproduces the motivating customer scenario after Stage 2 (string-path Fail): an EF Core entity
// storing a space-delimited string column edited directly with a dependent multi-select
// SelectEditor via HasConversion, passing runtime validator property names to context.Fail until
// Stage 3 replaces the manual save-event loops.
public class AncillariesSettingScenarioTests
{
    private const string CreateUrl = "/stellaradmin/ancillaries-settings/create";
    private const string DependentsUrl =
        "/stellaradmin/ancillaries-settings/dependents/1?form=edit&prefix=Entity";
    private const string EditFirstUrl = "/stellaradmin/ancillaries-settings/edit/1";
    private const string IndexUrl = "/stellaradmin/ancillaries-settings";

    private static readonly IReadOnlyList<ChoiceItem> ProviderChoices =
    [
        new("Alpha", "Alpha"),
        new("Beta", "Beta"),
        new("Blocked", "Blocked"),
    ];

    [Test]
    public async Task IndexPage_DisplaysSeparateBadgeForEachDomain()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(IndexUrl);
        var document = await response.ReadDocumentAsync();

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(logs.ConfigurationProblems).IsEmpty();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var firstRowBadges = document
            .QuerySelectorAll("tbody tr")
            .First()
            .QuerySelectorAll("[data-slot='badge']")
            .Select(badge => badge.TextContent.Trim());
        await Assert.That(firstRowBadges).IsEquivalentTo(["AU", "NZ"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task EditPage_LoadsDelimitedDomainIntoMultiSelectForProvider()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(EditFirstUrl);
        var document = await response.ReadDocumentAsync();

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(logs.ConfigurationProblems).IsEmpty();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var select = document.RequiredElement("ui-select[name='Entity.Domain']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert
            .That(
                select
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value")!)
            )
            .IsEquivalentTo(["AU", "NZ", "SG", "JP"], CollectionOrdering.Matching);
        await Assert
            .That(
                select
                    .QuerySelectorAll("ui-select-item[data-selected]")
                    .Select(item => item.GetAttribute("value")!)
            )
            .IsEquivalentTo(["AU", "NZ"], CollectionOrdering.Matching);

        var dependent = document.RequiredElement("admin-dependent-field[field='Entity.Domain']");
        using var parents = JsonDocument.Parse(dependent.GetAttribute("parents")!);
        var parent = parents.RootElement.EnumerateArray().Single();
        await Assert.That(parent.GetProperty("name").GetString()).IsEqualTo("Entity.Provider");
        await Assert.That(parent.GetProperty("field").GetString()).IsEqualTo("Provider");
    }

    [Test]
    public async Task Dependents_ProviderChanged_RefreshesDomainChoicesAndClearsSelection()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditFirstUrl);
        values["changed"] = "Provider";
        values["Model.Provider"] = "Beta";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(DependentsUrl, content);
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var select = document.RequiredElement("ui-select[name='Entity.Domain']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert
            .That(
                select
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value")!)
            )
            .IsEquivalentTo(["US", "CA", "UK", "DE", "FR"], CollectionOrdering.Matching);
        await Assert.That(select.QuerySelectorAll("ui-select-item[data-selected]")).IsEmpty();
    }

    [Test]
    public async Task Create_ValidNonOverlappingDomains_SavesSpaceDelimitedString()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Provider", "Beta"));
        values.Add(new("Entity.Domain", "UK"));
        values.Add(new("Entity.Domain", "DE"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        var created = await db.AncillariesSettings.SingleAsync(setting =>
            setting.Provider == "Beta" && setting.Id != 2
        );
        await Assert.That(created.Domain).IsEqualTo("UK DE");
    }

    [Test]
    public async Task Edit_ValidNonOverlappingDomains_UpdatesSpaceDelimitedString()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Provider", "Alpha"));
        values.Add(new("Entity.Domain", "AU"));
        values.Add(new("Entity.Domain", "SG"));

        // Act
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        var updated = await db.AncillariesSettings.SingleAsync(setting => setting.Id == 1);
        await Assert.That(updated.Domain).IsEqualTo("AU SG");
    }

    [Test]
    public async Task Create_OverlappingDomains_RejectsWithoutPersistingAndShowsErrorOnDomainField()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Provider", "Alpha"));
        values.Add(new("Entity.Domain", "AU"));
        values.Add(new("Entity.Domain", "SG"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Domain']")?.TextContent.Trim())
            .Contains("Domains already configured for Alpha: AU.");
        await Assert.That(document.QuerySelector(".validation-summary-errors")).IsNull();

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        await Assert.That(await db.AncillariesSettings.CountAsync()).IsEqualTo(3);
    }

    [Test]
    public async Task Edit_OverlappingDomains_RejectsWithoutPersistingAndShowsErrorOnDomainField()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Provider", "Alpha"));
        values.Add(new("Entity.Domain", "AU"));
        values.Add(new("Entity.Domain", "JP"));

        // Act
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Domain']")?.TextContent.Trim())
            .Contains("Domains already configured for Alpha: JP.");
        await Assert.That(document.QuerySelector(".validation-summary-errors")).IsNull();

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        var unchanged = await db.AncillariesSettings.SingleAsync(setting => setting.Id == 1);
        await Assert.That(unchanged.Domain).IsEqualTo("AU NZ");
    }

    [Test]
    public async Task Create_MultipleValidatorErrors_ShowsEachErrorOnItsField()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Provider", "Blocked"));
        values.Add(new("__sa_collection.Entity.Domain", "true"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Provider']")?.TextContent.Trim())
            .Contains("Provider is not allowed.");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Domain']")?.TextContent.Trim())
            .Contains("Select at least one domain.");
        await Assert.That(document.QuerySelector(".validation-summary-errors")).IsNull();

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        await Assert.That(await db.AncillariesSettings.CountAsync()).IsEqualTo(3);
    }

    [Test]
    public async Task Create_ModelLevelValidatorError_ShowsInValidationSummary()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Provider", "Beta"));
        values.Add(new("Entity.Domain", "UK"));
        values.Add(new("Entity.Domain", "DE"));
        values.Add(new("Entity.Domain", "FR"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector(".validation-summary-errors")?.TextContent)
            .Contains("Beta allows at most two domains per setting.");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Provider']")?.TextContent.Trim())
            .IsEqualTo("");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Domain']")?.TextContent.Trim())
            .IsEqualTo("");

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        await Assert.That(await db.AncillariesSettings.CountAsync()).IsEqualTo(3);
    }

    private static void ConfigureFields(ResourceFieldsBuilder<AncillariesSetting> fields)
    {
        fields
            .Add(setting => setting.Provider)
            .UseSelectEditor(select => select.UseItems(ProviderChoices));

        fields
            .Add(setting => setting.Domain)
            .HasConversion(
                convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                convertBack: values => string.Join(' ', values)
            )
            .DependsOn(setting => setting.Provider)
            .UseSelectEditor(select =>
                select.UseItems(
                    (setting, _, _) => Task.FromResult(GetDomainChoices(setting.Provider))
                )
            );
    }

    private static async Task<WebApplication> CreateHostAsync()
    {
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions
            {
                ApplicationName = typeof(AncillariesSettingScenarioTests).Assembly.GetName().Name,
                EnvironmentName = "Development",
            }
        );
        builder.WebHost.UseTestServer();

        var logs = new RecordingLoggerProvider();
        builder.Logging.AddProvider(logs);
        builder.Services.AddSingleton(logs);

        builder.Services.AddSingleton(_ =>
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();
            return connection;
        });
        builder.Services.AddDbContext<AncillariesDbContext>(
            (services, options) =>
                options.UseSqlite(services.GetRequiredService<SqliteConnection>())
        );
        builder.Services.AddScoped<
            IExternalValidator<AncillariesSetting>,
            AncillariesSettingValidator
        >();

        builder.Services.AddStellarAdmin(admin =>
            admin.AddEfCoreResource<AncillariesSetting>(resource =>
            {
                resource.Index(index =>
                    index.AddTable(
                        "table",
                        table =>
                            table.Columns(columns =>
                            {
                                columns.Add(setting => setting.Provider);
                                columns.Add(
                                    setting =>
                                        setting.Domain.Split(
                                            ' ',
                                            StringSplitOptions.RemoveEmptyEntries
                                        ),
                                    column =>
                                    {
                                        column.Title = "Domains";
                                        column.UseDisplay<BadgeDisplay>();
                                    }
                                );
                            })
                    )
                );

                resource.AllowCreate(create =>
                {
                    create.Fields(ConfigureFields);
                    create.Events(events =>
                        events.OnCreating = async (context, cancellationToken) =>
                        {
                            var validator = context.Services.GetRequiredService<
                                IExternalValidator<AncillariesSetting>
                            >();
                            var result = await validator.ValidateAsync(
                                context.Entity,
                                cancellationToken
                            );
                            foreach (var error in result.Errors)
                            {
                                context.Fail(error.PropertyName, error.ErrorMessage);
                            }
                        }
                    );
                });

                resource.AllowEdit(edit =>
                {
                    edit.Fields(ConfigureFields);
                    edit.Events(events =>
                        events.OnUpdating = async (context, cancellationToken) =>
                        {
                            var validator = context.Services.GetRequiredService<
                                IExternalValidator<AncillariesSetting>
                            >();
                            var result = await validator.ValidateAsync(
                                context.Entity,
                                cancellationToken
                            );
                            foreach (var error in result.Errors)
                            {
                                context.Fail(error.PropertyName, error.ErrorMessage);
                            }
                        }
                    );
                });
            })
        );

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
            await db.Database.EnsureCreatedAsync();
            db.AncillariesSettings.AddRange(
                new AncillariesSetting
                {
                    Id = 1,
                    Provider = "Alpha",
                    Domain = "AU NZ",
                },
                new AncillariesSetting
                {
                    Id = 2,
                    Provider = "Beta",
                    Domain = "US CA",
                },
                new AncillariesSetting
                {
                    Id = 3,
                    Provider = "Alpha",
                    Domain = "JP",
                }
            );
            await db.SaveChangesAsync();
        }

        app.MapStellarAdmin();
        await app.StartAsync();

        return app;
    }

    private static IReadOnlyList<ChoiceItem> GetDomainChoices(string? provider) =>
        provider switch
        {
            "Alpha" => [new("AU", "AU"), new("NZ", "NZ"), new("SG", "SG"), new("JP", "JP")],
            "Beta" =>
            [
                new("US", "US"),
                new("CA", "CA"),
                new("UK", "UK"),
                new("DE", "DE"),
                new("FR", "FR"),
            ],
            "Blocked" => [new("AU", "AU"), new("NZ", "NZ")],
            _ => [],
        };
}
