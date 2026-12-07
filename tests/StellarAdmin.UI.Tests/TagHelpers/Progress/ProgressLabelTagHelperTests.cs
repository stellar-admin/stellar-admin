using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Progress;

public class ProgressLabelTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InsideProgress_RendersUiProgressLabelWithParentState()
    {
        // Arrange
        var progress = new ProgressTagHelper { Value = 40 };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            progress,
            children: ctx =>
                TagHelperRenderer.RenderChildAsync(
                    new ProgressLabelTagHelper(),
                    ctx,
                    children: _ => Task.FromResult("Upload progress")
                )
        );

        // Assert
        var label = html.QuerySelector(
            "ui-progress > ui-progress-label[data-slot=progress-label]"
        )!;
        await Assert.That(label.TextContent).IsEqualTo("Upload progress");
        await Assert.That(label.HasAttribute("data-progressing")).IsTrue();
        await Assert.That(label.ClassList).Contains("sa-progress-label");
        await Assert.That(label.ClassList).Contains("existing-class");
    }

    [Test]
    public async Task ProcessAsync_InsideIndeterminateProgress_RendersIndeterminateState()
    {
        // Arrange
        var progress = new ProgressTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            progress,
            children: ctx =>
                TagHelperRenderer.RenderChildAsync(
                    new ProgressLabelTagHelper(),
                    ctx,
                    children: _ => Task.FromResult("Connecting")
                )
        );

        // Assert
        var label = html.QuerySelector("ui-progress-label")!;
        await Assert.That(label.HasAttribute("data-indeterminate")).IsTrue();
    }
}
