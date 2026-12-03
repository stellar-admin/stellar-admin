using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menu;

public class MenuContextTriggerTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersFocusableArea()
    {
        // Arrange
        var sut = new MenuContextTriggerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var area = html.QuerySelector("ui-menu-context-trigger");
        await Assert.That(area?.GetAttribute("tabindex")).IsEqualTo("0");
        await Assert.That(area?.HasAttribute("disabled")).IsFalse();
        await Assert.That(area?.ClassList).Contains("sa-menu-context-trigger");
    }

    [Test]
    public async Task ProcessAsync_WithTabIndex_KeepsIt()
    {
        // Arrange
        var sut = new MenuContextTriggerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new TagHelperAttribute("tabindex", "-1")]
        );

        // Assert
        await Assert
            .That(html.QuerySelector("ui-menu-context-trigger")?.GetAttribute("tabindex"))
            .IsEqualTo("-1");
    }

    [Test]
    public async Task ProcessAsync_WhenDisabled_RendersDisabled()
    {
        // Arrange
        var sut = new MenuContextTriggerTagHelper { Disabled = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-menu-context-trigger")?.HasAttribute("disabled"))
            .IsTrue();
    }
}
