using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Progress;

public class ProgressTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithValue_RendersUiProgressWithAriaStateAndModuleScript()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new ProgressTagHelper { Value = 56, ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-progress[data-slot=progress]")!;
        var track = root.QuerySelector("ui-progress-track[data-slot=progress-track]")!;
        var indicator = track.QuerySelector("ui-progress-indicator[data-slot=progress-indicator]")!;
        var script = html.QuerySelector("script[type=module]")!;

        await Assert.That(root.GetAttribute("role")).IsEqualTo("progressbar");
        await Assert.That(root.GetAttribute("value")).IsEqualTo("56");
        await Assert.That(root.GetAttribute("aria-valuemin")).IsEqualTo("0");
        await Assert.That(root.GetAttribute("aria-valuemax")).IsEqualTo("100");
        await Assert.That(root.GetAttribute("aria-valuenow")).IsEqualTo("56");
        await Assert.That(root.HasAttribute("data-progressing")).IsTrue();
        await Assert.That(root.HasAttribute("data-indeterminate")).IsFalse();
        await Assert.That(root.HasAttribute("data-complete")).IsFalse();
        await Assert.That(root.GetAttribute("style")).IsEqualTo("--progress-value: 56%;");
        await Assert.That(root.ClassList).Contains("sa-progress-root");
        await Assert.That(track.HasAttribute("data-progressing")).IsTrue();
        await Assert.That(indicator.HasAttribute("data-progressing")).IsTrue();
        await Assert
            .That(indicator.GetAttribute("style"))
            .IsEqualTo("inset-inline-start: 0px; width: 56%;");
        await Assert.That(script.GetAttribute("src")).Contains("progress.js");
    }

    [Test]
    public async Task ProcessAsync_WithNoValue_RendersIndeterminateStateWithoutAriaValueNow()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new ProgressTagHelper { ViewContext = context.ViewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-progress[data-slot=progress]")!;
        var track = root.QuerySelector("ui-progress-track")!;
        var indicator = track.QuerySelector("ui-progress-indicator")!;

        await Assert.That(root.GetAttribute("role")).IsEqualTo("progressbar");
        await Assert.That(root.HasAttribute("value")).IsFalse();
        await Assert.That(root.HasAttribute("aria-valuenow")).IsFalse();
        await Assert.That(root.GetAttribute("aria-valuemin")).IsEqualTo("0");
        await Assert.That(root.GetAttribute("aria-valuemax")).IsEqualTo("100");
        await Assert.That(root.HasAttribute("data-indeterminate")).IsTrue();
        await Assert.That(root.HasAttribute("data-progressing")).IsFalse();
        await Assert.That(root.HasAttribute("data-complete")).IsFalse();
        await Assert.That(root.HasAttribute("style")).IsFalse();
        await Assert.That(track.HasAttribute("data-indeterminate")).IsTrue();
        await Assert.That(indicator.HasAttribute("data-indeterminate")).IsTrue();
        await Assert.That(indicator.HasAttribute("style")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenValueEqualsMax_RendersCompleteState()
    {
        // Arrange
        var sut = new ProgressTagHelper
        {
            Min = 0,
            Max = 100,
            Value = 100,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-progress")!;
        var track = root.QuerySelector("ui-progress-track")!;
        var indicator = track.QuerySelector("ui-progress-indicator")!;

        await Assert.That(root.HasAttribute("data-complete")).IsTrue();
        await Assert.That(root.HasAttribute("data-progressing")).IsFalse();
        await Assert.That(track.HasAttribute("data-complete")).IsTrue();
        await Assert.That(indicator.HasAttribute("data-complete")).IsTrue();
        await Assert
            .That(indicator.GetAttribute("style"))
            .IsEqualTo("inset-inline-start: 0px; width: 100%;");
    }

    [Test]
    public async Task ProcessAsync_WithCustomMinAndMax_CalculatesPercentAndEmitsBounds()
    {
        // Arrange
        var sut = new ProgressTagHelper
        {
            Min = 50,
            Max = 120,
            Value = 100,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-progress")!;
        var indicator = root.QuerySelector("ui-progress-indicator")!;

        await Assert.That(root.GetAttribute("min")).IsEqualTo("50");
        await Assert.That(root.GetAttribute("max")).IsEqualTo("120");
        await Assert.That(root.GetAttribute("value")).IsEqualTo("100");
        await Assert.That(root.GetAttribute("aria-valuemin")).IsEqualTo("50");
        await Assert.That(root.GetAttribute("aria-valuemax")).IsEqualTo("120");
        await Assert.That(root.GetAttribute("aria-valuenow")).IsEqualTo("100");
        await Assert.That(root.GetAttribute("style")).IsEqualTo("--progress-value: 71.4286%;");
        await Assert
            .That(indicator.GetAttribute("style"))
            .IsEqualTo("inset-inline-start: 0px; width: 71.4286%;");
    }

    [Test]
    public async Task ProcessAsync_WithLocale_ForwardsLocaleAttribute()
    {
        // Arrange
        var sut = new ProgressTagHelper { Value = 40, Locale = "de-DE" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-progress")!;
        await Assert.That(root.GetAttribute("locale")).IsEqualTo("de-DE");
    }

    [Test]
    public async Task ProcessAsync_WithUserStyleAndClass_PreservesBoth()
    {
        // Arrange
        var sut = new ProgressTagHelper { Value = 25 };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new TagHelperAttribute("style", "max-width: 20rem")]
        );

        // Assert
        var root = html.QuerySelector("ui-progress")!;
        await Assert.That(root.ClassList).Contains("sa-progress-root");
        await Assert.That(root.ClassList).Contains("existing-class");
        await Assert
            .That(root.GetAttribute("style"))
            .IsEqualTo("max-width: 20rem; --progress-value: 25%;");
    }

    [Test]
    public async Task ProcessAsync_WithMinGreaterThanOrEqualToMax_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var sut = new ProgressTagHelper
        {
            Min = 100,
            Max = 100,
            Value = 100,
        };

        // Act & Assert
        await Assert
            .That(async () => await TagHelperRenderer.RenderAsync(sut))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments(-1)]
    [Arguments(101)]
    public async Task ProcessAsync_WithValueOutsideRange_ThrowsArgumentOutOfRangeException(
        double value
    )
    {
        // Arrange
        var sut = new ProgressTagHelper { Value = value };

        // Act & Assert
        await Assert
            .That(async () => await TagHelperRenderer.RenderAsync(sut))
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task ProcessAsync_MultipleBarsInSameViewContext_EmitsModuleScriptOnce()
    {
        // Arrange
        using var context = new RenderingContext();
        var first = new ProgressTagHelper { Value = 25, ViewContext = context.ViewContext };
        var second = new ProgressTagHelper { Value = 75, ViewContext = context.ViewContext };

        // Act
        using var firstHtml = await TagHelperRenderer.RenderAsync(first);
        using var secondHtml = await TagHelperRenderer.RenderAsync(second);

        // Assert
        await Assert.That(firstHtml.QuerySelectorAll("script[type=module]").Length).IsEqualTo(1);
        await Assert.That(secondHtml.QuerySelectorAll("script[type=module]").Length).IsEqualTo(0);
    }
}
