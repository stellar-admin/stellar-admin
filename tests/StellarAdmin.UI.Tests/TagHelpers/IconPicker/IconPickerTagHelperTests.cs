using System.ComponentModel.DataAnnotations;
using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.IconPicker;

public class IconPickerTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithChildIcons_RendersTriggerHiddenInputAndTemplate()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Name = "AmenityIcon";
        sut.Value = "coffee";

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            Icons(context, "wifi", "coffee", "wifi")
        );

        // Assert
        var picker = html.QuerySelector("ui-sa-icon-picker[data-slot=icon-picker]");
        await Assert.That(picker?.GetAttribute("data-layout")).IsEqualTo("picker");
        await Assert.That(picker?.GetAttribute("placeholder")).IsEqualTo("Choose an icon");
        await Assert.That(picker?.GetAttribute("default-value")).IsEqualTo("coffee");
        await Assert.That(picker?.HasAttribute("name")).IsFalse();
        var hidden = picker?.QuerySelector("input[type=hidden][data-slot=icon-picker-input]");
        await Assert.That(hidden?.GetAttribute("name")).IsEqualTo("AmenityIcon");
        await Assert.That(hidden?.GetAttribute("value")).IsEqualTo("coffee");
        var trigger = picker?.QuerySelector(
            "ui-sa-icon-picker-trigger > button[data-slot=icon-picker-trigger]"
        );
        var content = picker?.QuerySelector(
            "ui-sa-icon-picker-content[data-slot=icon-picker-content]"
        );
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("bottom");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("start");
        await Assert
            .That(
                trigger
                    ?.QuerySelector("ui-sa-icon-picker-value [data-slot=icon-picker-text]")
                    ?.TextContent
            )
            .IsEqualTo("coffee");
        await Assert.That(trigger?.QuerySelectorAll("svg").Length).IsEqualTo(2);
        var template =
            html.QuerySelector("template[data-slot=icon-picker-icons]") as IHtmlTemplateElement;
        var names = template
            ?.Content.QuerySelectorAll("svg")
            .Select(svg => svg.GetAttribute("data-icon-name"))
            .ToList();
        await Assert.That(names).IsEquivalentTo(["wifi", "coffee"]);
    }

    [Test]
    public async Task ProcessAsync_WithChildIcons_GivesEachIconItsKeywords()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        var template =
            html.QuerySelector("template[data-slot=icon-picker-icons]") as IHtmlTemplateElement;
        await Assert
            .That(template?.Content.QuerySelector("svg")?.GetAttribute("data-icon-keywords"))
            .IsEqualTo("connection,signal,wireless");
    }

    [Test]
    public async Task ProcessAsync_KeywordsWithCommasOrBlanks_ReplacesCommasAndSkipsBlanks()
    {
        // Arrange
        using var context = new RenderingContext();
        var iconOptions = new IconOptions();
        iconOptions.AddIcon("pool", CreateIcon(["swimming, pool", " ", "1,000"]));
        iconOptions.AddIcon("cabin", CreateIcon([]));
        var sut = new IconPickerTagHelper(context.Generator, Options.Create(iconOptions))
        {
            ViewContext = context.ViewContext,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new IconTagHelper(Options.Create(iconOptions)) { Name = "pool" },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new IconTagHelper(Options.Create(iconOptions)) { Name = "cabin" },
                    parent
                )
        );

        // Assert
        var template =
            html.QuerySelector("template[data-slot=icon-picker-icons]") as IHtmlTemplateElement;
        var icons = template?.Content.QuerySelectorAll("svg");
        await Assert
            .That(icons?[0].GetAttribute("data-icon-keywords"))
            .IsEqualTo("swimming  pool,1 000");
        await Assert.That(icons?[1].HasAttribute("data-icon-keywords")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_Inline_RendersNoKeywords()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Layout = IconPickerLayout.Inline;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        await Assert.That(html.QuerySelector("[data-icon-keywords]")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithoutValue_ShowsPlaceholderWithoutIcon()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Placeholder = "Pick an amenity icon";

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        var trigger = html.QuerySelector("[data-slot=icon-picker-trigger]");
        var text = trigger?.QuerySelector("[data-slot=icon-picker-text]");
        await Assert.That(text?.TextContent).IsEqualTo("Pick an amenity icon");
        await Assert.That(text?.HasAttribute("data-placeholder")).IsTrue();
        await Assert.That(trigger?.QuerySelectorAll("svg").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.GetAttribute("placeholder"))
            .IsEqualTo("Pick an amenity icon");
    }

    [Test]
    public async Task ProcessAsync_ValueIsNotRegistered_ShowsMissingBoxAndKeepsValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Value = "hot-tub";

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        var trigger = html.QuerySelector("[data-slot=icon-picker-trigger]");
        await Assert
            .That(trigger?.QuerySelector("[data-slot=icon-picker-missing].sa-icon-missing"))
            .IsNotNull();
        await Assert
            .That(trigger?.QuerySelector("[data-slot=icon-picker-text]")?.TextContent)
            .IsEqualTo("hot-tub");
        await Assert
            .That(html.QuerySelector("[data-slot=icon-picker-input]")?.GetAttribute("value"))
            .IsEqualTo("hot-tub");
    }

    [Test]
    public async Task ProcessAsync_WithIconsUrl_SetsUrlAndRendersNoTemplate()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.IconsUrl = "/admin/icons?v=3f2a";

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.GetAttribute("icons-url"))
            .IsEqualTo("/admin/icons?v=3f2a");
        await Assert.That(html.QuerySelector("template")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithChildIconsAndIconsUrl_Throws()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.IconsUrl = "/admin/icons";

        // Act
        var act = async () => await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_WithoutChildIconsOrIconsUrl_Throws()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);

        // Act
        var act = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_InlineWithIconsUrl_Throws()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Layout = IconPickerLayout.Inline;
        sut.IconsUrl = "/admin/icons";

        // Act
        var act = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_ChildIconWithoutName_Throws()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);

        // Act
        var act = async () =>
            await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi", null));

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_BoundToRequiredProperty_LabelTargetsTriggerWithoutClear()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.For = new ModelExpression(
            "Icon",
            context
                .Metadata.GetModelExplorerForType(typeof(Amenity), new Amenity { Icon = "wifi" })
                .GetExplorerForProperty(nameof(Amenity.Icon))
        );

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        var trigger = html.QuerySelector("[data-slot=icon-picker-trigger]");
        await Assert.That(trigger?.Id).IsEqualTo("Icon");
        await Assert
            .That(html.QuerySelector("label[data-slot=field-label]")?.GetAttribute("for"))
            .IsEqualTo("Icon");
        await Assert
            .That(html.QuerySelector("[data-slot=icon-picker-input]")?.GetAttribute("value"))
            .IsEqualTo("wifi");
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("required"))
            .IsTrue();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("data-required"))
            .IsTrue();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker-clear, [data-action=clear]"))
            .IsNull();
    }

    [Test]
    public async Task ProcessAsync_Optional_RendersClearButton()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        await Assert
            .That(
                html.QuerySelector(
                    "[data-slot=icon-picker-status] ui-sa-icon-picker-clear > [data-action=clear]"
                )
            )
            .IsNotNull();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("required"))
            .IsFalse();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("data-required"))
            .IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithLabel_MovesIdToTrigger()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Label = "Amenity icon";

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        var trigger = html.QuerySelector("[data-slot=icon-picker-trigger]");
        await Assert.That(trigger?.Id).IsNotNull();
        await Assert
            .That(html.QuerySelector("label[data-slot=field-label]")?.GetAttribute("for"))
            .IsEqualTo(trigger?.Id);
        await Assert.That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("id")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_Disabled_DisablesTriggerAndValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Value = "wifi";
        sut.Disabled = true;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("disabled"))
            .IsTrue();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("data-disabled"))
            .IsTrue();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker-trigger")?.HasAttribute("disabled"))
            .IsTrue();
        await Assert
            .That(html.QuerySelector("[data-slot=icon-picker-trigger]")?.HasAttribute("disabled"))
            .IsTrue();
        await Assert
            .That(html.QuerySelector("[data-slot=icon-picker-input]")?.HasAttribute("disabled"))
            .IsTrue();
    }

    [Test]
    public async Task ProcessAsync_Inline_RendersToggleGroupOfRadios()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Name = "TripStyleIcon";
        sut.Value = "tent";
        sut.Layout = IconPickerLayout.Inline;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            Icons(context, "sailboat", "tent")
        );

        // Assert
        var group = html.QuerySelector(
            "ui-sa-icon-picker[layout=inline][data-layout=inline] > [data-slot=toggle-group]"
        );
        await Assert.That(group?.GetAttribute("data-variant")).IsEqualTo("outline");
        var items = group?.QuerySelectorAll("label[data-slot=toggle-group-item]");
        await Assert.That(items?.Length).IsEqualTo(2);
        await Assert.That(items?[1].GetAttribute("title")).IsEqualTo("tent");
        var radio = items?[1].QuerySelector("input[type=radio]");
        await Assert.That(radio?.GetAttribute("name")).IsEqualTo("TripStyleIcon");
        await Assert.That(radio?.GetAttribute("value")).IsEqualTo("tent");
        await Assert.That(radio?.GetAttribute("aria-label")).IsEqualTo("tent");
        await Assert.That(radio?.HasAttribute("checked")).IsTrue();
        await Assert.That(items?[1].QuerySelector("svg")).IsNotNull();
        var fallback = html.QuerySelector("input[type=hidden][data-slot=icon-picker-input]");
        await Assert.That(fallback?.GetAttribute("name")).IsEqualTo("TripStyleIcon");
        await Assert.That(fallback?.HasAttribute("disabled")).IsTrue();
        await Assert.That(html.QuerySelector("ui-sa-icon-picker-content")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_InlineValueIsNotATile_PostsStoredValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Name = "TripStyleIcon";
        sut.Value = "hot-tub";
        sut.Layout = IconPickerLayout.Inline;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            Icons(context, "sailboat", "tent")
        );

        // Assert
        await Assert.That(html.QuerySelector("input[type=radio][checked]")).IsNull();
        var fallback = html.QuerySelector("input[type=hidden][data-slot=icon-picker-input]");
        await Assert.That(fallback?.GetAttribute("value")).IsEqualTo("hot-tub");
        await Assert.That(fallback?.HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithClassNames_AddsClassesToParts()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.ClassNames = new IconPickerClassNames
        {
            Control = "max-w-sm",
            Trigger = "font-mono",
            Popover = "w-96",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.ClassName)
            .IsEqualTo("sa-icon-picker max-w-sm existing-class");
        await Assert
            .That(
                html.QuerySelector("[data-slot=icon-picker-trigger]")
                    ?.ClassList.Contains("font-mono")
            )
            .IsTrue();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker-content")?.ClassList.Contains("w-96"))
            .IsTrue();
    }

    [Test]
    public async Task ProcessAsync_InlineWithItemClassNames_AddsClassToTiles()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Layout = IconPickerLayout.Inline;
        sut.ClassNames = new IconPickerClassNames { Item = "size-12" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        await Assert
            .That(
                html.QuerySelector("[data-slot=toggle-group-item]")?.ClassList.Contains("size-12")
            )
            .IsTrue();
    }

    [Test]
    public async Task ProcessAsync_ReadOnly_RendersTriggerWithoutPopoverOrChevron()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Name = "Icon";
        sut.Value = "wifi";
        sut.ReadOnly = true;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi"));

        // Assert
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("read-only"))
            .IsTrue();
        await Assert
            .That(html.QuerySelector("ui-sa-icon-picker")?.HasAttribute("data-readonly"))
            .IsTrue();
        var trigger = html.QuerySelector("[data-slot=icon-picker-trigger]");
        await Assert.That(trigger?.HasAttribute("disabled")).IsFalse();
        await Assert
            .That(
                html.QuerySelector(
                    "ui-sa-icon-picker-trigger, ui-sa-icon-picker-content, .sa-icon-picker-chevron, template"
                )
            )
            .IsNull();
        var value = html.QuerySelector("[data-slot=icon-picker-input]");
        await Assert.That(value?.GetAttribute("value")).IsEqualTo("wifi");
        await Assert.That(value?.HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_InlineReadOnly_MarksTilesReadonly()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateSut(context);
        sut.Name = "Icon";
        sut.Value = "wifi";
        sut.Layout = IconPickerLayout.Inline;
        sut.ReadOnly = true;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut, Icons(context, "wifi", "plane"));

        // Assert
        await Assert
            .That(
                html.QuerySelectorAll("input[type=radio][readonly][onclick='return false']").Length
            )
            .IsEqualTo(2);
        await Assert
            .That(html.QuerySelector("input[type=radio]:checked")?.GetAttribute("value"))
            .IsEqualTo("wifi");
    }

    private static IconDefinition CreateIcon(IReadOnlyList<string> keywords) =>
        new(
            new Dictionary<string, string> { ["viewBox"] = "0 0 24 24" },
            [new SvgShape("path", new Dictionary<string, string> { ["d"] = "M2 12h20" })],
            keywords
        );

    private static IconPickerTagHelper CreateSut(RenderingContext context) =>
        new(context.Generator, context.Icons) { ViewContext = context.ViewContext };

    private static Func<TagHelperContext, Task<string>> Icons(
        RenderingContext context,
        params string?[] names
    ) =>
        async parent =>
        {
            var html = string.Empty;
            foreach (var name in names)
            {
                html += await TagHelperRenderer.RenderChildAsync(
                    new IconTagHelper(context.Icons) { Name = name },
                    parent
                );
            }

            return html;
        };

    private sealed class Amenity
    {
        [Required]
        public string? Icon { get; set; }
    }
}
