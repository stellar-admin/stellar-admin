using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menu;

public class MenuTriggerTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithForAndShortcut_WritesThemOnUiSdkTrigger()
    {
        // Arrange
        var sut = new MenuTriggerTagHelper { For = "booking-actions", Shortcut = "mod+j" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var trigger = html.QuerySelector("ui-menu-trigger");
        await Assert.That(trigger?.GetAttribute("for")).IsEqualTo("booking-actions");
        await Assert.That(trigger?.GetAttribute("shortcut")).IsEqualTo("mod+j");
        await Assert
            .That(html.QuerySelector("ui-menu-trigger > button[type='button']"))
            .IsNotNull();
        await Assert.That(html.QuerySelector("button[for], button[shortcut]")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithNoForOrShortcut_RendersBareUiSdkTrigger()
    {
        // Arrange
        var sut = new MenuTriggerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var trigger = html.QuerySelector("ui-menu-trigger");
        await Assert.That(trigger?.HasAttribute("for")).IsFalse();
        await Assert.That(trigger?.HasAttribute("shortcut")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithDisabled_WritesItOnUiSdkTrigger()
    {
        // Arrange
        var sut = new MenuTriggerTagHelper { Disabled = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-menu-trigger")?.HasAttribute("disabled")).IsTrue();
        await Assert.That(html.QuerySelector("button")?.HasAttribute("disabled")).IsFalse();
    }
}
