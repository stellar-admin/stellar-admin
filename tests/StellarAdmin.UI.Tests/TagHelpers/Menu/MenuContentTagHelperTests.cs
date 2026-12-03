using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menu;

public class MenuContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithNoPlacement_UsesDefaultPlacement()
    {
        // Arrange
        var sut = new MenuContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-menu-content");
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("bottom");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("start");
        await Assert.That(content?.GetAttribute("side-offset")).IsEqualTo("8");
        await Assert.That(content?.ClassList).Contains("sa-menu-content");
    }

    [Test]
    public async Task ProcessAsync_WithSideAndAlign_WritesPlacement()
    {
        // Arrange
        var sut = new MenuContentTagHelper { Side = MenuSide.Right, Align = MenuAlign.End };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-menu-content");
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("right");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("end");
    }

    [Test]
    public async Task ProcessAsync_WithOffsetsAndFinalFocus_WritesThem()
    {
        // Arrange
        var sut = new MenuContentTagHelper
        {
            SideOffset = 16,
            AlignOffset = -4,
            CollisionPadding = 24,
            FinalFocus = "#traveler-name",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-menu-content");
        await Assert.That(content?.GetAttribute("side-offset")).IsEqualTo("16");
        await Assert.That(content?.GetAttribute("align-offset")).IsEqualTo("-4");
        await Assert.That(content?.GetAttribute("collision-padding")).IsEqualTo("24");
        await Assert.That(content?.GetAttribute("final-focus")).IsEqualTo("#traveler-name");
    }

    [Test]
    public async Task ProcessAsync_WithNoOffsetsOrFinalFocus_OmitsThem()
    {
        // Arrange
        var sut = new MenuContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-menu-content");
        await Assert.That(content?.HasAttribute("align-offset")).IsFalse();
        await Assert.That(content?.HasAttribute("collision-padding")).IsFalse();
        await Assert.That(content?.HasAttribute("final-focus")).IsFalse();
    }
}
