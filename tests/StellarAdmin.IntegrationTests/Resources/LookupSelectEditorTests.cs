using System.Net;
using AngleSharp.Html.Dom;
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

public class LookupSelectEditorTests
{
    [Test]
    public async Task SelectedValue_RendersSelectWithSelectedItemAndDescription()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new() { CategoryId = 2 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert.That(editor.Id).IsEqualTo("Entity_CategoryId-lookup");
        await Assert
            .That(editor.GetAttribute("results-url"))
            .IsEqualTo(
                "/stellaradmin/products/lookupselect?form=create&field=CategoryId&for=Entity_CategoryId-lookup"
            );
        await Assert.That(editor.HasAttribute("selection-url")).IsFalse();
        await Assert.That(editor.GetAttribute("min-search-length")).IsEqualTo("0");
        await Assert.That(editor.HasAttribute("multiple")).IsFalse();

        var select = editor.RequiredElement("ui-select[name='Entity.CategoryId']");
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("2");
        await Assert.That(select.GetAttribute("filter")).IsEqualTo("false");
        await Assert.That(select.HasAttribute("presentation")).IsFalse();
        await Assert
            .That(editor.RequiredElement("[data-slot='field-label']").TextContent.Trim())
            .IsEqualTo("Category Id");

        var item = select.RequiredElement("ui-select-item[value='2']");
        await Assert.That(item.GetAttribute("label")).IsEqualTo("Notebooks");
        await Assert
            .That(item.RequiredElement("ui-select-item-text").TextContent.Trim())
            .IsEqualTo("Notebooks");
        await Assert
            .That(item.RequiredElement(".sa-select-item-description").TextContent)
            .IsEqualTo("NTB");
        await Assert.That(editor.QuerySelector("[data-lookup-select='create']")).IsNull();
    }

