using System.Net;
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

public class MultiLookupSelectEditorTests
{
    private const string EditUrl = "/stellaradmin/products/edit/7";

    [Test]
    public async Task SelectedValues_RendersMultipleSelectWithItemsInOrder()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            new() { CategoryIds = [2, 1] }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert.That(editor.Id).IsEqualTo("Entity_CategoryIds-lookup");
        await Assert.That(editor.GetAttribute("multiple")).IsEqualTo("true");
        await Assert
            .That(editor.GetAttribute("results-url"))
            .IsEqualTo(
                "/stellaradmin/products/lookupselect/7?form=edit&field=CategoryIds&for=Entity_CategoryIds-lookup"
            );
        await Assert.That(editor.HasAttribute("selection-url")).IsFalse();

        var select = editor.RequiredElement("ui-select[name='Entity.CategoryIds']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("2, 1");
        await Assert.That(select.QuerySelector("ui-select-value-icon")).IsNull();
        await Assert.That(select.QuerySelector("ui-select-clear")).IsNotNull();
        await Assert
            .That(
                editor
                    .RequiredElement("input[name='__sa_collection.Entity.CategoryIds']")
                    .GetAttribute("value")
            )
            .IsEqualTo("true");

        var items = select.QuerySelectorAll("ui-select-item");
        await Assert
            .That(items.Select(item => item.GetAttribute("value")!))
            .IsEquivalentTo(["2", "1"], CollectionOrdering.Matching);
        await Assert
            .That(items.Select(item => item.RequiredElement("ui-select-item-text").TextContent.Trim()))
            .IsEquivalentTo(["Notebooks", "Cameras"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task MaxLabels_SetsAttributeOnSelectValue()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields =>
                fields
                    .Add(model => model.CategoryIds)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.MaxLabels = 2;
                        UseCategories(lookup);
                    }),
            new() { CategoryIds = [1, 2] }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("ui-select[name='Entity.CategoryIds'] ui-select-value")
                    .GetAttribute("max-labels")
            )
            .IsEqualTo("2");
    }

    [Test]
    public async Task SelectedValues_WithCodes_RendersCodeMediaInItems()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields =>
                fields
                    .Add(model => model.CategoryIds)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.ClassNames.Media = "font-semibold";
                        lookup.UseSource<CodedCategorySource>();
                    }),
            new() { CategoryIds = [2] }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.CategoryIds']");
        await Assert.That(select.QuerySelector("ui-select-value-icon")).IsNull();
        var code = select.RequiredElement("ui-select-item-icon [data-media='code']");
        await Assert.That(code.TextContent).IsEqualTo("NTB");
        await Assert.That(code.ClassList.Contains("font-semibold")).IsTrue();
    }

    [Test]
    public async Task NoValues_RendersEmptyMultipleSelectWithPlaceholder()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields =>
                fields
                    .Add(model => model.CategoryIds)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.Placeholder = "Pick categories";
                        UseCategories(lookup);
                    }),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.CategoryIds']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.HasAttribute("default-value")).IsFalse();
        await Assert.That(select.GetAttribute("placeholder")).IsEqualTo("Pick categories");
        await Assert.That(select.QuerySelectorAll("ui-select-item")).IsEmpty();
    }

    [Test]
    public async Task AllowClearFalse_OmitsClearButton()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields =>
                fields
                    .Add(model => model.CategoryIds)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.AllowClear = false;
                        UseCategories(lookup);
                    }),
            new() { CategoryIds = [1] }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        await Assert
            .That(document.QuerySelector("ui-select[name='Entity.CategoryIds'] ui-select-clear"))
            .IsNull();
    }

    [Test]
    public async Task ReadOnlyMultiple_RendersReadOnlySelectWithoutLookupControls()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields =>
                fields.Add(model => model.FixedCategoryIds).UseLookupSelectEditor(UseCategories),
            new() { FixedCategoryIds = [1, 2] }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert.That(editor.HasAttribute("results-url")).IsFalse();
        var select = editor.RequiredElement("ui-select[name='Entity.FixedCategoryIds']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.HasAttribute("read-only")).IsTrue();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("1, 2");
        await Assert.That(select.QuerySelector("ui-select-clear")).IsNull();
        await Assert.That(select.QuerySelector("ui-select-input")).IsNull();
        await Assert
            .That(select.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Cameras", "Notebooks"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReadOnlyEmpty_RendersReadOnlyEmptyMultipleSelect()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields =>
                fields.Add(model => model.FixedCategoryIds).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.FixedCategoryIds']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.HasAttribute("read-only")).IsTrue();
        await Assert.That(select.QuerySelectorAll("ui-select-item")).IsEmpty();
    }

    [Test]
    public async Task UnknownValue_DisplaysValue()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            new() { CategoryIds = [1, 99] }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("ui-select[name='Entity.CategoryIds']")
                    .TextContents("ui-select-item-text")
            )
            .IsEquivalentTo(["Cameras", "99"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WithoutItems_LogsProblem()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(EditUrl);

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Message.Contains(
                        "instead of LookupSelectEditor because LookupSelectEditor has no items"
                    )
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task PostedValues_ReplaceTheSelection()
    {
        // Arrange
        var state = new MultiLookupFieldsState { Model = new() { CategoryIds = [1] } };
        await using var sut = await CreateStateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            state
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditUrl);
        using var content = new FormUrlEncodedContent(
            values.Concat([
                new("__sa_collection.Entity.CategoryIds", "true"),
                new("Entity.CategoryIds", "2"),
                new("Entity.CategoryIds", "1"),
            ])
        );

        // Act
        using var response = await client.PostAsync(EditUrl, content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(state.Model.CategoryIds)
            .IsEquivalentTo([2, 1], CollectionOrdering.Matching);
    }

    [Test]
    public async Task PostedMarkerWithoutValues_ClearsTheSelection()
    {
        // Arrange
        var state = new MultiLookupFieldsState { Model = new() { CategoryIds = [1, 2] } };
        await using var sut = await CreateStateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            state
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditUrl);
        values["__sa_collection.Entity.CategoryIds"] = "true";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(EditUrl, content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Model.CategoryIds).IsEmpty();
    }

    [Test]
    public async Task RejectedPost_ShowsPostedItemsWithTitlesAndTheError()
    {
        // Arrange
        var state = new MultiLookupFieldsState { Model = new() { LimitedCategoryIds = [1] } };
        await using var sut = await CreateStateHost(
            fields =>
                fields.Add(model => model.LimitedCategoryIds).UseLookupSelectEditor(UseCategories),
            state,
            categories => categories.Add(Category(3, "Lenses"))
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, EditUrl);
        using var content = new FormUrlEncodedContent(
            values.Concat([
                new("__sa_collection.Entity.LimitedCategoryIds", "true"),
                new("Entity.LimitedCategoryIds", "3"),
                new("Entity.LimitedCategoryIds", "1"),
                new("Entity.LimitedCategoryIds", "2"),
            ])
        );

        // Act
        using var response = await client.PostAsync(EditUrl, content);
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(state.Model.LimitedCategoryIds)
            .IsEquivalentTo([1], CollectionOrdering.Matching);
        var select = document.RequiredElement("ui-select[name='Entity.LimitedCategoryIds']");
        await Assert
            .That(select.RequiredElement("ui-select-trigger button").GetAttribute("aria-invalid"))
            .IsEqualTo("true");
        await Assert
            .That(select.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Lenses", "Cameras", "Notebooks"], CollectionOrdering.Matching);
        await Assert
            .That(
                document
                    .RequiredElement("[data-valmsg-for='Entity.LimitedCategoryIds']")
                    .TextContent
            )
            .IsNotEmpty();
    }

    [Test]
    public async Task LookupSelect_FirstPageWithSelected_PinsSelectedGroupAndDeduplicatesResults()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&selected=2"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var pinned = document.RequiredElement("ui-select-group[data-lookup-select='pinned']");
        await Assert
            .That(pinned.RequiredElement("ui-select-group-label").TextContent)
            .IsEqualTo("Selected");
        await Assert
            .That(pinned.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Notebooks"]);
        await Assert
            .That(document.QuerySelector("[data-lookup-select='pinned-separator']"))
            .IsNotNull();
        var allItems = document.QuerySelectorAll("ui-select-item");
        await Assert
            .That(allItems.Select(item => item.GetAttribute("value")!))
            .IsEquivalentTo(["2", "1"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task LookupSelect_ConfiguredSelectedLabel_ReplacesPinnedGroupTitle()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            new(),
            configureAdmin: admin =>
                admin.ConfigureResourceLabels(labels =>
                    labels.Lookup(lookup => lookup.SelectedLabel = _ => "Chosen")
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&selected=1"
        );

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement(
                        "ui-select-group[data-lookup-select='pinned'] ui-select-group-label"
                    )
                    .TextContent
            )
            .IsEqualTo("Chosen");
    }

    [Test]
    public async Task LookupSelect_WithTerm_DoesNotPinSelected()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&selected=2&term=cam"
        );

        // Assert
        await Assert
            .That(document.QuerySelector("ui-select-group[data-lookup-select='pinned']"))
            .IsNull();
        await Assert
            .That(document.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Cameras"]);
    }

    [Test]
    public async Task LookupSelect_AllItemsSelected_PinsWithoutSeparator()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&selected=2&selected=1"
        );

        // Assert
        var pinned = document.RequiredElement("ui-select-group[data-lookup-select='pinned']");
        await Assert
            .That(pinned.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Notebooks", "Cameras"], CollectionOrdering.Matching);
        await Assert
            .That(document.QuerySelector("[data-lookup-select='pinned-separator']"))
            .IsNull();
        await Assert.That(document.QuerySelectorAll("ui-select-item").Length).IsEqualTo(2);
    }

    [Test]
    public async Task LookupSelect_NextPage_SkipsSelectedWithoutRepeatingPinnedGroup()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields =>
                fields
                    .Add(model => model.CategoryIds)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.PageSize = 1;
                        UseCategories(lookup);
                    }),
            new(),
            categories => categories.Add(Category(3, "Lenses"))
        );
        using var client = sut.CreateClient();

        // Act
        using var firstResponse = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&selected=1"
        );
        var first = await firstResponse.ReadDocumentAsync();
        var nextUrl = firstResponse.Headers.GetValues("X-Lookup-Next-Url").Single();
        using var secondResponse = await client.GetAsync($"{nextUrl}&selected=1");
        var second = await secondResponse.ReadDocumentAsync();

        // Assert
        var pinned = first.RequiredElement("ui-select-group[data-lookup-select='pinned']");
        await Assert
            .That(pinned.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Cameras"]);
        await Assert
            .That(
                first
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value")!)
            )
            .IsEquivalentTo(["1", "2"], CollectionOrdering.Matching);
        await Assert
            .That(nextUrl)
            .IsEqualTo("/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&skip=2");

        await Assert
            .That(second.QuerySelector("ui-select-group[data-lookup-select='pinned']"))
            .IsNull();
        await Assert
            .That(second.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Lenses"]);
        await Assert.That(secondResponse.Headers.Contains("X-Lookup-Next-Url")).IsFalse();
    }

    [Test]
    [Arguments("form=edit&field=CategoryIds&value=camera")]
    [Arguments("form=create&field=CategoryIds&value=1")]
    [Arguments("form=edit&field=Unknown&value=1")]
    public async Task LookupSelectItem_InvalidValueOrField_ReturnsNotFound(string query)
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/stellaradmin/products/lookupselectitem?{query}"
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    private static Category Category(int id, string name) =>
        new()
        {
            Id = id,
            Name = name,
            Code = name[..3].ToUpperInvariant(),
        };

    private static Task<WebApplication> CreateHost(
        Action<ResourceFieldsBuilder<MultiLookupFieldsModel>> configureFields,
        MultiLookupFieldsModel model,
        Action<List<Category>>? configureCategories = null,
        Action<StellarAdminBuilder>? configureAdmin = null
    ) =>
        CreateStateHost(
            configureFields,
            new MultiLookupFieldsState { Model = model },
            configureCategories,
            configureAdmin
        );

    private static Task<WebApplication> CreateStateHost(
        Action<ResourceFieldsBuilder<MultiLookupFieldsModel>> configureFields,
        MultiLookupFieldsState state,
        Action<List<Category>>? configureCategories = null,
        Action<StellarAdminBuilder>? configureAdmin = null
    )
    {
        var categories = new CategoryStore();
        configureCategories?.Invoke(categories.Categories);

        return StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<MultiLookupFieldsModel, MultiLookupFieldsHandler>(edit =>
                    edit.Fields(configureFields)
                );
            },
            configureAdmin,
            services =>
                services
                    .AddSingleton(state)
                    .AddSingleton(categories)
                    .AddScoped<CategoryLookupSource>()
        );
    }

    private static void UseCategories<TModel>(LookupSelectEditor<TModel> lookup) =>
        lookup.UseSource<DescribedCategorySource>();
}
