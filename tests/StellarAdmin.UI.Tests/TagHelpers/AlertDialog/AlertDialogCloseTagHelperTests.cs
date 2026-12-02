using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.AlertDialog;

public class AlertDialogCloseTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithValue_RendersClosePartWithValue()
    {
        // Arrange
        var sut = new AlertDialogCloseTagHelper { Value = "confirm" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var close = html.QuerySelector("ui-alert-dialog-close");
        await Assert.That(close).IsNotNull();
        await Assert.That(close?.GetAttribute("value")).IsEqualTo("confirm");
    }

    [Test]
    public async Task ProcessAsync_WithoutValue_RendersClosePartWithoutValue()
    {
        // Arrange
        var sut = new AlertDialogCloseTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var close = html.QuerySelector("ui-alert-dialog-close");
        await Assert.That(close).IsNotNull();
        await Assert.That(close?.HasAttribute("value")).IsFalse();
    }
}
