using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Progress;

public class ProgressValueTagHelperTests
{
    [Test]
    public async Task ProcessAsync_EmptyInsideDeterminateProgress_RendersFormattedPercentWithDataText()
    {
        // Arrange
        var progress = new ProgressTagHelper { Value = 56, Locale = "en-US" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            progress,
            children: ctx => TagHelperRenderer.RenderChildAsync(new ProgressValueTagHelper(), ctx)
        );

        // Assert
        var value = html.QuerySelector(
            "ui-progress > ui-progress-value[data-slot=progress-value]"
        )!;
        await Assert.That(value.HasAttribute("data-text")).IsTrue();
        await Assert.That(value.HasAttribute("data-progressing")).IsTrue();
        await Assert.That(value.ClassList).Contains("sa-progress-value");
        await Assert.That(value.TextContent).IsEqualTo("56%");
    }

    [Test]
    public async Task ProcessAsync_EmptyInsideIndeterminateProgress_RendersEmptyWithDataText()
    {
        // Arrange
        var progress = new ProgressTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            progress,
            children: ctx => TagHelperRenderer.RenderChildAsync(new ProgressValueTagHelper(), ctx)
        );

        // Assert
        var value = html.QuerySelector("ui-progress-value")!;
        await Assert.That(value.HasAttribute("data-text")).IsTrue();
        await Assert.That(value.HasAttribute("data-indeterminate")).IsTrue();
        await Assert.That(value.TextContent).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task ProcessAsync_WithCustomContent_PreservesContentWithoutDataText()
    {
        // Arrange
        var progress = new ProgressTagHelper { Value = 40 };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            progress,
            children: ctx =>
                TagHelperRenderer.RenderChildAsync(
                    new ProgressValueTagHelper(),
                    ctx,
                    children: _ => Task.FromResult("2 of 5")
                )
        );

        // Assert
        var value = html.QuerySelector("ui-progress-value")!;
        await Assert.That(value.HasAttribute("data-text")).IsFalse();
        await Assert.That(value.HasAttribute("data-progressing")).IsTrue();
        await Assert.That(value.TextContent).IsEqualTo("2 of 5");
    }

    [Test]
    public async Task ProcessAsync_WithCustomMinAndMax_FormatsScaledPercentage()
    {
        // Arrange
        var progress = new ProgressTagHelper
        {
            Min = 50,
            Max = 120,
            Value = 100,
            Locale = "en-US",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            progress,
            children: ctx => TagHelperRenderer.RenderChildAsync(new ProgressValueTagHelper(), ctx)
        );

        // Assert
        var value = html.QuerySelector("ui-progress-value")!;
        await Assert.That(value.HasAttribute("data-text")).IsTrue();
        await Assert.That(value.TextContent).IsEqualTo("71%");
    }
}
