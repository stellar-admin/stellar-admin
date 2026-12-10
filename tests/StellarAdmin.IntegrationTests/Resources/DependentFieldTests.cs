using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using TUnit.Assertions.Enums;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class DependentFieldTests
{
    private const string DependentsUrl =
        "/stellaradmin/products/dependents/7?form=edit&prefix=Entity";
    private const string EditUrl = "/stellaradmin/products/edit/7";

    [Test]
    public async Task EditForm_DependentField_RendersInElementThatNamesItsParents()
    {
        // Arrange
        await using var sut = await CreateHost(new() { CountryId = 1 });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var field = document.RequiredElement("admin-dependent-field[field='Entity.CityId']");
        await Assert.That(field.GetAttribute("refresh-url")).IsEqualTo(DependentsUrl);
        using var parents = JsonDocument.Parse(field.GetAttribute("parents")!);
        var parent = parents.RootElement.EnumerateArray().Single();
        await Assert.That(parent.GetProperty("name").GetString()).IsEqualTo("Entity.CountryId");
        await Assert.That(parent.GetProperty("field").GetString()).IsEqualTo("CountryId");
        await Assert.That(parent.GetProperty("label").GetString()).IsEqualTo("Country");
        await Assert
            .That(document.QuerySelector("admin-dependent-field[field='Entity.CountryId']"))
            .IsNull();
    }

    [Test]
    public async Task EditForm_DependentField_HasNoNameAttribute()
    {
        // Arrange
        await using var sut = await CreateHost(new() { CountryId = 1 });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        await Assert.That(document.QuerySelectorAll("admin-dependent-field[name]")).IsEmpty();
    }

    [Test]
    public async Task EditForm_ParentHasValue_LoadsChoicesFromTheForm()
    {
        // Arrange
        await using var sut = await CreateHost(new() { CountryId = 1, CityId = 11 });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var select = document.RequiredElement("select[name='Entity.CityId']");
        await Assert.That(select.HasAttribute("disabled")).IsFalse();
        await Assert
            .That(select.TextContents("option"))
            .IsEquivalentTo(["Not set", "Kyoto", "Osaka"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task EditForm_ParentEmpty_DisablesSelectWithGeneratedTextAndClearsValue()
    {
        // Arrange
        await using var sut = await CreateHost(new() { CityId = 11 });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var select = document.RequiredElement("select[name='Entity.CityId']");
        await Assert.That(select.HasAttribute("disabled")).IsTrue();
        await Assert.That(select.TextContents("option")).IsEquivalentTo(["Select Country first"]);
        await Assert
            .That(
                document
                    .RequiredElement("input[type='hidden'][name='Entity.CityId']")
                    .GetAttribute("value")
            )
            .IsEqualTo("");
    }

    [Test]
    public async Task EditForm_ParentEmpty_ShowsEmptyTextInPlaceOfTheChoiceGroup()
    {
        // Arrange
        await using var sut = await CreateHost(new() { CountryId = 1, StopIds = [101] });
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var field = document.RequiredElement("admin-dependent-field[field='Entity.StopIds']");
        await Assert
            .That(field.RequiredElement(".sa-dependent-empty").TextContent.Trim())
            .IsEqualTo("Choose a city to see its stops");
        await Assert.That(field.QuerySelector("input[type='checkbox']")).IsNull();
        await Assert
            .That(
                field
                    .RequiredElement("input[name='__sa_collection.Entity.StopIds']")
                    .GetAttribute("value")
            )
            .IsEqualTo("true");
    }

    [Test]
    public async Task EditForm_ParentEmpty_DisablesLookupSelectAndClearsValue()
    {
        // Arrange
        await using var sut = await CreateHost(new());
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var field = document.RequiredElement("admin-dependent-field[field='Entity.PlaceId']");
        var select = field.RequiredElement("ui-select");
        await Assert.That(select.HasAttribute("disabled")).IsTrue();
        await Assert
            .That(select.RequiredElement("ui-select-value").GetAttribute("placeholder"))
            .IsEqualTo("Select Country first");
        await Assert
            .That(
                field
                    .RequiredElement("input[type='hidden'][name='Entity.PlaceId']")
                    .GetAttribute("value")
            )
            .IsEqualTo("");
    }

    [Test]
    public async Task Dependents_ParentChanged_RendersDependentsWithClearedValues()
    {
        // Arrange
        await using var sut = await CreateHost(new() { CountryId = 1, CityId = 11 });
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditUrl);
        values["changed"] = "CountryId";
        values["Model.CountryId"] = "2";
        values["Model.CityId"] = "11";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(DependentsUrl, content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(
                document
                    .QuerySelectorAll("admin-dependent-field")
                    .Select(field => field.GetAttribute("field")!)
            )
            .IsEquivalentTo(
                ["Entity.CityId", "Entity.PlaceId", "Entity.StopIds"],
                CollectionOrdering.Matching
            );
        var select = document.RequiredElement("select[name='Entity.CityId']");
        await Assert
            .That(select.TextContents("option"))
            .IsEquivalentTo(["Not set", "Valparaíso"], CollectionOrdering.Matching);
        await Assert.That(select.QuerySelector("option[selected]")).IsNull();
        await Assert
            .That(
                document
                    .RequiredElement(
                        "admin-dependent-field[field='Entity.StopIds'] .sa-dependent-empty"
                    )
                    .TextContent.Trim()
            )
            .IsEqualTo("Choose a city to see its stops");
    }

    [Test]
    public async Task Dependents_UnknownField_ReturnsNotFound()
    {
        // Arrange
        await using var sut = await CreateHost(new());
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditUrl);
        values["changed"] = "PlaceId";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(DependentsUrl, content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task LookupSelect_ParentValues_PassToNextPageUrl()
    {
        // Arrange
        await using var sut = await CreateHost(
            new(),
            fields =>
            {
                fields.Add(trip => trip.CountryId).UseNativeSelectEditor(UseCountries);
                fields
                    .Add(trip => trip.PlaceId)
                    .DependsOn(trip => trip.CountryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.PageSize = 1;
                        lookup.UseSource<PlaceLookupSource>(trip => trip.CountryId!.Value);
                    });
            }
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect/7?form=edit&field=PlaceId&Model.CountryId=1"
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(response.Headers.GetValues("X-Lookup-Next-Url").Single())
            .IsEqualTo(
                "/stellaradmin/products/lookupselect/7?form=edit&field=PlaceId&skip=1&Model.CountryId=1"
            );
    }

    [Test]
    public async Task LookupSelect_ParentValues_SearchWithTheArgument()
    {
        // Arrange
        await using var sut = await CreateHost(new());
        using var client = sut.CreateClient();
        var source = sut.Services.GetRequiredService<PlaceLookupSource>();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect/7?form=edit&field=PlaceId&Model.CountryId=1"
        );

        // Assert
        await Assert.That(source.SearchedCountries).IsEquivalentTo([1]);
        await Assert
            .That(
                document
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value")!)
            )
            .IsEquivalentTo(["1", "2"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task LookupSelect_ParentEmpty_ReturnsNotFound()
    {
        // Arrange
        await using var sut = await CreateHost(new());
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect/7?form=edit&field=PlaceId"
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task EditForm_DependentSelectEditorParentEmpty_DisablesSelectAndEmitsClearInputs()
    {
        // Arrange
        await using var sut = await CreateHost(
            new() { StopIds = [101] },
            ConfigureSelectEditorFields
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var cityField = document.RequiredElement("admin-dependent-field[field='Entity.CityId']");
        var citySelect = cityField.RequiredElement("ui-select");
        await Assert.That(citySelect.HasAttribute("disabled")).IsTrue();
        await Assert.That(citySelect.HasAttribute("name")).IsFalse();
        await Assert
            .That(citySelect.RequiredElement("ui-select-value").GetAttribute("placeholder"))
            .IsEqualTo("Select Country first");
        await Assert
            .That(
                cityField
                    .RequiredElement("input[type='hidden'][name='Entity.CityId']")
                    .GetAttribute("value")
            )
            .IsEqualTo("");

        var stopsField = document.RequiredElement("admin-dependent-field[field='Entity.StopIds']");
        var stopsSelect = stopsField.RequiredElement("ui-select");
        await Assert.That(stopsSelect.HasAttribute("disabled")).IsTrue();
        await Assert.That(stopsSelect.HasAttribute("multiple")).IsTrue();
        await Assert
            .That(stopsSelect.RequiredElement("ui-select-value").GetAttribute("placeholder"))
            .IsEqualTo("Choose a city to see its stops");
        await Assert
            .That(
                stopsField
                    .RequiredElement("input[type='hidden'][name='__sa_collection.Entity.StopIds']")
                    .GetAttribute("value")
            )
            .IsEqualTo("true");
    }

    [Test]
    public async Task Dependents_ParentSelectEditorChanged_RefreshesDependentSelectEditor()
    {
        // Arrange
        await using var sut = await CreateHost(
            new() { CountryId = 1, CityId = 11 },
            ConfigureSelectEditorFields
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditUrl);
        values["changed"] = "CountryId";
        values["Model.CountryId"] = "2";
        values["Model.CityId"] = "11";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(DependentsUrl, content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        var citySelect = document.RequiredElement(
            "admin-dependent-field[field='Entity.CityId'] ui-select[name='Entity.CityId']"
        );
        await Assert.That(citySelect.HasAttribute("disabled")).IsFalse();
        await Assert.That(citySelect.HasAttribute("default-value")).IsFalse();
        await Assert
            .That(
                citySelect
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("label")!)
            )
            .IsEquivalentTo(["Valparaíso"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Dependents_NestedPropertyPaths_RendersParentMetadataAndRefreshes()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<NestedTripModel, NestedTripHandler>(edit =>
                    edit.Fields(fields =>
                    {
                        fields
                            .Add(model => model.Route.CountryId)
                            .UseNativeSelectEditor(UseCountries);
                        fields
                            .Add(model => model.Route.CityId)
                            .DependsOn(model => model.Route.CountryId)
                            .UseNativeSelectEditor(select =>
                                select.UseItems(
                                    (model, _, _) =>
                                        Task.FromResult(Cities(model.Route.CountryId!.Value))
                                )
                            );
                    })
                );
            },
            configureServices: services =>
                services.AddSingleton(
                    new TripFieldsState
                    {
                        Model = new() { CountryId = 1, CityId = 11 },
                    }
                )
        );
        using var client = sut.CreateClient();

        // Act
        var editDocument = await client.GetDocumentAsync(EditUrl);
        var values = await PrepareForm(client, EditUrl);
        values["changed"] = "Route.CountryId";
        values["Model.Route.CountryId"] = "2";
        values["Model.Route.CityId"] = "11";
        using var refreshResponse = await client.PostAsync(
            DependentsUrl,
            new FormUrlEncodedContent(values)
        );
        var refreshDocument = await refreshResponse.ReadDocumentAsync();

        // Assert
        var dependent = editDocument.RequiredElement(
            "admin-dependent-field[field='Entity.Route.CityId']"
        );
        using var parents = JsonDocument.Parse(dependent.GetAttribute("parents")!);
        var parent = parents.RootElement.EnumerateArray().Single();
        await Assert
            .That(parent.GetProperty("name").GetString())
            .IsEqualTo("Entity.Route.CountryId");
        await Assert.That(parent.GetProperty("field").GetString()).IsEqualTo("Route.CountryId");
        await Assert.That(parent.GetProperty("label").GetString()).IsEqualTo("Country");

        await Assert.That(refreshResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var refreshedSelect = refreshDocument.RequiredElement("select[name='Entity.Route.CityId']");
        await Assert
            .That(refreshedSelect.TextContents("option"))
            .IsEquivalentTo(["Not set", "Valparaíso"], CollectionOrdering.Matching);
        await Assert.That(refreshedSelect.QuerySelector("option[selected]")).IsNull();
    }

    private sealed class NestedTripModel
    {
        public TripFieldsModel Route { get; set; } = new();
    }

    private sealed class NestedTripHandler(TripFieldsState state)
        : StellarAdmin.Resources.IResourceEditHandler<NestedTripModel>
    {
        public Task<NestedTripModel?> FindAsync(string id, CancellationToken cancellationToken) =>
            Task.FromResult<NestedTripModel?>(
                id == "7"
                    ? new()
                    {
                        Route = new()
                        {
                            Id = 7,
                            CountryId = state.Model.CountryId,
                            CityId = state.Model.CityId,
                        },
                    }
                    : null
            );

        public Task<StellarAdmin.Resources.ResourceOperationResult> UpdateAsync(
            string id,
            NestedTripModel model,
            CancellationToken cancellationToken
        )
        {
            state.Model = model.Route;

            return Task.FromResult(StellarAdmin.Resources.ResourceOperationResult.Success());
        }
    }

    private static void ConfigureSelectEditorFields(ResourceFieldsBuilder<TripFieldsModel> fields)
    {
        fields
            .Add(trip => trip.CountryId)
            .UseSelectEditor(select =>
                select.UseItems([new ChoiceItem("1", "Japan"), new ChoiceItem("2", "Chile")])
            );
        fields
            .Add(trip => trip.CityId)
            .DependsOn(trip => trip.CountryId)
            .UseSelectEditor(select =>
                select.UseItems((trip, _, _) => Task.FromResult(Cities(trip.CountryId!.Value)))
            );
        fields
            .Add(trip => trip.StopIds)
            .DependsOn(
                trip => trip.CityId,
                city => city.EmptyText = "Choose a city to see its stops"
            )
            .UseSelectEditor(select =>
                select.UseItems(
                    (trip, _, _) =>
                        Task.FromResult<IReadOnlyList<ChoiceItem>>([
                            new($"{trip.CityId}1", "Station"),
                            new($"{trip.CityId}2", "Harbour"),
                        ])
                )
            );
    }

    private static IReadOnlyList<ChoiceItem> Cities(int countryId) =>
        countryId == 1 ? [new("11", "Kyoto"), new("12", "Osaka")] : [new("21", "Valparaíso")];

    private static void ConfigureFields(ResourceFieldsBuilder<TripFieldsModel> fields)
    {
        fields.Add(trip => trip.CountryId).UseNativeSelectEditor(UseCountries);
        fields
            .Add(trip => trip.CityId)
            .DependsOn(trip => trip.CountryId)
            .UseNativeSelectEditor(select =>
                select.UseItems((trip, _, _) => Task.FromResult(Cities(trip.CountryId!.Value)))
            );
        fields
            .Add(trip => trip.PlaceId)
            .DependsOn(trip => trip.CountryId)
            .UseLookupSelectEditor(lookup =>
                lookup.UseSource<PlaceLookupSource>(trip => trip.CountryId!.Value)
            );
        fields
            .Add(trip => trip.StopIds)
            .DependsOn(
                trip => trip.CityId,
                city => city.EmptyText = "Choose a city to see its stops"
            )
            .UseCheckboxGroupEditor(group =>
                group.UseItems(
                    (trip, _, _) =>
                        Task.FromResult<IReadOnlyList<ChoiceItem>>([
                            new($"{trip.CityId}1", "Station"),
                            new($"{trip.CityId}2", "Harbour"),
                        ])
                )
            );
    }

    private static Task<WebApplication> CreateHost(
        TripFieldsModel model,
        Action<ResourceFieldsBuilder<TripFieldsModel>>? configureFields = null
    ) =>
        StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<TripFieldsModel, TripFieldsHandler>(edit =>
                    edit.Fields(configureFields ?? ConfigureFields)
                );
            },
            configureServices: services =>
                services
                    .AddSingleton(new TripFieldsState { Model = model })
                    .AddSingleton<PlaceLookupSource>()
        );

    private static void UseCountries(NativeSelectEditor select) =>
        select.UseItems([new ChoiceItem("1", "Japan"), new ChoiceItem("2", "Chile")]);
}
