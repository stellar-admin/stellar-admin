using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menu;

public class MenuTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithOptions_WritesThem()
    {
        // Arrange
        var sut = new MenuTagHelper
        {
            Delay = 500,
            Dismissible = false,
            Loop = false,
            Modal = MenuModal.NonModal,
            Presentation = MenuPresentation.Sheet,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var menu = html.QuerySelector("ui-menu");
        await Assert.That(menu?.GetAttribute("delay")).IsEqualTo("500");
        await Assert.That(menu?.GetAttribute("dismissible")).IsEqualTo("false");
        await Assert.That(menu?.GetAttribute("loop")).IsEqualTo("false");
        await Assert.That(menu?.GetAttribute("modal")).IsEqualTo("false");
        await Assert.That(menu?.GetAttribute("presentation")).IsEqualTo("sheet");
    }

    [Test]
    public async Task ProcessAsync_WithNoOptions_OmitsThem()
    {
        // Arrange
        var sut = new MenuTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var menu = html.QuerySelector("ui-menu");
        await Assert.That(menu?.HasAttribute("delay")).IsFalse();
        await Assert.That(menu?.HasAttribute("dismissible")).IsFalse();
        await Assert.That(menu?.HasAttribute("loop")).IsFalse();
        await Assert.That(menu?.HasAttribute("modal")).IsFalse();
        await Assert.That(menu?.HasAttribute("presentation")).IsFalse();
    }

    [Test]
    [Arguments(MenuModal.Pointer, "pointer")]
    [Arguments(MenuModal.Modal, "true")]
    [Arguments(MenuModal.NonModal, "false")]
    public async Task ProcessAsync_WithModal_WritesUiSdkValue(MenuModal modal, string expected)
    {
        // Arrange
        var sut = new MenuTagHelper { Modal = modal };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-menu")?.GetAttribute("modal")).IsEqualTo(expected);
    }
}
