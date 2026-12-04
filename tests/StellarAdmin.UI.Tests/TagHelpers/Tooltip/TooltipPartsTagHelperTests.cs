using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tooltip;

public class TooltipPartsTagHelperTests
{
    [Test]
    public async Task TooltipTrigger_WithFor_WritesForAttribute()
    {
        // Arrange
        var sut = new TooltipTriggerTagHelper { For = "save-tooltip" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var trigger = html.QuerySelector("ui-tooltip-trigger");
        await Assert.That(trigger).IsNotNull();
        await Assert.That(trigger?.GetAttribute("for")).IsEqualTo("save-tooltip");
    }

    [Test]
    public async Task TooltipTrigger_WithoutFor_OmitsForAttribute()
    {
        // Arrange
        var sut = new TooltipTriggerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var trigger = html.QuerySelector("ui-tooltip-trigger");
        await Assert.That(trigger).IsNotNull();
        await Assert.That(trigger?.HasAttribute("for")).IsFalse();
    }

    [Test]
    public async Task TooltipArrow_RendersUiTooltipArrowWithClass()
    {
        // Arrange
        var sut = new TooltipArrowTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var arrow = html.QuerySelector("ui-tooltip-arrow");
        await Assert.That(arrow).IsNotNull();
        await Assert.That(arrow?.ClassList.Contains("sa-tooltip-arrow")).IsTrue();
    }

    [Test]
    public async Task TooltipShortcut_WithShortcut_WritesAttributeAndClass()
    {
        // Arrange
        var sut = new TooltipShortcutTagHelper { Shortcut = "mod+s" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var shortcut = html.QuerySelector("ui-tooltip-shortcut");
        await Assert.That(shortcut).IsNotNull();
        await Assert.That(shortcut?.GetAttribute("shortcut")).IsEqualTo("mod+s");
        await Assert.That(shortcut?.ClassList.Contains("sa-tooltip-shortcut")).IsTrue();
    }

    [Test]
    public async Task TooltipShortcut_WithoutShortcut_OmitsShortcutAttribute()
    {
        // Arrange
        var sut = new TooltipShortcutTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var shortcut = html.QuerySelector("ui-tooltip-shortcut");
        await Assert.That(shortcut).IsNotNull();
        await Assert.That(shortcut?.HasAttribute("shortcut")).IsFalse();
        await Assert.That(shortcut?.ClassList.Contains("sa-tooltip-shortcut")).IsTrue();
    }
}
