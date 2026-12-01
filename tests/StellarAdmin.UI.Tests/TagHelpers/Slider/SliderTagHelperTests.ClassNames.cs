using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Slider;

public partial class SliderTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenClassNamesAreConfigured_AppliesClassesToExpectedElements()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            ClassNames = new SliderClassNames
            {
                Control = "slider-control",
                Track = "slider-track",
                Range = "slider-range",
                Thumb = "slider-thumb",
            },
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelectorAll(".slider-control").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("ui-slider.sa-slider.slider-control").Length)
            .IsEqualTo(1);
        await Assert.That(html.QuerySelectorAll(".slider-track").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("ui-slider-track.sa-slider-track.slider-track").Length)
            .IsEqualTo(1);
        await Assert.That(html.QuerySelectorAll(".slider-range").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("ui-slider-indicator.sa-slider-range.slider-range").Length)
            .IsEqualTo(1);
        await Assert.That(html.QuerySelectorAll(".slider-thumb").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("ui-slider-thumb.sa-slider-thumb.slider-thumb").Length)
            .IsEqualTo(1);
    }

    [Test]
    public async Task ProcessAsync_WhenMarkClassNamesAreConfigured_AppliesClassesToMarks()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SliderTagHelper(context.Generator)
        {
            ViewContext = context.ViewContext,
            ClassNames = new SliderClassNames
            {
                Marks = "slider-marks",
                Mark = "slider-mark",
                MarkLabel = "slider-mark-label",
            },
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            parent =>
                TagHelperRenderer.RenderChildAsync(
                    new SliderMarksTagHelper { Interval = 50, Labels = SliderMarkLabels.All },
                    parent
                )
        );

        // Assert
        await Assert
            .That(html.QuerySelectorAll("span.sa-slider-marks.slider-marks").Length)
            .IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("span.sa-slider-mark.slider-mark").Length)
            .IsEqualTo(3);
        await Assert
            .That(html.QuerySelectorAll("span.sa-slider-mark-label.slider-mark-label").Length)
            .IsEqualTo(3);
    }
}
