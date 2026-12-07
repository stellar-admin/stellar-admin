using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class MultiLookupCreateTests
{
    private const string CreateSheetUrl =
        "/stellaradmin/categories/createsheet?for=Entity_CategoryIds-lookup&level=1";

    private const string EditUrl = "/stellaradmin/products/edit/7";

    [Test]
    public async Task EditForm_EnableCreate_ShowsNewInPopupFooter()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert
            .That(editor.GetAttribute("results-url"))
            .IsEqualTo(
                "/stellaradmin/products/lookupselect/7?form=edit&field=CategoryIds&for=Entity_CategoryIds-lookup"
            );
        await Assert
            .That(editor.GetAttribute("selection-url"))
            .IsEqualTo("/stellaradmin/products/lookupselectitem?form=edit&field=CategoryIds");
        var create = editor.RequiredElement(
            "[data-lookup-select='footer'] [data-lookup-select='create']"
        );
        await Assert.That(create.GetAttribute("data-sheet-open")).IsEqualTo(CreateSheetUrl);
        await Assert.That(create.TextContent.Trim()).IsEqualTo("New");
    }

    [Test]
    public async Task EditForm_WithoutCreate_HasNoNew()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields
                .Add(model => model.CategoryIds)
                .UseLookupSelectEditor(lookup => UseCategories(lookup, create: false))
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert.That(editor.HasAttribute("selection-url")).IsFalse();
        await Assert.That(editor.QuerySelector("[data-lookup-select='create']")).IsNull();
    }

    [Test]
    public async Task LookupSelect_NoResults_ShowsNew()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&for=Entity_CategoryIds-lookup&term=lenses"
        );

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("[data-lookup-select='message'] [data-lookup-select='create']")
                    .GetAttribute("data-sheet-open")
            )
            .IsEqualTo(CreateSheetUrl);
    }

    [Test]
    public async Task LookupSelect_NoResultsInSheet_OpensCreateFormAtNextLevel()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&for=Entity_CategoryIds-lookup&level=1&term=lenses"
        );

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("[data-lookup-select='message'] [data-lookup-select='create']")
                    .GetAttribute("data-sheet-open")
            )
            .IsEqualTo(
                "/stellaradmin/categories/createsheet?for=Entity_CategoryIds-lookup&level=2"
            );
    }

    [Test]
    public async Task LookupSelect_WithResults_HasNoEmptyCreateButton()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&for=Entity_CategoryIds-lookup&term=cam"
        );

        // Assert
        await Assert.That(document.QuerySelector("[data-lookup-select='create']")).IsNull();
    }

    [Test]
    public async Task LookupSelect_NoResultsWithTriggerPlacement_HasNoEmptyCreateButton()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields
                .Add(model => model.CategoryIds)
                .UseLookupSelectEditor(lookup =>
                {
                    lookup.UseSource<CategoryLookupSource>();
                    lookup.EnableCreate(LookupSelectCreatePlacement.Trigger);
                })
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=CategoryIds&for=Entity_CategoryIds-lookup&term=lenses"
        );

        // Assert
        await Assert.That(document.QuerySelector("[data-lookup-select='create']")).IsNull();
    }

    [Test]
    public async Task EditForm_NoResourceForItems_LogsProblem()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            addCategoryResource: false
        );
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync(EditUrl);

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Message.Contains(
                        "The LookupSelectEditor on CategoryIds has no New button because no resource is registered for Category."
                    )
                )
            )
            .IsTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EditForm_ResourceRequiresAuthorization_ShowsNewToAuthorizedUsers(
        bool authorized
    )
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories),
            resource => resource.RequireAuthorization(policy => policy.RequireRole("Catalog")),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.GetTestClient();
        TestAuthenticationHandler.SignIn(client, "ada", authorized ? ["Catalog"] : []);

        // Act
        var document = await client.GetDocumentAsync(EditUrl);

        // Assert
        await Assert
            .That(document.QuerySelector("[data-lookup-select='create']") is not null)
            .IsEqualTo(authorized);
    }

    [Test]
    public async Task LookupSelectItem_MultiValueField_RendersItem()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryIds).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.GetTestClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselectitem?form=edit&field=CategoryIds&value=2"
        );

        // Assert
        var item = document.RequiredElement("ui-select-item");
        await Assert.That(item.GetAttribute("value")).IsEqualTo("2");
        await Assert
            .That(item.RequiredElement("ui-select-item-text").TextContent)
            .IsEqualTo("Notebooks");
    }

    private static Task<WebApplication> CreateHost(
        Action<ResourceFieldsBuilder<MultiLookupFieldsModel>> configureFields,
        Action<ResourceBuilder<Category>>? configureCategories = null,
        Action<IServiceCollection>? configureServices = null,
        bool addCategoryResource = true
    ) =>
        StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<MultiLookupFieldsModel, MultiLookupFieldsHandler>(edit =>
                    edit.Fields(configureFields)
                );
            },
            admin =>
            {
                if (addCategoryResource)
                {
                    admin.AddCategoryResource(configureCategories);
                }
            },
            services =>
            {
                services
                    .AddSingleton(new MultiLookupFieldsState())
                    .AddSingleton<CategoryStore>()
                    .AddScoped<CategoryLookupSource>();
                configureServices?.Invoke(services);
            }
        );

    private static void UseCategories<TModel>(LookupSelectEditor<TModel> lookup) =>
        UseCategories(lookup, create: true);

    private static void UseCategories<TModel>(LookupSelectEditor<TModel> lookup, bool create)
    {
        lookup.UseSource<CategoryLookupSource>();
        if (create)
        {
            lookup.EnableCreate();
        }
    }
}
