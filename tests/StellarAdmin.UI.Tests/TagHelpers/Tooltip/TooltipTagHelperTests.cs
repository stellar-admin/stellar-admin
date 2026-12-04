using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tooltip;

public class TooltipTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersUiTooltipWithoutOptionalAttributes()
    {
        // Arrange
        var sut = new TooltipTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var tooltip = html.QuerySelector("ui-tooltip");
        await Assert.That(tooltip).IsNotNull();
        await Assert.That(tooltip?.HasAttribute("open")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("delay")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("close-delay")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("disabled")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("toggleable")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("close-on-press")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("type")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("shortcut")).IsFalse();
        await Assert.That(tooltip?.HasAttribute("container")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithOpenAndDelays_WritesAttributes()
    {
        // Arrange
        var sut = new TooltipTagHelper
        {
            Open = true,
            Delay = 300,
            CloseDelay = 150,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var tooltip = html.QuerySelector("ui-tooltip");
        await Assert.That(tooltip?.HasAttribute("open")).IsTrue();
        await Assert.That(tooltip?.GetAttribute("delay")).IsEqualTo("300");
        await Assert.That(tooltip?.GetAttribute("close-delay")).IsEqualTo("150");
    }

    [Test]
    public async Task ProcessAsync_WithDisabledAndToggleable_WritesBooleanAttributes()
    {
        // Arrange
        var sut = new TooltipTagHelper { Disabled = true, Toggleable = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var tooltip = html.QuerySelector("ui-tooltip");
        await Assert.That(tooltip?.HasAttribute("disabled")).IsTrue();
        await Assert.That(tooltip?.HasAttribute("toggleable")).IsTrue();
    }

    [Test]
    [Arguments(true, "true")]
    [Arguments(false, "false")]
    public async Task ProcessAsync_WithCloseOnPress_WritesExplicitBooleanString(
        bool closeOnPress,
        string expected
    )
    {
        // Arrange
        var sut = new TooltipTagHelper { CloseOnPress = closeOnPress };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var tooltip = html.QuerySelector("ui-tooltip");
        await Assert.That(tooltip?.GetAttribute("close-on-press")).IsEqualTo(expected);
    }

    [Test]
    [Arguments(TooltipType.Label, "label")]
    [Arguments(TooltipType.Description, "description")]
    public async Task ProcessAsync_WithType_WritesTypeAttribute(TooltipType type, string expected)
    {
        // Arrange
        var sut = new TooltipTagHelper { Type = type };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var tooltip = html.QuerySelector("ui-tooltip");
        await Assert.That(tooltip?.GetAttribute("type")).IsEqualTo(expected);
    }

    [Test]
    public async Task ProcessAsync_WithShortcutAndContainer_WritesAttributes()
    {
        // Arrange
        var sut = new TooltipTagHelper { Shortcut = "mod+s", Container = "#tooltips" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var tooltip = html.QuerySelector("ui-tooltip");
        await Assert.That(tooltip?.GetAttribute("shortcut")).IsEqualTo("mod+s");
        await Assert.That(tooltip?.GetAttribute("container")).IsEqualTo("#tooltips");
    }
}
