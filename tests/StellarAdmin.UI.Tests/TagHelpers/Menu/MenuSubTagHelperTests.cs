using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menu;

public class MenuSubTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDelay_WritesIt()
    {
        // Arrange
        var sut = new MenuSubTagHelper { Delay = 0 };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-menu-sub")?.GetAttribute("delay")).IsEqualTo("0");
    }

    [Test]
    public async Task ProcessAsync_WithNoDelay_OmitsIt()
    {
        // Arrange
        var sut = new MenuSubTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-menu-sub")?.HasAttribute("delay")).IsFalse();
    }
}
