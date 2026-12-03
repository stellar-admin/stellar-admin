using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menu;

public class MenuSubContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithNoPlacement_UsesDefaultPlacement()
    {
        // Arrange
        var sut = new MenuSubContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-menu-sub-content");
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("right");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("start");
        await Assert.That(content?.HasAttribute("side-offset")).IsFalse();
        await Assert.That(content?.ClassList).Contains("sa-menu-sub-content");
    }

    [Test]
    public async Task ProcessAsync_WithSideAndAlign_WritesPlacement()
    {
        // Arrange
        var sut = new MenuSubContentTagHelper { Side = MenuSide.Left, Align = MenuAlign.End };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-menu-sub-content");
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("left");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("end");
    }
}
