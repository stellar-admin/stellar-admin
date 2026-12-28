using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Slider;

public partial class SliderTagHelperTests
{
    [Test]
    [Arguments(0d)]
    [Arguments(-1d)]
    public async Task ProcessAsync_WhenStepIsNotPositive_ThrowsArgumentOutOfRangeException(
        double step
    )
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Step = step,
        };

        // Act
        var render = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(render).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task ProcessAsync_WhenLargeStepIsNotPositive_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            LargeStep = 0,
        };

        // Act
        var render = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(render).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task ProcessAsync_WhenFieldLabelRenders_LabelsEachThumbByLabelId()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Label = "Price per night",
            Value = "20/80",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var label = html.QuerySelector("[data-slot=field-label]");
        await Assert.That(label?.Id).IsNotNull();
        await Assert.That(label?.HasAttribute("for")).IsFalse();
        foreach (var thumb in html.QuerySelectorAll("ui-slider-thumb"))
        {
            await Assert.That(thumb.GetAttribute("aria-labelledby")).IsEqualTo(label?.Id);
        }
    }

    [Test]
    public async Task ProcessAsync_WhenThumbLabelsAreSet_NamesEachThumbInOrder()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            Label = "Price per night",
            ThumbLabels = "Minimum price, Maximum price",
            Value = "20/80",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var thumbs = html.QuerySelectorAll("ui-slider-thumb");
        await Assert.That(thumbs[0].GetAttribute("aria-label")).IsEqualTo("Minimum price");
        await Assert.That(thumbs[1].GetAttribute("aria-label")).IsEqualTo("Maximum price");
        await Assert.That(thumbs[0].HasAttribute("aria-labelledby")).IsFalse();
        await Assert.That(thumbs[1].HasAttribute("aria-labelledby")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenChildrenAreSet_RendersContentAboveControlAndMarksBesideTrack()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator) { ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(new SliderValueTagHelper(), parent)
                + await TagHelperRenderer.RenderChildAsync(
                    new SliderMarksTagHelper { Interval = 50 },
                    parent
                )
        );

        // Assert
        var host = html.QuerySelector("ui-slider")!;
        await Assert
            .That(
                string.Join(
                    " ",
                    host.Children.Where(child => child.LocalName != "link")
                        .Select(child => child.LocalName)
                )
            )
            .IsEqualTo("ui-slider-value ui-slider-control script");
        var control = host.QuerySelector("ui-slider-control")!;
        await Assert
            .That(
                string.Join(
                    " ",
                    control.Children.Select(child =>
                        child.GetAttribute("data-slot") ?? child.LocalName
                    )
                )
            )
            .IsEqualTo("slider-marks ui-slider-track");
    }

    [Test]
    public async Task ProcessAsync_WhenBoundWithId_KeepsIdOnHost()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            For = new ModelExpression(
                "Passengers",
                context.Metadata.GetModelExplorerForType(typeof(int), 4)
            ),
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new TagHelperAttribute("id", "passengers")]
        );

        // Assert
        await Assert.That(html.QuerySelector("ui-slider")?.Id).IsEqualTo("passengers");
    }
}
