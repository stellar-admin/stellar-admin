using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.SegmentedControl;

public class SegmentedControlTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenClassNamesAreConfigured_AppliesClassesToExpectedElements()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "cabin",
            Label = "Cabin",
            ClassNames = new SegmentedControlClassNames
            {
                Control = "segmented-control",
                Indicator = "segmented-indicator",
                Item = "segmented-item",
                Label = "segmented-label",
                Root = "segmented-root",
            },
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "economy",
                    },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "business",
                    },
                    parent
                )
        );

        // Assert
        await Assert
            .That(
                html.QuerySelectorAll(
                    "ui-segmented-control[data-slot=segmented-control].segmented-control"
                ).Length
            )
            .IsEqualTo(1);
        await Assert
            .That(
                html.QuerySelectorAll(
                    "ui-segmented-control-indicator[data-slot=segmented-control-indicator].segmented-indicator"
                ).Length
            )
            .IsEqualTo(1);
        await Assert
            .That(
                html.QuerySelectorAll(
                    "ui-segmented-control-item[data-slot=segmented-control-item].segmented-item"
                ).Length
            )
            .IsEqualTo(2);
        await Assert
            .That(html.QuerySelectorAll("[data-slot=field-label].segmented-label").Length)
            .IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("[data-slot=field].segmented-root").Length)
            .IsEqualTo(1);
    }

    [Test]
    public async Task ProcessAsync_ReadOnly_SetsReadOnlyWithoutInlineHandlers()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "cabin",
            Value = "economy",
            ReadOnly = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "economy",
                    },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "business",
                    },
                    parent
                )
        );

        // Assert
        var control = html.QuerySelector("ui-segmented-control");
        await Assert.That(control?.HasAttribute("read-only")).IsTrue();
        await Assert.That(control?.HasAttribute("data-readonly")).IsTrue();
        await Assert.That(control?.GetAttribute("aria-readonly")).IsEqualTo("true");
        await Assert.That(control?.GetAttribute("default-value")).IsEqualTo("economy");
        await Assert.That(html.QuerySelectorAll("[onclick]").Length).IsEqualTo(0);
        await Assert
            .That(html.QuerySelectorAll("ui-segmented-control-item[data-readonly]").Length)
            .IsEqualTo(2);
        await Assert
            .That(
                html.QuerySelector("ui-segmented-control-item[data-checked]")?.GetAttribute("value")
            )
            .IsEqualTo("economy");
    }

    [Test]
    public async Task ProcessAsync_DisabledAndReadOnly_PrefersDisabled()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "cabin",
            Value = "economy",
            Disabled = true,
            ReadOnly = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "economy",
                    },
                    parent
                )
        );

        // Assert
        var control = html.QuerySelector("ui-segmented-control");
        await Assert.That(control?.HasAttribute("disabled")).IsTrue();
        await Assert.That(control?.HasAttribute("data-disabled")).IsTrue();
        await Assert.That(control?.HasAttribute("read-only")).IsFalse();
        await Assert.That(control?.HasAttribute("aria-readonly")).IsFalse();
        await Assert
            .That(html.QuerySelector("ui-segmented-control-item")?.HasAttribute("data-disabled"))
            .IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WithoutNameOrFor_RendersClientOnlyControl()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Value = "list",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "list",
                    },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "map",
                    },
                    parent
                ),
            [new TagHelperAttribute("aria-label", "View")]
        );

        // Assert
        var control = html.QuerySelector("ui-segmented-control");
        await Assert.That(control).IsNotNull();
        await Assert.That(control?.HasAttribute("name")).IsFalse();
        await Assert.That(control?.GetAttribute("default-value")).IsEqualTo("list");
        await Assert.That(control?.GetAttribute("aria-label")).IsEqualTo("View");
    }

    [Test]
    public async Task ProcessAsync_VerticalWithLoopFalseAndForm_EmitsAttributes()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "alignment",
            Orientation = SegmentedControlOrientation.Vertical,
            Loop = false,
            FormName = "settings-form",
            Required = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "top",
                    },
                    parent
                )
        );

        // Assert
        var control = html.QuerySelector("ui-segmented-control");
        var indicator = html.QuerySelector("ui-segmented-control-indicator");
        await Assert.That(control?.GetAttribute("orientation")).IsEqualTo("vertical");
        await Assert.That(control?.GetAttribute("data-orientation")).IsEqualTo("vertical");
        await Assert.That(indicator?.GetAttribute("data-orientation")).IsEqualTo("vertical");
        await Assert.That(indicator?.GetAttribute("data-activation-direction")).IsEqualTo("none");
        await Assert.That(control?.GetAttribute("loop")).IsEqualTo("false");
        await Assert.That(control?.GetAttribute("form")).IsEqualTo("settings-form");
        await Assert.That(control?.HasAttribute("required")).IsTrue();
        await Assert.That(control?.HasAttribute("data-required")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WithImplicitLabel_WiresAriaLabelledBy()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "cabin",
            Label = "Cabin",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var label = html.QuerySelector("[data-slot=field-label]");
        var control = html.QuerySelector("ui-segmented-control");
        await Assert.That(label?.Id).IsNotNull();
        await Assert.That(label?.HasAttribute("for")).IsFalse();
        await Assert.That(control?.GetAttribute("aria-labelledby")).IsEqualTo(label?.Id);
    }

    [Test]
    public async Task ProcessAsync_MultipleControlsInSameRequest_EmitsModuleScriptOnce()
    {
        // Arrange
        using var context = new RenderingContext();
        var first = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Value = "a",
        };
        var second = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Value = "b",
        };

        // Act
        using var firstHtml = await TagHelperRenderer.RenderAsync(first);
        using var secondHtml = await TagHelperRenderer.RenderAsync(second);

        // Assert
        var firstScripts = firstHtml.QuerySelectorAll("script[type=module]");
        var secondScripts = secondHtml.QuerySelectorAll("script[type=module]");
        await Assert.That(firstScripts.Length).IsEqualTo(1);
        await Assert.That(firstScripts[0].GetAttribute("src")).EndsWith("/js/segmented-control.js");
        await Assert.That(secondScripts.Length).IsEqualTo(0);
    }

    [Test]
    public async Task ProcessAsync_ModelBoundRequiredProperty_DoesNotEmitRequiredUnlessExplicitlySet()
    {
        // Arrange
        using var context = new RenderingContext();
        var model = new RequiredChoiceModel();
        var containerExplorer = context.Metadata.GetModelExplorerForType(
            typeof(RequiredChoiceModel),
            model
        );
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                nameof(RequiredChoiceModel.Cabin),
                containerExplorer.GetExplorerForProperty(nameof(RequiredChoiceModel.Cabin))
            ),
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "economy",
                    },
                    parent
                )
        );

        // Assert
        var control = html.QuerySelector("ui-segmented-control");
        await Assert.That(control?.HasAttribute("required")).IsFalse();
        await Assert.That(control?.HasAttribute("data-required")).IsFalse();
    }

    private sealed class RequiredChoiceModel
    {
        [Required]
        public string Cabin { get; set; } = "";
    }
}
