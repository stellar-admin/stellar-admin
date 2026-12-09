using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using StellarAdmin.UI;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class LookupCreateTests
{
    private const string CreateSheetUrl =
        "/stellaradmin/categories/createsheet?for=Entity_CategoryId-lookup&level=1";

    [Test]
    public async Task NewButton_LoadsReferencedResourceCreateFormIntoSheet()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var create = document.RequiredElement(
            "[data-lookup-select='footer'] [data-lookup-select='create']"
        );
        await Assert.That(create.GetAttribute("data-sheet-open")).IsEqualTo(CreateSheetUrl);
        await Assert.That(create.HasAttribute("hx-get")).IsFalse();
        await Assert.That(document.QuerySelector(".sa-lookup-select-trigger-create")).IsNull();
        await Assert
            .That(document.RequiredElement("admin-lookup-select").GetAttribute("selection-url"))
            .IsEqualTo("/stellaradmin/products/lookupselectitem?form=create&field=CategoryId");
    }

    [Test]
    [Arguments(LookupSelectCreatePlacement.Popup, true, false)]
    [Arguments(LookupSelectCreatePlacement.Trigger, false, true)]
    [Arguments(LookupSelectCreatePlacement.Both, true, true)]
    public async Task EnableCreate_Placement_ControlsWhereCreateButtonsAppear(
        LookupSelectCreatePlacement placement,
        bool expectedPopup,
        bool expectedTrigger
    )
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields
                .Add(model => model.CategoryId)
                .UseLookupSelectEditor(lookup =>
                {
                    lookup.UseSource<DescribedCategorySource>();
                    lookup.EnableCreate(placement);
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var popupButton = document.QuerySelector(
            "[data-lookup-select='footer'] [data-lookup-select='create']"
        );
        var triggerButton = document.QuerySelector(".sa-lookup-select-trigger-create");
        await Assert.That(popupButton is not null).IsEqualTo(expectedPopup);
        await Assert.That(triggerButton is not null).IsEqualTo(expectedTrigger);
        if (popupButton is not null)
        {
            await Assert
                .That(popupButton.GetAttribute("data-sheet-open"))
                .IsEqualTo(CreateSheetUrl);
        }

        if (triggerButton is not null)
        {
            await Assert
                .That(triggerButton.GetAttribute("data-sheet-open"))
                .IsEqualTo(CreateSheetUrl);
            await Assert.That(triggerButton.GetAttribute("aria-label")).IsEqualTo("New");
        }
    }

    [Test]
    public async Task NewButton_ExplicitResource_UsesThatResource()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields
                .Add(model => model.CategoryId)
                .UseLookupSelectEditor(lookup =>
                {
                    lookup.UseItems(new UntypedItems());
                    lookup.EnableCreate<Category>();
                })
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("[data-lookup-select='create']")
                    .GetAttribute("data-sheet-open")
            )
            .IsEqualTo(CreateSheetUrl);
    }

    [Test]
    public async Task EnableCreate_UntypedItems_LogsProblem()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields
                .Add(model => model.CategoryId)
                .UseLookupSelectEditor(lookup =>
                {
                    lookup.UseItems(new UntypedItems());
                    lookup.EnableCreate();
                })
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Message.Contains("its items have no type to find a resource for")
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task EnableCreate_NoResourceForItems_LogsProblem()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            addCategoryResource: false
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Message.Contains("no resource is registered for Category.")
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task EnableCreate_ResourceWithoutCreateForm_LogsProblem()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            admin =>
                admin.AddResource<Category>(resource =>
                    resource.UseDataSource<CategoryDataSource>()
                ),
            addCategoryResource: false
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Message.Contains("the categories resource has no create form.")
                )
            )
            .IsTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EnableCreate_ResourceRequiresAuthorization_ShowsNewButtonToAuthorizedUsers(
        bool authorized
    )
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            configureCategories: resource =>
                resource.RequireAuthorization(policy => policy.RequireRole("Catalog")),
            configureServices: TestAuthenticationHandler.Register
        );
        using var client = sut.CreateClient();
        TestAuthenticationHandler.SignIn(client, "ada", authorized ? ["Catalog"] : []);

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(document.QuerySelector("[data-lookup-select='create']") is not null)
            .IsEqualTo(authorized);
        await Assert
            .That(document.RequiredElement("admin-lookup-select").HasAttribute("selection-url"))
            .IsEqualTo(authorized);
    }

    [Test]
    public async Task CreateSheet_RendersCreateFormWithSheetPrefix()
    {
        // Arrange
        await using var sut = await CreateHost(fields => fields.Add(model => model.CategoryId));
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(CreateSheetUrl);

        // Assert
        var sheet = document.RequiredElement("admin-create-sheet");
        await Assert.That(sheet.GetAttribute("for")).IsEqualTo("Entity_CategoryId-lookup");
        await Assert
            .That(sheet.RequiredElement("ui-dialog-title.sa-sheet-title").TextContent)
            .IsEqualTo("Create Category");
        var form = sheet.RequiredElement("form");
        await Assert.That(form.HasAttribute("novalidate")).IsTrue();
        await Assert.That(form.GetAttribute("hx-post")).IsEqualTo(CreateSheetUrl);
        await Assert
            .That(form.GetAttribute("hx-target"))
            .IsEqualTo("closest [data-sheet='content']");
        await Assert
            .That(form.QuerySelector("input[name='__RequestVerificationToken']"))
            .IsNotNull();
        await Assert
            .That(form.RequiredElement("input[name='Sheet.Name']").Id)
            .IsEqualTo("Sheet_Name");
        await Assert
            .That(form.RequiredElement("input[name='Sheet.Code']").Id)
            .IsEqualTo("Sheet_Code");
        await Assert.That(document.QuerySelector("[id^='Entity_']")).IsNull();
        await Assert
            .That(form.RequiredElement("[data-create-sheet='error']").HasAttribute("hidden"))
            .IsTrue();
    }

    [Test]
    public async Task CreateSheet_SectionWithLayout_StacksSection()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryId),
            configureCategories: resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields =>
                    {
                        fields.Clear();
                        fields.AddSection(
                            "Details",
                            section =>
                            {
                                section.Layout = FormSectionLayout.Split;
                                section.Add(category => category.Name);
                            }
                        );
                    })
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(CreateSheetUrl);

        // Assert
        await Assert
            .That(
                document.RequiredElement("[data-slot='form-section']").GetAttribute("data-layout")
            )
            .IsEqualTo("stacked");
    }

    [Test]
    public async Task CreateSheet_LookupField_OpensNextLevel()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/createsheet?for=Entity_ProductId-lookup&level=1"
        );

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert.That(editor.Id).IsEqualTo("Sheet_CategoryId-lookup");
        await Assert
            .That(editor.GetAttribute("results-url"))
            .IsEqualTo(
                "/stellaradmin/products/lookupselect?form=create&field=CategoryId&for=Sheet_CategoryId-lookup&level=1"
            );
        await Assert
            .That(editor.GetAttribute("selection-url"))
            .IsEqualTo("/stellaradmin/products/lookupselectitem?form=create&field=CategoryId");
        await Assert
            .That(
                editor
                    .RequiredElement("[data-lookup-select='create']")
                    .GetAttribute("data-sheet-open")
            )
            .IsEqualTo("/stellaradmin/categories/createsheet?for=Sheet_CategoryId-lookup&level=2");
        var empty = await client.GetDocumentAsync(
            $"{editor.GetAttribute("results-url")}&term=nomatch"
        );
        await Assert
            .That(
                empty
                    .RequiredElement("[data-lookup-select='message'] [data-lookup-select='create']")
                    .GetAttribute("data-sheet-open")
            )
            .IsEqualTo("/stellaradmin/categories/createsheet?for=Sheet_CategoryId-lookup&level=2");
    }

    [Test]
    public async Task CreateSheet_SecondLevel_BindsWithLevelPrefix()
    {
        // Arrange
        await using var sut = await CreateHost(fields => fields.Add(model => model.CategoryId));
        using var client = sut.CreateClient();
        const string url =
            "/stellaradmin/categories/createsheet?for=Sheet_CategoryId-lookup&level=2";

        // Act
        var document = await client.GetDocumentAsync(url);

        // Assert
        var form = document.RequiredElement("admin-create-sheet form");
        await Assert.That(form.GetAttribute("hx-post")).IsEqualTo(url);
        await Assert
            .That(form.RequiredElement("input[name='Sheet2.Name']").Id)
            .IsEqualTo("Sheet2_Name");
        await Assert.That(document.QuerySelector("[id^='Sheet_']")).IsNull();
    }

    [Test]
    public async Task CreateSheetPost_SecondLevel_BindsWithLevelPrefix()
    {
        // Arrange
        await using var sut = await CreateHost(fields => fields.Add(model => model.CategoryId));
        using var client = sut.CreateClient();
        const string url =
            "/stellaradmin/categories/createsheet?for=Sheet_CategoryId-lookup&level=2";
        var values = await PrepareForm(client, url);
        values["Sheet2.Name"] = "Lenses";
        values["Sheet2.Code"] = "LEN";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(url, content);

        // Assert
        var document = await response.ReadDocumentAsync();
        var created = document.RequiredElement("admin-lookup-created");
        await Assert.That(created.GetAttribute("for")).IsEqualTo("Sheet_CategoryId-lookup");
        await Assert.That(created.GetAttribute("value")).IsEqualTo("3");
    }

    [Test]
    public async Task CreateSheet_ConfiguredLabels_ReplaceSaveErrorText()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryId),
            admin =>
                admin.ConfigureResourceLabels(labels =>
                    labels.Sheet(sheet => sheet.SaveErrorDescription = "Nothing was saved.")
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(CreateSheetUrl);

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("[data-create-sheet='error'] [data-slot='alert-description']")
                    .TextContent
            )
            .IsEqualTo("Nothing was saved.");
    }

    [Test]
    [Arguments("/stellaradmin/categories/createsheet?level=1")]
    [Arguments("/stellaradmin/categories/createsheet?for=Entity_CategoryId")]
    [Arguments("/stellaradmin/categories/createsheet?for=Entity_CategoryId&level=0")]
    [Arguments("/stellaradmin/inventory-items/createsheet?for=Entity_CategoryId&level=1")]
    public async Task CreateSheet_WithoutLookupOrCreateForm_ReturnsNotFound(string url)
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryId),
            admin =>
                admin.AddResource<InventoryItem>(resource =>
                    resource.UseDataSource<InventoryItemDataSource>()
                ),
            configureServices: services => services.AddSingleton(new List<InventoryItem>())
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(url);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task CreateSheetPost_Rejected_ReturnsFormWithErrors()
    {
        // Arrange
        await using var sut = await CreateHost(fields => fields.Add(model => model.CategoryId));
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, CreateSheetUrl);
        values["Sheet.Name"] = "Compact cameras";
        values["Sheet.Code"] = "CAM";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(CreateSheetUrl, content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        var sheet = document.RequiredElement("admin-create-sheet");
        await Assert.That(sheet.GetAttribute("for")).IsEqualTo("Entity_CategoryId-lookup");
        await Assert
            .That(sheet.RequiredElement("input[name='Sheet.Name']").GetAttribute("value"))
            .IsEqualTo("Compact cameras");
        await Assert
            .That(sheet.RequiredElement("[data-valmsg-for='Sheet.Code']").TextContent)
            .Contains("The code is already used.");
        await Assert
            .That(sheet.RequiredElement("input[name='Sheet.Code']").GetAttribute("value"))
            .IsEqualTo("CAM");
        await Assert
            .That(sut.Services.GetRequiredService<CategoryStore>().Categories.Count)
            .IsEqualTo(2);
    }

    [Test]
    public async Task CreateSheetPost_InvalidModel_ReturnsFormWithoutCreating()
    {
        // Arrange
        await using var sut = await CreateHost(fields => fields.Add(model => model.CategoryId));
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, CreateSheetUrl);
        values["Sheet.Code"] = "LEN";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(CreateSheetUrl, content);

        // Assert
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(document.RequiredElement("[data-valmsg-for='Sheet.Name']").TextContent)
            .IsNotEmpty();
        await Assert.That(document.QuerySelector("admin-lookup-created")).IsNull();
        await Assert
            .That(sut.Services.GetRequiredService<CategoryStore>().Categories.Count)
            .IsEqualTo(2);
    }

    [Test]
    public async Task CreateSheetPost_Valid_ReturnsKeyFromResource()
    {
        // Arrange
        await using var sut = await CreateHost(fields => fields.Add(model => model.CategoryId));
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, CreateSheetUrl);
        values["Sheet.Name"] = "Lenses";
        values["Sheet.Code"] = "LEN";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(CreateSheetUrl, content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        var created = document.RequiredElement("admin-lookup-created");
        await Assert.That(created.GetAttribute("for")).IsEqualTo("Entity_CategoryId-lookup");
        await Assert.That(created.GetAttribute("value")).IsEqualTo("3");
        var category = sut.Services.GetRequiredService<CategoryStore>().Categories[^1];
        await Assert.That(category.Name).IsEqualTo("Lenses");
        await Assert.That(category.Code).IsEqualTo("LEN");
    }

    [Test]
    public async Task CreateSheetPost_CustomModel_ReturnsKeyFromHandler()
    {
        // Arrange
        await using var sut = await CreateHost(
            fields => fields.Add(model => model.CategoryId),
            admin =>
                admin.AddResource<Category>(resource =>
                {
                    resource.UseDataSource<CategoryDataSource>();
                    resource.AllowCreate<CreateCategoryModel, CreateCategoryHandler>(create =>
                        create.Fields(fields => fields.Add(model => model.Name))
                    );
                }),
            addCategoryResource: false
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, CreateSheetUrl);
        values["Sheet.Name"] = "Tripods";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(CreateSheetUrl, content);

        // Assert
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(document.RequiredElement("admin-lookup-created").GetAttribute("value"))
            .IsEqualTo("3");
    }

    [Test]
    public async Task CreateSheetPost_NoKey_ReturnsCreatedWithoutValue()
    {
        // Arrange
        await using var sut = await CreateHost(fields => fields.Add(model => model.CategoryId));
        using var client = sut.CreateClient();
        var url = "/stellaradmin/products/createsheet?for=Entity_ProductId&level=1";
        var values = await PrepareForm(client, url);
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync(url, content);

        // Assert
        var document = await response.ReadDocumentAsync();
        var created = document.RequiredElement("admin-lookup-created");
        await Assert.That(created.GetAttribute("for")).IsEqualTo("Entity_ProductId");
        await Assert.That(created.HasAttribute("value")).IsFalse();
    }

    [Test]
    public async Task LookupSelectItem_Value_RendersItemDisplay()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselectitem?form=create&field=CategoryId&value=2"
        );

        // Assert
        var item = document.RequiredElement("ui-select-item");
        await Assert.That(item.GetAttribute("value")).IsEqualTo("2");
        await Assert.That(item.GetAttribute("label")).IsEqualTo("Notebooks");
        await Assert
            .That(item.RequiredElement("ui-select-item-text").TextContent)
            .IsEqualTo("Notebooks");
        await Assert
            .That(item.RequiredElement(".sa-select-item-description").TextContent)
            .IsEqualTo("NTB");
    }

    [Test]
    public async Task LookupSelectItem_UnknownKey_FallsBackToFormattedValue()
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
            fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories)
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselectitem?form=create&field=CategoryId&value=99"
        );

        // Assert
        var item = document.RequiredElement("ui-select-item");
        await Assert.That(item.GetAttribute("value")).IsEqualTo("99");
        await Assert.That(item.RequiredElement("ui-select-item-text").TextContent).IsEqualTo("99");
    }

    [Test]
    [Arguments("form=create&field=CategoryId")]
    [Arguments("form=create&field=CategoryId&value=abc")]
    [Arguments("form=create&field=PrimaryCategoryId&value=2")]
    [Arguments("form=edit&field=CategoryId&value=2")]
    public async Task LookupSelectItem_UnknownFieldOrValue_ReturnsNotFound(string query)
    {
        // Arrange
        await using var sut = await CreateHost(fields =>
        {
            fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories);
            fields.Add(model => model.PrimaryCategoryId);
        });
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/stellaradmin/products/lookupselectitem?{query}"
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    private static Task<WebApplication> CreateHost(
        Action<ResourceFieldsBuilder<LookupFieldsModel>> configureFields,
        Action<StellarAdminBuilder>? configureAdmin = null,
        Action<ResourceBuilder<Category>>? configureCategories = null,
        Action<IServiceCollection>? configureServices = null,
        bool addCategoryResource = true
    ) =>
        StellarAdminTestHost.CreateAsync(
            resource =>
                resource.AllowCreate<LookupFieldsModel, LookupFieldsHandler>(create =>
                    create.Fields(configureFields)
                ),
            admin =>
            {
                if (addCategoryResource)
                {
                    admin.AddCategoryResource(configureCategories);
                }

                configureAdmin?.Invoke(admin);
            },
            services =>
            {
                services.AddSingleton<CategoryStore>().AddScoped<CategoryLookupSource>();
                configureServices?.Invoke(services);
            }
        );

    private static void UseCategories<TModel>(LookupSelectEditor<TModel> lookup)
    {
        lookup.UseSource<DescribedCategorySource>();
        lookup.EnableCreate();
    }

    // Items that don't report their type, as a custom integration's might not
    private sealed class UntypedItems : LookupItems
    {
        public override bool HasDescription => false;

        public override Type? MediaType => null;

        public override Task<IReadOnlyList<ChoiceItem>> FindAsync(
            IServiceProvider services,
            FieldEditorContext context,
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyList<ChoiceItem>>([]);

        public override Task<LookupResults> SearchAsync(
            IServiceProvider services,
            LookupQuery query,
            CancellationToken cancellationToken
        ) => Task.FromResult(new LookupResults([], false));
    }
}
