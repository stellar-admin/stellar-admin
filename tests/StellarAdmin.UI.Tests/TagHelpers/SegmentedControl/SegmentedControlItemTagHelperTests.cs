using Microsoft.AspNetCore.Mvc.ViewFeatures;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.SegmentedControl;

public class SegmentedControlItemTagHelperTests
{
    [Test]
    public async Task ProcessAsync_SelectedWithNullBinding_ChecksItem()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                "Cabin",
                context.Metadata.GetModelExplorerForType(typeof(int?), null)
            ),
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "",
                        Selected = true,
                    },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "1",
                    },
                    parent
                )
        );

        // Assert
        await Assert
            .That(html.QuerySelector("ui-segmented-control")?.GetAttribute("default-value"))
            .IsEqualTo("");
        await Assert
            .That(
                html.QuerySelector("ui-segmented-control-item[data-checked]")?.GetAttribute("value")
            )
            .IsEqualTo("");
        await Assert
            .That(html.QuerySelectorAll("ui-segmented-control-item[data-checked]").Length)
            .IsEqualTo(1);
    }

    [Test]
    public async Task ProcessAsync_SelectedFalse_OverridesInitialValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Name = "cabin",
            Value = "1",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "1",
                        Selected = false,
                    },
                    parent
                )
        );

        // Assert
        await Assert
            .That(html.QuerySelector("ui-segmented-control")?.HasAttribute("default-value"))
            .IsFalse();
        await Assert.That(html.QuerySelector("ui-segmented-control-item[data-checked]")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_PostedModelStateValue_TakesPrecedenceOverSelected()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.ViewData.ModelState.SetModelValue("Cabin", "2", "2");
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                "Cabin",
                context.Metadata.GetModelExplorerForType(typeof(string), "1")
            ),
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "1",
                        Selected = true,
                    },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "2",
                    },
                    parent
                )
        );

        // Assert
        await Assert
            .That(html.QuerySelector("ui-segmented-control")?.GetAttribute("default-value"))
            .IsEqualTo("2");
        await Assert
            .That(
                html.QuerySelector("ui-segmented-control-item[data-checked]")?.GetAttribute("value")
            )
            .IsEqualTo("2");
    }

    [Test]
    public async Task ProcessAsync_DisabledItem_SetsDisabledAttributes()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SegmentedControlTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Value = "flights",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "flights",
                    },
                    parent
                )
                + await TagHelperRenderer.RenderChildAsync(
                    new SegmentedControlItemTagHelper(context.Generator)
                    {
                        ViewContext = context.ViewContext,
                        Value = "cars",
                        Disabled = true,
                    },
                    parent
                )
        );

        // Assert
        var disabled = html.QuerySelector("ui-segmented-control-item[value=cars]");
        await Assert.That(disabled?.HasAttribute("disabled")).IsTrue();
        await Assert.That(disabled?.HasAttribute("data-disabled")).IsTrue();
        await Assert
            .That(html.QuerySelector("ui-segmented-control")?.HasAttribute("disabled"))
            .IsFalse();
    }
}