    [Test]
    public async Task NoValue_RendersEmptySelectWithDefaultPlaceholders()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement(
            "admin-lookup-select ui-select[name='Entity.CategoryId']"
        );
        await Assert.That(select.HasAttribute("default-value")).IsFalse();
        await Assert.That(select.GetAttribute("placeholder")).IsEqualTo("Choose category Id");
        await Assert.That(select.QuerySelectorAll("ui-select-item")).IsEmpty();
        var search = select.RequiredElement("ui-select-input input");
        await Assert.That(search.GetAttribute("placeholder")).IsEqualTo("Search...");
        await Assert.That(search.GetAttribute("aria-label")).IsEqualTo("Search...");
    }

    [Test]
    public async Task PlaceholderAndSearchPlaceholder_OverrideDefaults()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.Placeholder = "Pick a category";
                        lookup.SearchPlaceholder = "Filter categories";
                        UseCategories(lookup);
                    }),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.CategoryId']");
        await Assert.That(select.GetAttribute("placeholder")).IsEqualTo("Pick a category");
        var search = select.RequiredElement("ui-select-input input");
        await Assert.That(search.GetAttribute("placeholder")).IsEqualTo("Filter categories");
        await Assert.That(search.GetAttribute("aria-label")).IsEqualTo("Filter categories");
    }

    [Test]
    public async Task ConfiguredLabels_ReplaceEditorText()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.MinimumSearchLength = 2;
                        lookup.EnableCreate();
                        UseCategories(lookup);
                    }),
            new(),
            admin =>
                admin
                    .AddCategoryResource()
                    .ConfigureResourceLabels(labels =>
                        labels.Lookup(lookup =>
                        {
                            lookup.ChooseLabel = context => $"Find a {context.FieldLabel}";
                            lookup.ClearLabel = context => $"Reset {context.FieldLabel}";
                            lookup.CreateLabel = context => $"Add {context.FieldLabel}";
                            lookup.SearchLabel = context => $"Lookup {context.FieldLabel}";
                            lookup.LoadMoreLabel = _ => "Show more";
                            lookup.ErrorTitle = _ => "Could not search";
                            lookup.ErrorDescription = _ => "Check connection.";
                            lookup.RetryLabel = _ => "Retry now";
                            lookup.MinimumSearchLengthMessage = context =>
                                $"Enter {context.MinimumSearchLength}+ chars";
                        })
                    )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        var select = editor.RequiredElement("ui-select[name='Entity.CategoryId']");
        await Assert.That(select.GetAttribute("placeholder")).IsEqualTo("Find a Category Id");
        await Assert
            .That(select.RequiredElement("ui-select-clear button").GetAttribute("aria-label"))
            .IsEqualTo("Reset Category Id");
        await Assert
            .That(select.RequiredElement("ui-select-input input").GetAttribute("placeholder"))
            .IsEqualTo("Lookup Category Id...");
        await Assert
            .That(editor.RequiredElement("[data-lookup-select='create']").TextContent.Trim())
            .IsEqualTo("Add Category Id");

        var moreTemplate = (IHtmlTemplateElement)
            editor.RequiredElement("template[data-lookup-select='more']");
        await Assert
            .That(
                moreTemplate
                    .Content.QuerySelector("[data-lookup-select='load-more']")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Show more");

        var errorTemplate = (IHtmlTemplateElement)
            editor.RequiredElement("template[data-lookup-select='error']");
        await Assert
            .That(
                errorTemplate
                    .Content.QuerySelector(".sa-lookup-select-empty-title")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Could not search");
        await Assert
            .That(
                errorTemplate
                    .Content.QuerySelector(".sa-lookup-select-empty-description")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Check connection.");
        await Assert
            .That(
                errorTemplate
                    .Content.QuerySelector("[data-lookup-select='retry']")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Retry now");

        var tooShortTemplate = (IHtmlTemplateElement)
            editor.RequiredElement("template[data-lookup-select='too-short']");
        await Assert
            .That(tooShortTemplate.Content.TextContent.Trim())
            .IsEqualTo("Enter 2+ chars");
    }

    [Test]
    public async Task Presentation_SetsPresentationAttributeOnSelect()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.Presentation = SelectPresentation.Sheet;
                        UseCategories(lookup);
                    }),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement("ui-select[name='Entity.CategoryId']")
                    .GetAttribute("presentation")
            )
            .IsEqualTo("sheet");
    }

    [Test]
    public async Task ClassNames_ApplyToSelectPartsAndItems()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.ClassNames.Root = "custom-root";
                        lookup.ClassNames.Trigger = "custom-trigger";
                        lookup.ClassNames.Popover = "custom-popover";
                        lookup.ClassNames.Item = "custom-item";
                        lookup.ClassNames.Media = "custom-media";
                        lookup.UseSource<ImageCategorySource>();
                    }),
            new() { CategoryId = 2 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert
            .That(editor.RequiredElement("[data-slot='field']").ClassList)
            .Contains("custom-root");
        await Assert
            .That(editor.RequiredElement("ui-select-trigger button").ClassList)
            .Contains("custom-trigger");
        await Assert
            .That(editor.RequiredElement("ui-select-content").ClassList)
            .Contains("custom-popover");
        await Assert
            .That(editor.RequiredElement("ui-select-item").ClassList)
            .Contains("custom-item");
        await Assert
            .That(editor.RequiredElement("img[data-media='image']").ClassList)
            .Contains("custom-media");
    }

    [Test]
    public async Task UseCode_ShowsCodeMediaAndValueIcon()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup => lookup.UseSource<CodedCategorySource>()),
            new() { CategoryId = 2 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.CategoryId']");
        await Assert.That(select.QuerySelector("ui-select-value-icon")).IsNotNull();
        var code = select.RequiredElement("ui-select-item-icon [data-media='code']");
        await Assert.That(code.TextContent.Trim()).IsEqualTo("NTB");
    }

    [Test]
    public async Task UseAvatar_ShowsImageOrInitials()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
            {
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup => lookup.UseSource<AvatarCategorySource>());
                fields
                    .Add(model => model.PrimaryCategoryId)
                    .UseLookupSelectEditor(lookup => lookup.UseSource<InitialsCategorySource>());
            },
            new() { CategoryId = 2, PrimaryCategoryId = 1 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement(
                        "ui-select[name='Entity.CategoryId'] [data-slot='avatar-image']"
                    )
                    .GetAttribute("src")
            )
            .IsEqualTo("/images/NTB.png");
        await Assert
            .That(
                document
                    .RequiredElement(
                        "ui-select[name='Entity.PrimaryCategoryId'] [data-slot='avatar-fallback'] [aria-hidden='true']"
                    )
                    .TextContent
            )
            .IsEqualTo("CA");
    }

    [Test]
    public async Task UseImageAndUseIcon_ShowMediaWithMediaClasses()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
            {
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.ClassNames.Media = "size-7";
                        lookup.UseSource<ImageCategorySource>();
                    });
                fields
                    .Add(model => model.PrimaryCategoryId)
                    .UseLookupSelectEditor(lookup => lookup.UseSource<IconCategorySource>());
            },
            new() { CategoryId = 2, PrimaryCategoryId = 1 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var image = document.RequiredElement(
            "ui-select[name='Entity.CategoryId'] img[data-media='image']"
        );
        await Assert.That(image.GetAttribute("src")).IsEqualTo("/images/NTB.png");
        await Assert.That(image.GetAttribute("data-placement")).IsEqualTo("inline");
        await Assert.That(image.ClassList.Contains("size-7")).IsTrue();
        var icon = document.RequiredElement(
            "ui-select[name='Entity.PrimaryCategoryId'] svg[data-media='icon']"
        );
        await Assert.That(icon.ClassList.Contains("sa-choice-media")).IsTrue();
    }

    [Test]
    public async Task ShowMediaFalse_HidesMediaInEditorAndResults()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.UseSource<CodedCategorySource>();
                        lookup.ShowMedia = false;
                    }),
            new() { CategoryId = 2 }
        );
        using var client = sut.CreateClient();

        // Act
        var page = await client.GetDocumentAsync("/stellaradmin/products/create");
        var results = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=create&field=CategoryId"
        );

        // Assert
        var select = page.RequiredElement("ui-select[name='Entity.CategoryId']");
        await Assert.That(select.QuerySelector("ui-select-value-icon")).IsNull();
        await Assert.That(select.QuerySelector("ui-select-item-icon")).IsNull();
        await Assert.That(results.QuerySelector("ui-select-item-icon")).IsNull();
    }

    [Test]
    public async Task ReadOnlySelected_RendersReadOnlySelectWithoutLookupControls()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields.Add(model => model.FixedCategoryId).UseLookupSelectEditor(UseCategories),
            new() { FixedCategoryId = 2 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert.That(editor.HasAttribute("results-url")).IsFalse();
        await Assert.That(editor.HasAttribute("selection-url")).IsFalse();
        await Assert.That(editor.QuerySelector("template")).IsNull();
        var select = editor.RequiredElement("ui-select[name='Entity.FixedCategoryId']");
        await Assert.That(select.HasAttribute("read-only")).IsTrue();
        await Assert.That(select.HasAttribute("disabled")).IsFalse();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("2");
        await Assert.That(select.QuerySelector("ui-select-input")).IsNull();
        await Assert.That(select.QuerySelector("ui-select-clear")).IsNull();
        await Assert
            .That(select.RequiredElement("ui-select-item-text").TextContent.Trim())
            .IsEqualTo("Notebooks");
    }

    [Test]
    public async Task ReadOnlyEmpty_RendersReadOnlyEmptySelect()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields.Add(model => model.FixedCategoryId).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var editor = document.RequiredElement("admin-lookup-select");
        await Assert.That(editor.HasAttribute("results-url")).IsFalse();
        var select = editor.RequiredElement("ui-select[name='Entity.FixedCategoryId']");
        await Assert.That(select.HasAttribute("read-only")).IsTrue();
        await Assert.That(select.QuerySelectorAll("ui-select-item")).IsEmpty();
        await Assert.That(select.QuerySelector("ui-select-input")).IsNull();
    }

    [Test]
    public async Task InvalidValue_MarksSelectInvalidAndShowsError()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields.Add(model => model.PrimaryCategoryId).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client);
        values["Entity.PrimaryCategoryId"] = "";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/create", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(
                document
                    .RequiredElement(
                        "ui-select[name='Entity.PrimaryCategoryId'] ui-select-trigger button"
                    )
                    .GetAttribute("aria-invalid")
            )
            .IsEqualTo("true");
        await Assert
            .That(
                document.RequiredElement("[data-valmsg-for='Entity.PrimaryCategoryId']").TextContent
            )
            .IsNotEmpty();
    }

    [Test]
    public async Task UnknownValue_DisplaysValue()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new() { CategoryId = 99 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document
                    .RequiredElement(
                        "ui-select[name='Entity.CategoryId'] ui-select-item ui-select-item-text"
                    )
                    .TextContent.Trim()
            )
            .IsEqualTo("99");
    }

    [Test]
    public async Task UnsetValue_HasNoSelectedItem()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields.Add(model => model.PrimaryCategoryId).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document.QuerySelectorAll(
                    "ui-select[name='Entity.PrimaryCategoryId'] ui-select-item"
                )
            )
            .IsEmpty();
    }

    [Test]
    public async Task WithoutItems_LogsProblem()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(),
            new()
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
                    log.Message.Contains(
                        "instead of LookupSelectEditor because LookupSelectEditor has no items"
                    )
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task OptionalField_ShowsClearButton()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new() { CategoryId = 2 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var clear = document.RequiredElement(
            "ui-select[name='Entity.CategoryId'] ui-select-clear button"
        );
        await Assert.That(clear.GetAttribute("type")).IsEqualTo("button");
        await Assert.That(clear.GetAttribute("aria-label")).IsEqualTo("Clear Category Id");
    }

    [Test]
    public async Task RequiredField_HasNoClearButton()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields.Add(model => model.PrimaryCategoryId).UseLookupSelectEditor(UseCategories),
            new() { PrimaryCategoryId = 1 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(document.QuerySelector("ui-select[name='Entity.PrimaryCategoryId'] ui-select-clear"))
            .IsNull();
    }

    [Test]
    public async Task AllowClear_OverridesNullability()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
            {
                fields
                    .Add(model => model.PrimaryCategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.AllowClear = true;
                        UseCategories(lookup);
                    });
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.AllowClear = false;
                        UseCategories(lookup);
                    });
            },
            new() { PrimaryCategoryId = 1, CategoryId = 2 }
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        await Assert
            .That(
                document.QuerySelector("ui-select[name='Entity.PrimaryCategoryId'] ui-select-clear")
            )
            .IsNotNull();
        await Assert
            .That(document.QuerySelector("ui-select[name='Entity.CategoryId'] ui-select-clear"))
            .IsNull();
    }

    [Test]
    public async Task LoadingTemplate_TakesTheShapeOfItemsWithCodeAndDescription()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup => lookup.UseSource<NamedCodedCategorySource>()),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var loading = (IHtmlTemplateElement)
            document.RequiredElement("template[data-lookup-select='loading']");
        await Assert
            .That(loading.Content.QuerySelectorAll(".sa-lookup-select-skeleton-row").Length)
            .IsEqualTo(4);
        await Assert
            .That(
                loading
                    .Content.QuerySelectorAll(
                        "[data-slot='skeleton'].sa-lookup-select-skeleton-media--code"
                    )
                    .Length
            )
            .IsEqualTo(4);
        await Assert
            .That(
                loading
                    .Content.QuerySelectorAll(
                        ".sa-lookup-select-skeleton-lines > [data-slot='skeleton']:nth-child(2)"
                    )
                    .Length
            )
            .IsEqualTo(4);
    }

    [Test]
    public async Task LoadingTemplate_ImageResults_TakesTheImageShape()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup => lookup.UseSource<ImageCategorySource>()),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/create");

        // Assert
        var loading = (IHtmlTemplateElement)
            document.RequiredElement("template[data-lookup-select='loading']");
        await Assert
            .That(
                loading
                    .Content.QuerySelectorAll(
                        "[data-slot='skeleton'].sa-lookup-select-skeleton-media--image-compact"
                    )
                    .Length
            )
            .IsEqualTo(4);
    }

    [Test]
    public async Task LookupSelect_ListsItemValuesTextAndDescriptions()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=create&field=CategoryId"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(response.Headers.GetValues("X-Lookup-State").Single())
            .IsEqualTo("items");
        await Assert.That(response.Headers.Contains("X-Lookup-Next-Url")).IsFalse();
        var options = document.QuerySelectorAll("ui-select-item");
        await Assert
            .That(options.Select(option => option.GetAttribute("value")!))
            .IsEquivalentTo(["1", "2"]);
        await Assert
            .That(document.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Cameras", "Notebooks"]);
        await Assert
            .That(document.TextContents(".sa-select-item-description"))
            .IsEquivalentTo(["CAM", "NTB"]);
        await Assert.That(document.QuerySelector("[data-lookup-select='message']")).IsNull();
    }

    [Test]
    public async Task LookupSelect_FiltersByTerm()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=create&field=CategoryId&term=%20note%20"
        );

        // Assert
        await Assert
            .That(document.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Notebooks"]);
    }

    [Test]
    public async Task LookupSelect_MorePages_ReturnsNextUrlHeaderAndLoadsNextPage()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.PageSize = 1;
                        UseCategories(lookup);
                    }),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        using var firstResponse = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=create&field=CategoryId"
        );
        var first = await firstResponse.ReadDocumentAsync();
        var nextUrl = firstResponse.Headers.GetValues("X-Lookup-Next-Url").Single();
        using var secondResponse = await client.GetAsync(nextUrl);
        var second = await secondResponse.ReadDocumentAsync();

        // Assert
        await Assert
            .That(first.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Cameras"]);
        await Assert
            .That(nextUrl)
            .IsEqualTo("/stellaradmin/products/lookupselect?form=create&field=CategoryId&skip=1");
        await Assert
            .That(second.TextContents("ui-select-item-text"))
            .IsEquivalentTo(["Notebooks"]);
        await Assert.That(secondResponse.Headers.Contains("X-Lookup-Next-Url")).IsFalse();
        await Assert.That(second.QuerySelector("[data-lookup-select='message']")).IsNull();
    }

    [Test]
    public async Task LookupSelect_NoMatches_ShowsNoResultsAndEmptyHeader()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=create&field=CategoryId&term=tents"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert
            .That(response.Headers.GetValues("X-Lookup-State").Single())
            .IsEqualTo("empty");
        await Assert.That(document.QuerySelector("ui-select-item")).IsNull();
        var message = document.RequiredElement("[data-lookup-select='message']");
        await Assert
            .That(message.RequiredElement(".sa-lookup-select-empty-title").TextContent)
            .IsEqualTo("No results found");
        await Assert
            .That(message.RequiredElement(".sa-lookup-select-empty-description").TextContent)
            .IsEqualTo("Nothing matches “tents”.");
    }

    [Test]
    public async Task LookupSelect_ConfiguredLabels_ReplaceNoResultsText()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields => fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories),
            new(),
            admin =>
                admin.ConfigureResourceLabels(labels =>
                    labels.Lookup(lookup =>
                        lookup.NoResultsDescription = context =>
                            $"No {context.FieldLabel} matches {context.Term}"
                    )
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products/lookupselect?form=create&field=CategoryId&term=tents"
        );

        // Assert
        await Assert
            .That(document.RequiredElement(".sa-lookup-select-empty-description").TextContent)
            .IsEqualTo("No Category Id matches tents");
    }

    [Test]
    public async Task LookupSelect_TermShorterThanMinimum_ReturnsTooShortStateAndMessage()
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
                fields
                    .Add(model => model.CategoryId)
                    .UseLookupSelectEditor(lookup =>
                    {
                        lookup.MinimumSearchLength = 2;
                        UseCategories(lookup);
                    }),
            new()
        );
        using var client = sut.CreateClient();

        // Act
        var page = await client.GetDocumentAsync("/stellaradmin/products/create");
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=create&field=CategoryId&term=n"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert
            .That(
                page.RequiredElement("admin-lookup-select").GetAttribute("min-search-length")
            )
            .IsEqualTo("2");
        await Assert
            .That(page.QuerySelector("template[data-lookup-select='too-short']"))
            .IsNotNull();
        await Assert
            .That(response.Headers.GetValues("X-Lookup-State").Single())
            .IsEqualTo("too-short");
        await Assert.That(document.QuerySelector("ui-select-item")).IsNull();
        await Assert
            .That(document.RequiredElement("[data-lookup-select='message']").TextContent.Trim())
            .IsEqualTo("Type at least 2 characters to search.");
    }

    [Test]
    [Arguments("form=create&field=PrimaryCategoryId")]
    [Arguments("form=edit&field=CategoryId")]
    [Arguments("form=index&field=CategoryId")]
    [Arguments("field=CategoryId")]
    [Arguments("form=create&field=CategoryId&skip=-1")]
    public async Task LookupSelect_UnknownLookupField_ReturnsNotFound(string query)
    {
        // Arrange
        await using var sut = await CreateLookupFieldsHost(
            fields =>
            {
                fields.Add(model => model.CategoryId).UseLookupSelectEditor(UseCategories);
                fields.Add(model => model.PrimaryCategoryId);
            },
            new()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            $"/stellaradmin/products/lookupselect?{query}"
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    private static void UseCategories<TModel>(LookupSelectEditor<TModel> lookup) =>
        lookup.UseSource<DescribedCategorySource>();

    private static Task<WebApplication> CreateLookupFieldsHost(
        Action<ResourceFieldsBuilder<LookupFieldsModel>> configureFields,
        LookupFieldsModel model,
        Action<StellarAdminBuilder>? configureAdmin = null
    ) =>
        StellarAdminTestHost.CreateAsync(
            resource =>
                resource.AllowCreate<LookupFieldsModel, LookupFieldsHandler>(create =>
                {
                    create.UseFactory(() => model);
                    create.Fields(configureFields);
                }),
            configureAdmin,
            services => services.AddSingleton<CategoryStore>().AddScoped<CategoryLookupSource>()
        );
}
