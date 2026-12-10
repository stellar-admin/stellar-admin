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

// Reproduces the motivating customer scenario ("Before" baseline): an EF Core entity storing a
// space-delimited string column edited with a dependent multi-select SelectEditor and validated
// by an existing async cross-row validator.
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

        var select = document.RequiredElement("ui-select[name='Entity.Domains']");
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

        var dependent = document.RequiredElement("admin-dependent-field[field='Entity.Domains']");
        using var parents = JsonDocument.Parse(dependent.GetAttribute("parents")!);
        var parent = parents.RootElement.EnumerateArray().Single();
        await Assert
            .That(parent.GetProperty("name").GetString())
            .IsEqualTo("Entity.Setting.Provider");
        await Assert.That(parent.GetProperty("field").GetString()).IsEqualTo("Setting.Provider");
    }

    [Test]
    public async Task Dependents_ProviderChanged_RefreshesDomainChoicesAndClearsSelection()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditFirstUrl);
        values["changed"] = "Setting.Provider";
        values["Model.Setting.Provider"] = "Beta";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(DependentsUrl, content);
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var select = document.RequiredElement("ui-select[name='Entity.Domains']");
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
        values.Add(new("Entity.Setting.Provider", "Beta"));
        values.Add(new("Entity.Domains", "UK"));
        values.Add(new("Entity.Domains", "DE"));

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
        values.Add(new("Entity.Setting.Provider", "Alpha"));
        values.Add(new("Entity.Domains", "AU"));
        values.Add(new("Entity.Domains", "SG"));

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
    public async Task Create_OverlappingDomains_RejectsWithoutPersistingAndShowsErrorInSummaryOnly()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Setting.Provider", "Alpha"));
        values.Add(new("Entity.Domains", "AU"));
        values.Add(new("Entity.Domains", "SG"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector(".validation-summary-errors")?.TextContent)
            .Contains("Domains already configured for Alpha: AU.");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Domains']")?.TextContent.Trim())
            .IsEqualTo("");

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        await Assert.That(await db.AncillariesSettings.CountAsync()).IsEqualTo(3);
    }

    [Test]
    public async Task Edit_OverlappingDomains_RejectsWithoutPersistingAndShowsErrorInSummaryOnly()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Setting.Provider", "Alpha"));
        values.Add(new("Entity.Domains", "AU"));
        values.Add(new("Entity.Domains", "JP"));

        // Act
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector(".validation-summary-errors")?.TextContent)
            .Contains("Domains already configured for Alpha: JP.");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Domains']")?.TextContent.Trim())
            .IsEqualTo("");

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        var unchanged = await db.AncillariesSettings.SingleAsync(setting => setting.Id == 1);
        await Assert.That(unchanged.Domain).IsEqualTo("AU NZ");
    }

    [Test]
    public async Task Create_MultipleValidatorErrors_AccumulatesAllErrorsInSummaryOnly()
    {
        // Arrange
        await using var sut = await CreateHostAsync();
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Setting.Provider", "Blocked"));
        values.Add(new("__sa_collection.Entity.Domains", "true"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var summary = document.QuerySelector(".validation-summary-errors")?.TextContent;
        await Assert.That(summary).Contains("Provider is not allowed.");
        await Assert.That(summary).Contains("Select at least one domain.");
        await Assert
            .That(
                document
                    .QuerySelector("[data-valmsg-for='Entity.Setting.Provider']")
                    ?.TextContent.Trim()
            )
            .IsEqualTo("");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Domains']")?.TextContent.Trim())
            .IsEqualTo("");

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
        values.Add(new("Entity.Setting.Provider", "Beta"));
        values.Add(new("Entity.Domains", "UK"));
        values.Add(new("Entity.Domains", "DE"));
        values.Add(new("Entity.Domains", "FR"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector(".validation-summary-errors")?.TextContent)
            .Contains("Beta allows at most two domains per setting.");

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AncillariesDbContext>();
        await Assert.That(await db.AncillariesSettings.CountAsync()).IsEqualTo(3);
    }

    private static void ConfigureFields(ResourceFieldsBuilder<AncillariesSettingForm> fields)
    {
        fields
            .Add(form => form.Setting.Provider)
            .UseSelectEditor(select => select.UseItems(ProviderChoices));

        fields
            .Add(form => form.Domains)
            .DependsOn(form => form.Setting.Provider)
            .UseSelectEditor(select =>
                select.UseItems(
                    (form, _, _) => Task.FromResult(GetDomainChoices(form.Setting.Provider))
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

                resource.AllowCreate<AncillariesSettingForm>(
                    form => form.Setting,
                    create =>
                    {
                        create.Fields(ConfigureFields);
                        create.Events(events =>
                            events.OnCreating = async (context, cancellationToken) =>
                            {
                                context.Entity.Domain = string.Join(' ', context.Model.Domains);

                                var validator = context.Services.GetRequiredService<
                                    IExternalValidator<AncillariesSetting>
                                >();
                                var result = await validator.ValidateAsync(
                                    context.Entity,
                                    cancellationToken
                                );
                                foreach (var error in result.Errors)
                                {
                                    context.Fail(error.ErrorMessage);
                                }
                            }
                        );
                    }
                );

                resource.AllowEdit<AncillariesSettingForm>(
                    form => form.Setting,
                    edit =>
                    {
                        edit.Fields(ConfigureFields);
                        edit.Events(events =>
                        {
                            events.OnLoaded = (context, _) =>
                            {
                                context.Model.Domains = context
                                    .Entity.Domain.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                    .ToList();

                                return Task.CompletedTask;
                            };
                            events.OnUpdating = async (context, cancellationToken) =>
                            {
                                context.Entity.Domain = string.Join(' ', context.Model.Domains);

                                var validator = context.Services.GetRequiredService<
                                    IExternalValidator<AncillariesSetting>
                                >();
                                var result = await validator.ValidateAsync(
                                    context.Entity,
                                    cancellationToken
                                );
                                foreach (var error in result.Errors)
                                {
                                    context.Fail(error.ErrorMessage);
                                }
                            };
                        });
                    }
                );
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

    public sealed class AncillariesSettingForm
    {
        public List<string> Domains { get; set; } = [];

        public AncillariesSetting Setting { get; set; } = new();
    }
}
