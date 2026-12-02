using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Sheet;

public class SheetContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_ByDefault_RendersHiddenRightSheetWithCloseButtonAndBody()
    {
        // Arrange
        var sut = new SheetContentTagHelper(Options.Create(new IconOptions()));

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<p>Itinerary</p>")
        );

        // Assert
        var content = html.QuerySelector("ui-dialog-content");
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.ClassName).IsEqualTo("sa-sheet-content existing-class");
        await Assert.That(content?.GetAttribute("data-side")).IsEqualTo("right");
        await Assert
            .That(content?.QuerySelector(":scope > ui-dialog-close > button.sa-sheet-close"))
            .IsNotNull();
        await Assert.That(content?.QuerySelector(":scope > .sa-sheet-body > p")).IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_WithSideAndNoCloseButton_RendersSideWithoutCloseButton()
    {
        // Arrange
        var sut = new SheetContentTagHelper(Options.Create(new IconOptions()))
        {
            Side = SheetSide.Left,
            ShowCloseButton = false,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-dialog-content");
        await Assert.That(content?.GetAttribute("data-side")).IsEqualTo("left");
        await Assert.That(content?.QuerySelector("ui-dialog-close")).IsNull();
    }
}
