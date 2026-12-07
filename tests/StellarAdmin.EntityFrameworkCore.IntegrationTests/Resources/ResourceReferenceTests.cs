using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;
using StellarAdmin.Testing;
using TUnit.Assertions.Enums;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceReferenceTests
{
    [Test]
    public async Task CheckboxGroupEditor_LoadsOrderedEntityChoices()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        await using var scope = sut.Services.CreateAsyncScope();
        var editor = TestEditors.Create<CheckboxGroupEditor<Product>>();
        editor.UseItems<Category>(
            category => category.Id,
            category => category.Name,
            items => items.OrderBy(category => category.Name)
        );
        var handler = new ChoiceEditorHandler(editor, scope.ServiceProvider);
        var context = new FieldEditorContext(nameof(Product.CategoryId), new Product(), null);

        // Act
        var choices =
            (IReadOnlyList<ChoiceItem>)
                (await handler.PrepareAsync(context, CancellationToken.None))!;

        // Assert
        await Assert
            .That(string.Join(',', choices.Select(choice => choice.Title)))
            .IsEqualTo("Beverage,Office,Technology");
        await Assert
            .That(choices.Select(choice => choice.Value).ToArray())
            .IsEquivalentTo(["2", "1", "3"]);
    }

    [Test]
    public async Task RadioGroupEditor_LoadsEntityChoicesWithDescriptionsAndGroups()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        await using var scope = sut.Services.CreateAsyncScope();
        var editor = TestEditors.Create<RadioGroupEditor<Product>>();
        editor.UseItems<Category>(
            category => category.Id,
            category => category.Name,
            items =>
                items
                    .OrderBy(category => category.Name)
                    .UseDescription(category => category.Name + " supplies")
                    .UseGroup(category => category.Id == 2 ? "Food" : null)
        );
        var handler = new ChoiceEditorHandler(editor, scope.ServiceProvider);
        var context = new FieldEditorContext(nameof(Product.CategoryId), new Product(), null);

        // Act
        var choices =
            (IReadOnlyList<ChoiceItem>)
                (await handler.PrepareAsync(context, CancellationToken.None))!;

        // Assert
        await Assert
            .That(choices)
            .IsEquivalentTo(
                [
                    new ChoiceItem("2", "Beverage")
                    {
                        Description = "Beverage supplies",
                        Group = new("Food"),
                    },
                    new ChoiceItem("1", "Office") { Description = "Office supplies" },
                    new ChoiceItem("3", "Technology") { Description = "Technology supplies" },
                ],
                CollectionOrdering.Matching
            );
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChoiceEditor_UseCodeOrUseAvatar_LoadsEntityMedia(bool avatar)
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        await using var scope = sut.Services.CreateAsyncScope();
        var editor = TestEditors.Create<RadioGroupEditor<Product>>();
        editor.UseItems<Category>(
            category => category.Id,
            category => category.Name,
            items =>
            {
                items.OrderBy(category => category.Name);
                if (avatar)
                {
                    items.UseAvatar(category =>
                        category.Id == 2 ? null : "/images/" + category.Name
                    );
                }
                else
                {
                    items.UseCode(category =>
                        category.Id == 2 ? "" : category.Name.Substring(0, 3)
                    );
                }
            }
        );
        var handler = new ChoiceEditorHandler(editor, scope.ServiceProvider);
        var context = new FieldEditorContext(nameof(Product.CategoryId), new Product(), null);

        // Act
        var choices =
            (IReadOnlyList<ChoiceItem>)
                (await handler.PrepareAsync(context, CancellationToken.None))!;

        // Assert
        ItemMedia?[] expected = avatar
            ?
            [
                new ItemMedia.Avatar(null),
                new ItemMedia.Avatar("/images/Office"),
                new ItemMedia.Avatar("/images/Technology"),
            ]
            : [null, new ItemMedia.Code("Off"), new ItemMedia.Code("Tec")];
        await Assert
            .That(choices.Select(choice => choice.Media).ToArray())
            .IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    [Test]
    public async Task NativeSelectEditor_FractionalValues_FormatsInCurrentCulture()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync();
        await using var scope = sut.Services.CreateAsyncScope();
        var editor = TestEditors.Create<NativeSelectEditor<Product>>();
        editor.UseItems<Category>(
            category => category.Id + 0.5,
            category => category.Name,
            items => items.OrderBy(category => category.Id)
        );
        var handler = new ChoiceEditorHandler(editor, scope.ServiceProvider);
        var context = new FieldEditorContext(nameof(Product.CategoryId), new Product(), null);
        var previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        IReadOnlyList<ChoiceItem> choices;

        // Act
        try
        {
            choices =
                (IReadOnlyList<ChoiceItem>)
                    (await handler.PrepareAsync(context, CancellationToken.None))!;
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }

        // Assert
        await Assert
            .That(choices.Select(choice => choice.Value))
            .IsEquivalentTo(["1,5", "2,5", "3,5"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Index_DisplaysAndSortsByForeignKey()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Index(index =>
                index.AddTable(
                    "table",
                    table =>
                        table.Columns(columns =>
                            columns.Add(product => product.CategoryId, column => column.Sortable())
                        )
                )
            );
        });
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products?sortBy=CategoryId&sortDirection=asc"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                string.Join(
                    ',',
                    document
                        .QuerySelectorAll("tbody tr td:last-child")
                        .Select(cell => cell.TextContent.Trim())
                )
            )
            .IsEqualTo("1,2,3,3");
    }

    [Test]
    public async Task Create_RendersSortedCategories()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(ConfigureReferenceCreate);
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                string.Join(
                    ',',
                    document
                        .QuerySelectorAll("select[name='Entity.CategoryId'] option")
                        .Select(option => option.TextContent.Trim())
                )
            )
            .IsEqualTo("Not specified,Beverage,Office,Technology");
    }

    [Test]
    public async Task Create_EmptyChoiceOmit_LeavesOutEmptyChoice()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowCreate(create =>
                create.Fields(fields =>
                    fields
                        .Add(product => product.CategoryId)
                        .UseNativeSelectEditor(options =>
                        {
                            options.UseItems<Category>(
                                category => category.Id,
                                category => category.Name
                            );
                            options.EmptyChoice = EmptyChoice.Omit;
                        })
                )
            )
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelectorAll("select[name='Entity.CategoryId'] option").Length)
            .IsEqualTo(3);
        await Assert
            .That(document.QuerySelector("select[name='Entity.CategoryId'] option[value='']"))
            .IsNull();
    }

    [Test]
    public async Task Create_SavesSelectedForeignKey()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(ConfigureReferenceCreate);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "New product";
        values["Entity.Price"] = "25";
        values["Entity.CategoryId"] = "2";
        values["Entity.Hidden"] = "true";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var created = await db.Set<Product>().SingleAsync(product => product.Name == "New product");
        await Assert.That(created.CategoryId).IsEqualTo(2);
        await Assert.That(created.Hidden).IsFalse();
    }

    [Test]
    public async Task Edit_RendersCurrentSelection()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(ConfigureReferenceEdit);
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/1");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                document
                    .QuerySelector("select[name='Entity.CategoryId'] option[selected]")
                    ?.GetAttribute("value")
            )
            .IsEqualTo("1");
    }

    [Test]
    public async Task Edit_UpdatesOnlyConfiguredForeignKey()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(ConfigureReferenceEdit);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/1");
        values["Entity.CategoryId"] = "3";
        values["Entity.Name"] = "Forged";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var updated = await db.Set<Product>().SingleAsync(product => product.Number == 1);
        await Assert.That(updated.CategoryId).IsEqualTo(3);
        await Assert.That(updated.Name).IsEqualTo("Zebra");
    }

    [Test]
    public async Task CustomCreateModel_RendersLookupAndSavesSelectedReference()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(ConfigureCustomCreate);
        using var client = sut.CreateClient();
        using var form = await client.GetAsync("/stellaradmin/products/create");
        var document = await form.ReadDocumentAsync();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Custom product";
        values["Entity.CategoryId"] = "2";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(form.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelectorAll("select[name='Entity.CategoryId'] option").Length)
            .IsEqualTo(4);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var product = await db.Set<Product>().SingleAsync(p => p.Name == "Custom product");
        await Assert.That(product.CategoryId).IsEqualTo(2);
    }

    [Test]
    public async Task CustomCreateModel_RejectedSubmissionReloadsLookup()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(ConfigureCustomCreate);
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
        await Assert
            .That(document.QuerySelectorAll("select[name='Entity.CategoryId'] option").Length)
            .IsEqualTo(4);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Name']")?.TextContent.Trim())
            .IsNotNullOrEmpty();
    }

    [Test]
    public async Task SelectEditor_UseResourceAndEditPost_SavesAndClearsForeignKey()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit(edit =>
                    edit.Fields(fields =>
                        fields
                            .Add(product => product.CategoryId)
                            .UseSelectEditor(select =>
                            {
                                select.UseResource<Category>();
                                select.EnableSearch();
                            })
                    )
                ),
            configureAdmin: admin =>
                admin.AddEfCoreResource<Category>(category => category.UseTitle(c => c.Name))
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/edit/1");
        var setValues = await PrepareForm(client, "/stellaradmin/products/edit/1");
        setValues["Entity.CategoryId"] = "2";
        using var setResponse = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(setValues)
        );
        var savedCategoryId = await ReadCategoryId(sut, 1);

        var clearValues = await PrepareForm(client, "/stellaradmin/products/edit/1");
        clearValues.Remove("Entity.CategoryId");
        clearValues["__sa_select.Entity.CategoryId"] = "true";
        using var clearResponse = await client.PostAsync(
            "/stellaradmin/products/edit/1",
            new FormUrlEncodedContent(clearValues)
        );
        var clearedCategoryId = await ReadCategoryId(sut, 1);

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.CategoryId']");
        await Assert
            .That(select.QuerySelectorAll("ui-select-item").Select(i => i.GetAttribute("label")))
            .IsEquivalentTo(["Office", "Beverage", "Technology"]);
        await Assert.That(setResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(savedCategoryId).IsEqualTo(2);
        await Assert.That(clearResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(clearedCategoryId).IsNull();

        static async Task<int?> ReadCategoryId(
            Microsoft.AspNetCore.Builder.WebApplication app,
            int productId
        )
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            return await db.Set<Product>()
                .Where(product => product.Number == productId)
                .Select(product => product.CategoryId)
                .SingleAsync();
        }
    }

    private static void ConfigureReferenceCreate(EfCoreResourceBuilder<Product> resource)
    {
        resource.AllowCreate(create =>
            create.Fields(fields =>
            {
                fields.Add(product => product.Name);
                fields.Add(product => product.Price);
                fields
                    .Add(product => product.CategoryId)
                    .UseNativeSelectEditor(ConfigureCategoryItems);
            })
        );
    }

    private static void ConfigureCustomCreate(EfCoreResourceBuilder<Product> resource) =>
        resource.AllowCreate<CreateProductModel, CreateProductHandler>(create =>
            create.Fields(fields =>
            {
                fields.Add(model => model.Name);
                fields.Add(model => model.CategoryId).UseNativeSelectEditor(ConfigureCategoryItems);
            })
        );

    private static void ConfigureReferenceEdit(EfCoreResourceBuilder<Product> resource)
    {
        resource.AllowEdit(edit =>
            edit.Fields(fields =>
                fields
                    .Add(product => product.CategoryId)
                    .UseNativeSelectEditor(ConfigureCategoryItems)
            )
        );
    }

    private static void ConfigureCategoryItems(NativeSelectEditor options)
    {
        options.UseItems<Category>(
            category => category.Id,
            category => category.Name,
            items => items.OrderBy(category => category.Name)
        );
        options.EmptyChoiceText = "Not specified";
    }

    public sealed class CreateProductModel
    {
        [Required]
        public string Name { get; set; } = "";

        public int? CategoryId { get; set; }
    }

    public sealed class CreateProductHandler(CatalogDbContext db)
        : IResourceCreateHandler<CreateProductModel>
    {
        public async Task<ResourceOperationResult> CreateAsync(
            CreateProductModel model,
            CancellationToken cancellationToken
        )
        {
            db.Add(
                new Product
                {
                    Name = model.Name,
                    CategoryId = model.CategoryId,
                    Price = 1,
                }
            );
            await db.SaveChangesAsync(cancellationToken);
            return ResourceOperationResult.Success();
        }
    }
}
