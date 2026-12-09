using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Select;

public sealed class SelectTagHelperTests
{
    private enum CabinClass
    {
        Economy,
        PremiumEconomy,
        Business,
        First,
    }

    private sealed class BookingModel
    {
        public CabinClass Cabin { get; set; } = CabinClass.PremiumEconomy;

        public List<string> Tags { get; set; } = ["en", "ja"];
    }

    [Test]
    public async Task ProcessAsync_ShorthandWithItemsAndGroups_RendersUiSelectAndModuleScript()
    {
        // Arrange
        using var context = new RenderingContext();
        var groupA = new SelectListGroup { Name = "Short haul" };
        var groupB = new SelectListGroup { Name = "Long haul", Disabled = true };
        List<SelectListItem> items =
        [
            new("Economy", "economy") { Group = groupA },
            new("Business", "business", selected: true) { Group = groupA },
            new("First", "first") { Group = groupB },
        ];
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "cabin",
            Placeholder = "Choose cabin",
            Items = items,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select[data-slot=select]");
        await Assert.That(root).IsNotNull();
        await Assert.That(root?.GetAttribute("name")).IsEqualTo("cabin");
        await Assert.That(root?.GetAttribute("placeholder")).IsEqualTo("Choose cabin");
        await Assert.That(root?.GetAttribute("default-value")).IsEqualTo("business");
        await Assert
            .That(html.QuerySelector("ui-select-trigger > button.sa-select-trigger"))
            .IsNotNull();
        await Assert.That(html.QuerySelector("ui-select-value.sa-select-value")).IsNotNull();

        var groups = html.QuerySelectorAll("ui-select-group");
        await Assert.That(groups.Length).IsEqualTo(2);
        await Assert
            .That(groups[0].QuerySelector("ui-select-group-label")?.TextContent)
            .IsEqualTo("Short haul");
        await Assert
            .That(groups[1].QuerySelector("ui-select-item[value=first]")?.HasAttribute("disabled"))
            .IsTrue();
        await Assert
            .That(
                html.QuerySelector("ui-select-item[value=business]")?.HasAttribute("data-selected")
            )
            .IsTrue();

        var scripts = html.QuerySelectorAll("script[type=module]");
        await Assert.That(scripts.Length).IsEqualTo(1);
        await Assert.That(scripts[0].GetAttribute("src")).Contains("select.js");
    }

