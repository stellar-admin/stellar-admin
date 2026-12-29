using System.Collections.Concurrent;
using System.Net;
using AngleSharp.Dom;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceLookupTests
{
    [Test]
    public async Task Edit_DisplaysSelectionFromReferenceLoadedWithEntity()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource => ConfigureLookupEdit(resource, _ => { }),
            commands
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/1");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(DisplayText(document)).IsEqualTo("Office");
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(commands.Single()).Contains("JOIN \"Category\"");
    }

    [Test]
    public async Task Edit_WithReferenceFrom_DisplaysSelectionFromReferenceLoadedWithEntity()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                ConfigureLookupEdit(
                    resource,
                    items => items.ReferenceFrom<Product>(product => product.Category)
                ),
            commands
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(DisplayText(document)).IsEqualTo("Technology");
        await Assert.That(commands.Count).IsEqualTo(1);
    }

    [Test]
    public async Task Edit_DescriptionThroughReference_IncludesReferenceWithEntity()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                ConfigureLookupEdit(
                    resource,
                    items =>
                        items.UseDescription(category =>
                            category.Parent!.Name + " / " + category.Name
                        )
                ),
            commands
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(DisplayText(document)).IsEqualTo("Technology");
        await Assert.That(DescriptionText(document)).IsEqualTo("Office / Technology");
        await Assert.That(commands.Count).IsEqualTo(1);
    }

    [Test]
    public async Task Edit_DescriptionThroughCollection_QueriesSelection()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                ConfigureLookupEdit(
                    resource,
                    items => items.UseDescription(category => category.Products.Count.ToString())
                ),
            commands
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(DescriptionText(document)).IsEqualTo("2");
        await Assert.That(commands.Count).IsEqualTo(2);
    }

    [Test]
    public async Task Edit_DescriptionFromEntityArgument_QueriesSelection()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                ConfigureLookupEdit(
                    resource,
                    items => items.UseDescription(category => Describe(category))
                ),
            commands
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(DescriptionText(document)).IsEqualTo("TECHNOLOGY");
        await Assert.That(commands.Count).IsEqualTo(2);
    }

    [Test]
    public async Task RejectedEdit_DisplaysChangedSelection()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            ConfigureLookupEdit(resource, _ => { })
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/1");
        values["Entity.CategoryId"] = "3";
        values["Entity.Price"] = "0";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(DisplayText(document)).IsEqualTo("Technology");
    }

    [Test]
    public async Task Create_DisplaysSelectionWithoutNavigation()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowCreate(create =>
                create.Fields(fields =>
                {
                    fields.Add(product => product.Name);
                    fields.Add(product => product.Price);
                    fields
                        .Add(product => product.CategoryId)
                        .UseLookupSelectEditor(options => ConfigureItems(options, _ => { }));
                })
            )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.CategoryId"] = "2";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(DisplayText(document)).IsEqualTo("Beverage");
    }

    [Test]
    public async Task Create_WithKeyOfZero_HasNoSelectedItem()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowCreate(create =>
            {
                create.UseFactory(() => new Product { CategoryId = 0 });
                create.Fields(fields =>
                {
                    fields.Add(product => product.Name);
                    fields
                        .Add(product => product.CategoryId)
                        .UseLookupSelectEditor(options => ConfigureItems(options, _ => { }));
                });
            })
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelectorAll("admin-lookup-select ui-select-item"))
            .IsEmpty();
        await Assert
            .That(
                document
                    .QuerySelector("admin-lookup-select ui-select")
                    ?.GetAttribute("placeholder")
            )
            .IsEqualTo("Choose category Id");
    }

    [Test]
    public async Task Search_MatchesTextIgnoringCase()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            ConfigureLookupEdit(resource, _ => { })
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryId&term=OFF"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(ResultValues(document)).IsEquivalentTo(["1"]);
        await Assert.That(ResultTexts(document)).IsEquivalentTo(["Office"]);
    }

    [Test]
    public async Task Search_PagesItemsOrderedByText()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            ConfigureLookupEdit(resource, _ => { }, pageSize: 2)
        );
        using var client = sut.CreateClient();
        using var first = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryId"
        );
        var firstPage = await first.ReadDocumentAsync();
        var more = first.Headers.GetValues("X-Lookup-Next-Url").Single();

        // Act
        using var second = await client.GetAsync(more);
        var secondPage = await second.ReadDocumentAsync();

        // Assert
        await Assert.That(string.Join(',', ResultTexts(firstPage))).IsEqualTo("Beverage,Office");
        await Assert.That(ResultTexts(secondPage)).IsEquivalentTo(["Technology"]);
        await Assert.That(second.Headers.Contains("X-Lookup-Next-Url")).IsFalse();
    }

    [Test]
    public async Task Search_UsesConfiguredPropertiesOrderAndDescription()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            ConfigureLookupEdit(
                resource,
                items =>
                    items
                        .SearchOn(category => "Code " + category.Id.ToString())
                        .UseDescription(category => "Code " + category.Id.ToString())
                        .OrderBy(category => category.Id)
            )
        );
        using var client = sut.CreateClient();
        using var byText = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryId&term=office"
        );
        var byTextPage = await byText.ReadDocumentAsync();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryId&term=code"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(ResultTexts(byTextPage)).IsEmpty();
        await Assert
            .That(string.Join(',', ResultTexts(document)))
            .IsEqualTo("Office,Beverage,Technology");
        await Assert
            .That(
                string.Join(
                    ',',
                    document
                        .QuerySelectorAll(".sa-select-item-description")
                        .Select(element => element.TextContent.Trim())
                )
            )
            .IsEqualTo("Code 1,Code 2,Code 3");
    }

    [Test]
    public async Task Search_UseImage_ShowsImagesForItemsWithUrls()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            ConfigureLookupEdit(
                resource,
                items =>
                    items
                        .OrderBy(category => category.Id)
                        .UseImage(category =>
                            category.Id == 1 ? null : "/images/" + category.Id.ToString() + ".png"
                        )
            )
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryId"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert
            .That(
                document
                    .QuerySelectorAll("ui-select-item img[data-media='image']")
                    .Select(image => image.GetAttribute("src"))
            )
            .IsEquivalentTo(["/images/2.png", "/images/3.png"]);
    }

    [Test]
    public async Task Edit_UseIcon_ShowsIconOfSelection()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            ConfigureLookupEdit(resource, items => items.UseIcon(_ => "tag"))
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/1");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert
            .That(document.QuerySelector("admin-lookup-select ui-select-item svg[data-media='icon']"))
            .IsNotNull();
    }

    [Test]
    public async Task CreateFromLookup_SelectsCreatedEntity()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit(edit =>
                    edit.Fields(fields =>
                        fields
                            .Add(product => product.CategoryId)
                            .UseLookupSelectEditor(options =>
                            {
                                ConfigureItems(options, _ => { });
                                options.EnableCreate();
                            })
                    )
                ),
            configureAdmin: admin =>
                admin.AddEfCoreResource<Category>(resource =>
                    resource.AllowCreate(create =>
                        create.Fields(fields => fields.Add(category => category.Name))
                    )
                )
        );
        using var client = sut.CreateClient();
        var page = await client.GetDocumentAsync("/stellaradmin/products/edit/1");
        var createUrl = page.QuerySelector("[data-lookup-select='create']")!
            .GetAttribute("data-sheet-open")!;
        var selectionUrl = page.QuerySelector("admin-lookup-select")!
            .GetAttribute("selection-url")!;
        var values = await PrepareForm(client, createUrl);
        values["Sheet.Name"] = "Garden";

        // Act
        using var created = await client.PostAsync(createUrl, new FormUrlEncodedContent(values));
        var key = (await created.ReadDocumentAsync())
            .QuerySelector("admin-lookup-created")
            ?.GetAttribute("value");
        var selection = await client.GetDocumentAsync($"{selectionUrl}&value={key}");

        // Assert
        await Assert
            .That(createUrl)
            .IsEqualTo(
                "/stellaradmin/categories/createsheet?for=Entity_CategoryId-lookup&level=1"
            );
        await Assert.That(key).IsEqualTo("4");
        var item = selection.QuerySelector("ui-select-item")!;
        await Assert.That(item.GetAttribute("value")).IsEqualTo("4");
        await Assert
            .That(item.QuerySelector("ui-select-item-text")?.TextContent)
            .IsEqualTo("Garden");
    }

    [Test]
    public async Task Edit_WrappedModel_DisplaysSelectionFromReferenceLoadedWithEntity()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit<WrappedLookupEditModel>(
                    model => model.Entity,
                    edit =>
                        edit.Fields(fields =>
                        {
                            fields.Add(model => model.Entity.Price);
                            fields
                                .Add(model => model.Entity.CategoryId)
                                .UseLookupSelectEditor(options => ConfigureItems(options, _ => { }));
                        })
                ),
            commands
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/1");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(DisplayText(document)).IsEqualTo("Office");
        await Assert.That(commands.Count).IsEqualTo(1);
        await Assert.That(commands.Single()).Contains("JOIN \"Category\"");
    }

    private sealed class WrappedLookupEditModel
    {
        public Product Entity { get; set; } = new();
    }

    private static void ConfigureLookupEdit(
        EfCoreResourceBuilder<Product> resource,
        Action<EfCoreLookupItemsBuilder<Category>> configure,
        int pageSize = 20
    ) =>
        resource.AllowEdit(edit =>
            edit.Fields(fields =>
            {
                fields.Add(product => product.Price);
                fields
                    .Add(product => product.CategoryId)
                    .UseLookupSelectEditor(options =>
                    {
                        options.PageSize = pageSize;
                        ConfigureItems(options, configure);
                    });
            })
        );

    private static void ConfigureItems(
        LookupSelectEditor options,
        Action<EfCoreLookupItemsBuilder<Category>> configure
    ) => options.UseItems<Category>(category => category.Id, category => category.Name, configure);

    private static string? DescriptionText(IDocument document) =>
        document
            .QuerySelector("admin-lookup-select ui-select-item .sa-select-item-description")
            ?.TextContent;

    private static string Describe(Category category) => category.Name.ToUpperInvariant();

    private static string? DisplayText(IDocument document) =>
        document
            .QuerySelector("admin-lookup-select ui-select-item ui-select-item-text")
            ?.TextContent;

    private static string[] ResultTexts(IDocument document) =>
        document
            .QuerySelectorAll("ui-select-item-text")
            .Select(element => element.TextContent.Trim())
            .ToArray();

    private static string[] ResultValues(IDocument document) =>
        document
            .QuerySelectorAll("ui-select-item")
            .Select(element => element.GetAttribute("value") ?? "")
            .ToArray();
}