    [Test]
    public async Task ProcessAsync_ModelBoundEnumWithIntegerItemValues_MatchesAndSetsDefaultValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new BookingModel { Cabin = CabinClass.Business };
        List<SelectListItem> items =
        [
            new("Economy", "0"),
            new("Premium Economy", "1"),
            new("Business", "2"),
            new("First", "3"),
        ];
        var containerExplorer = context.Metadata.GetModelExplorerForType(
            typeof(BookingModel),
            model
        );
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                nameof(BookingModel.Cabin),
                containerExplorer.GetExplorerForProperty(nameof(BookingModel.Cabin))
            ),
            Items = items,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select");
        await Assert.That(root?.GetAttribute("name")).IsEqualTo("Cabin");
        await Assert.That(root?.GetAttribute("default-value")).IsEqualTo("2");
        await Assert
            .That(html.QuerySelector("ui-select-item[value='2']")?.HasAttribute("data-selected"))
            .IsTrue();

        var label = html.QuerySelector("label[data-slot=field-label]");
        var trigger = html.QuerySelector("button[data-slot=select-trigger]");
        await Assert.That(trigger?.Id).IsNotNull();
        await Assert.That(label?.GetAttribute("for")).IsEqualTo(trigger?.Id);
    }

    [Test]
    public async Task ProcessAsync_ModelBoundCollection_EnablesMultipleAndEmitsPresenceMarker()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new BookingModel { Tags = ["en", "ja"] };
        List<SelectListItem> items =
        [
            new("English", "en"),
            new("French", "fr"),
            new("Japanese", "ja"),
        ];
        var containerExplorer = context.Metadata.GetModelExplorerForType(
            typeof(BookingModel),
            model
        );
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                nameof(BookingModel.Tags),
                containerExplorer.GetExplorerForProperty(nameof(BookingModel.Tags))
            ),
            Items = items,
            FormName = "booking-form",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select");
        await Assert.That(root?.HasAttribute("multiple")).IsTrue();
        await Assert.That(root?.GetAttribute("default-value")).IsEqualTo("en, ja");
        await Assert.That(root?.GetAttribute("form")).IsEqualTo("booking-form");

        var marker = html.QuerySelector("input[type=hidden][name='__sa_collection.Tags']");
        await Assert.That(marker).IsNotNull();
        await Assert.That(marker?.GetAttribute("value")).IsEqualTo("true");
        await Assert.That(marker?.GetAttribute("form")).IsEqualTo("booking-form");
    }

    [Test]
    public async Task ProcessAsync_ShorthandClearableAndStates_EmitsExpectedAttributes()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Items = [new("Viewer", "viewer"), new("Editor", "editor")],
            Value = "editor",
            Clearable = true,
            ClearLabel = "Clear role",
            Size = SelectSize.Small,
            ReadOnly = true,
            Presentation = SelectPresentation.Sheet,
            Modal = SelectModal.Modal,
            Filter = SelectFilter.StartsWith,
            Status = SelectStatus.Loading,
            Loop = false,
            VirtualFocus = true,
            Dismissible = false,
            Open = true,
            AutoComplete = "organization-title",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select");
        await Assert.That(root?.HasAttribute("read-only")).IsTrue();
        await Assert.That(root?.HasAttribute("data-readonly")).IsTrue();
        await Assert.That(root?.GetAttribute("presentation")).IsEqualTo("sheet");
        await Assert.That(root?.GetAttribute("modal")).IsEqualTo("true");
        await Assert.That(root?.GetAttribute("filter")).IsEqualTo("startsWith");
        await Assert.That(root?.GetAttribute("status")).IsEqualTo("loading");
        await Assert.That(root?.GetAttribute("loop")).IsEqualTo("false");
        await Assert.That(root?.HasAttribute("virtual-focus")).IsTrue();
        await Assert.That(root?.GetAttribute("dismissible")).IsEqualTo("false");
        await Assert.That(root?.HasAttribute("default-open")).IsTrue();
        await Assert.That(root?.GetAttribute("auto-complete")).IsEqualTo("organization-title");

        var trigger = html.QuerySelector("button[data-slot=select-trigger]");
        await Assert.That(trigger?.GetAttribute("data-size")).IsEqualTo("sm");
        await Assert.That(trigger?.HasAttribute("data-readonly")).IsTrue();
        await Assert.That(trigger?.GetAttribute("aria-readonly")).IsEqualTo("true");

        var clear = html.QuerySelector("ui-select-clear > button.sa-select-clear");
        await Assert.That(clear).IsNotNull();
        await Assert.That(clear?.GetAttribute("aria-label")).IsEqualTo("Clear role");
        await Assert.That(clear?.GetAttribute("data-size")).IsEqualTo("sm");
        await Assert.That(clear?.ClassList.Contains("sa-button-variant-ghost")).IsTrue();
        await Assert.That(clear?.ClassList.Contains("sa-button-size-icon-xs")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_ComposedSubParts_RendersFullHierarchyAndClassNames()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "country",
            Value = "jp",
            ClassNames = new SelectClassNames
            {
                Control = "custom-root",
                Trigger = "custom-trigger",
                Popover = "custom-popover",
                Item = "custom-item",
            },
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async selectContext =>
            {
                var trigger = await TagHelperRenderer.RenderChildAsync(
                    new SelectTriggerTagHelper(context.Icons),
                    selectContext,
                    async triggerContext =>
                    {
                        var icon = await TagHelperRenderer.RenderChildAsync(
                            new SelectValueIconTagHelper(),
                            triggerContext
                        );
                        var value = await TagHelperRenderer.RenderChildAsync(
                            new SelectValueTagHelper { Placeholder = "Pick one", MaxLabels = 2 },
                            triggerContext
                        );
                        return icon + value;
                    }
                );
                var clear = await TagHelperRenderer.RenderChildAsync(
                    new SelectClearTagHelper(context.Icons) { KeepMounted = true },
                    selectContext
                );
                var content = await TagHelperRenderer.RenderChildAsync(
                    new SelectContentTagHelper
                    {
                        Side = SelectSide.Top,
                        Align = SelectAlign.End,
                        SideOffset = 8,
                        AlignItemWithTrigger = true,
                        KeepMounted = true,
                    },
                    selectContext,
                    async contentContext =>
                    {
                        var input = await TagHelperRenderer.RenderChildAsync(
                            new SelectInputTagHelper(context.Icons),
                            contentContext
                        );
                        var empty = await TagHelperRenderer.RenderChildAsync(
                            new SelectEmptyTagHelper(),
                            contentContext,
                            _ => Task.FromResult("No results")
                        );
                        var list = await TagHelperRenderer.RenderChildAsync(
                            new SelectListTagHelper(),
                            contentContext,
                            async listContext =>
                            {
                                var selectAll = await TagHelperRenderer.RenderChildAsync(
                                    new SelectSelectAllTagHelper(context.Icons),
                                    listContext
                                );
                                var separator = await TagHelperRenderer.RenderChildAsync(
                                    new SelectSeparatorTagHelper(),
                                    listContext
                                );
                                var group = await TagHelperRenderer.RenderChildAsync(
                                    new SelectGroupTagHelper { Title = "Asia" },
                                    listContext,
                                    async groupContext =>
                                        await TagHelperRenderer.RenderChildAsync(
                                            new SelectItemTagHelper(context.Icons)
                                            {
                                                Value = "jp",
                                                Label = "Japan",
                                                Index = 0,
                                            },
                                            groupContext,
                                            async itemContext =>
                                            {
                                                var itemIcon =
                                                    await TagHelperRenderer.RenderChildAsync(
                                                        new SelectItemIconTagHelper
                                                        {
                                                            Mirror = true,
                                                        },
                                                        itemContext,
                                                        _ => Task.FromResult("<span>flag</span>")
                                                    );
                                                var itemText =
                                                    await TagHelperRenderer.RenderChildAsync(
                                                        new SelectItemTextTagHelper(),
                                                        itemContext,
                                                        _ => Task.FromResult("Japan")
                                                    );
                                                return itemIcon + itemText;
                                            }
                                        )
                                );
                                return selectAll + separator + group;
                            }
                        );
                        var status = await TagHelperRenderer.RenderChildAsync(
                            new SelectStatusTagHelper(),
                            contentContext,
                            _ => Task.FromResult("1 shown")
                        );
                        var arrow = await TagHelperRenderer.RenderChildAsync(
                            new SelectArrowTagHelper(),
                            contentContext
                        );
                        return input + empty + list + status + arrow;
                    }
                );
                return trigger + clear + content;
            }
        );

        // Assert
        await Assert.That(html.QuerySelector("ui-select.sa-select.custom-root")).IsNotNull();
        await Assert
            .That(html.QuerySelector("ui-select")?.GetAttribute("default-value"))
            .IsEqualTo("jp");
        await Assert
            .That(html.QuerySelector("button.sa-select-trigger.custom-trigger"))
            .IsNotNull();
        await Assert
            .That(html.QuerySelector("ui-select-value-icon.sa-select-value-icon"))
            .IsNotNull();
        var valueEl = html.QuerySelector("ui-select-value.sa-select-value");
        await Assert.That(valueEl?.GetAttribute("placeholder")).IsEqualTo("Pick one");
        await Assert.That(valueEl?.GetAttribute("max-labels")).IsEqualTo("2");
        await Assert
            .That(html.QuerySelector("ui-select-clear")?.HasAttribute("keep-mounted"))
            .IsTrue();
        var clearButton = html.QuerySelector("ui-select-clear > button.sa-select-clear");
        await Assert.That(clearButton?.GetAttribute("data-size")).IsEqualTo("default");
        await Assert.That(clearButton?.ClassList.Contains("sa-button-variant-ghost")).IsTrue();
        await Assert.That(clearButton?.ClassList.Contains("sa-button-size-icon-xs")).IsTrue();

        var contentEl = html.QuerySelector("ui-select-content.sa-select-content.custom-popover");
        await Assert.That(contentEl).IsNotNull();
        await Assert.That(contentEl?.GetAttribute("side")).IsEqualTo("top");
        await Assert.That(contentEl?.GetAttribute("align")).IsEqualTo("end");
        await Assert.That(contentEl?.GetAttribute("side-offset")).IsEqualTo("8");
        await Assert.That(contentEl?.HasAttribute("align-item-with-trigger")).IsTrue();
        await Assert.That(contentEl?.HasAttribute("keep-mounted")).IsTrue();

        await Assert
            .That(html.QuerySelector("ui-select-input > input.sa-select-input"))
            .IsNotNull();
        await Assert
            .That(html.QuerySelector("ui-select-empty")?.TextContent)
            .IsEqualTo("No results");
        await Assert.That(html.QuerySelector("ui-select-list.sa-select-list")).IsNotNull();
        await Assert.That(html.QuerySelector("ui-select-select-all")).IsNotNull();
        await Assert.That(html.QuerySelector("ui-select-separator")).IsNotNull();
        await Assert
            .That(html.QuerySelector("ui-select-group-label")?.TextContent)
            .IsEqualTo("Asia");

        var itemEl = html.QuerySelector("ui-select-item.sa-select-item.custom-item");
        await Assert.That(itemEl?.GetAttribute("value")).IsEqualTo("jp");
        await Assert.That(itemEl?.GetAttribute("label")).IsEqualTo("Japan");
        await Assert.That(itemEl?.GetAttribute("index")).IsEqualTo("0");
        await Assert.That(itemEl?.HasAttribute("data-selected")).IsTrue();
        await Assert
            .That(itemEl?.QuerySelector("ui-select-item-icon")?.HasAttribute("mirror"))
            .IsTrue();
        await Assert
            .That(itemEl?.QuerySelector("ui-select-item-text")?.TextContent)
            .IsEqualTo("Japan");
        await Assert
            .That(itemEl?.QuerySelector("ui-select-item-indicator")?.HasAttribute("data-selected"))
            .IsTrue();
        await Assert.That(html.QuerySelector("ui-select-status")?.TextContent).IsEqualTo("1 shown");
        await Assert.That(html.QuerySelector("ui-select-arrow.sa-select-arrow")).IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_SingleSelectWithName_EmitsEmptySubmissionMarker()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new BookingModel { Cabin = CabinClass.Business };
        var containerExplorer = context.Metadata.GetModelExplorerForType(
            typeof(BookingModel),
            model
        );
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                nameof(BookingModel.Cabin),
                containerExplorer.GetExplorerForProperty(nameof(BookingModel.Cabin))
            ),
            Items = [new("Economy", "Economy"), new("Business", "Business")],
            FormName = "booking-form",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var marker = html.QuerySelector("input[type=hidden][name='__sa_select.Cabin']");
        await Assert.That(marker).IsNotNull();
        await Assert.That(marker?.GetAttribute("value")).IsEqualTo("true");
        await Assert.That(marker?.GetAttribute("form")).IsEqualTo("booking-form");
        await Assert.That(marker?.HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_DisabledSingleSelect_DisablesEmptySubmissionMarker()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "cabin",
            Disabled = true,
            Items = [new("Economy", "economy")],
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var marker = html.QuerySelector("input[type=hidden][name='__sa_select.cabin']");
        await Assert.That(marker).IsNotNull();
        await Assert.That(marker?.HasAttribute("disabled")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_ModelStateClearedToEmptyString_OmitsDefaultValueAndSelection()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new BookingModel { Cabin = CabinClass.Business };
        context.ViewContext.ViewData.ModelState.SetModelValue(nameof(BookingModel.Cabin), "", "");
        var containerExplorer = context.Metadata.GetModelExplorerForType(
            typeof(BookingModel),
            model
        );
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                nameof(BookingModel.Cabin),
                containerExplorer.GetExplorerForProperty(nameof(BookingModel.Cabin))
            ),
            Items = [new("Economy", "Economy"), new("Business", "Business")],
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select");
        await Assert.That(root?.HasAttribute("default-value")).IsFalse();
        await Assert.That(html.QuerySelector("ui-select-item[data-selected]")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_ModelBoundUnmatchedDefaultInteger_OmitsDefaultValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new ForeignKeyModel { TravellerId = 0 };
        var containerExplorer = context.Metadata.GetModelExplorerForType(
            typeof(ForeignKeyModel),
            model
        );
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                nameof(ForeignKeyModel.TravellerId),
                containerExplorer.GetExplorerForProperty(nameof(ForeignKeyModel.TravellerId))
            ),
            Placeholder = "Choose traveller",
            Items = [new("Alice", "1"), new("Bob", "2")],
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select");
        await Assert.That(root?.HasAttribute("default-value")).IsFalse();
        await Assert.That(html.QuerySelector("ui-select-item[data-selected]")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_ModelBoundRequiredProperty_DoesNotEmitRequiredUnlessExplicitlySet()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new RequiredSelectionModel();
        var containerExplorer = context.Metadata.GetModelExplorerForType(
            typeof(RequiredSelectionModel),
            model
        );
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                nameof(RequiredSelectionModel.Country),
                containerExplorer.GetExplorerForProperty(nameof(RequiredSelectionModel.Country))
            ),
            Items = [new("South Africa", "za"), new("Netherlands", "nl")],
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select");
        var trigger = html.QuerySelector("button[data-slot=select-trigger]");
        await Assert.That(root?.HasAttribute("required")).IsFalse();
        await Assert.That(root?.HasAttribute("data-required")).IsFalse();
        await Assert.That(trigger?.HasAttribute("data-required")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenRequiredIsTrue_EmitsRequiredAndDataRequired()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Name = "country",
            Required = true,
            Items = [new("South Africa", "za"), new("Netherlands", "nl")],
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-select");
        var trigger = html.QuerySelector("button[data-slot=select-trigger]");
        await Assert.That(root?.HasAttribute("required")).IsTrue();
        await Assert.That(root?.HasAttribute("data-required")).IsTrue();
        await Assert.That(trigger?.HasAttribute("data-required")).IsTrue();
    }

    private sealed class ForeignKeyModel
    {
        public int TravellerId { get; set; }
    }

    private sealed class RequiredSelectionModel
    {
        [Required]
        public string Country { get; set; } = "";
    }
}
