using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.AlertDialog;

public class AlertDialogContentTagHelperTests
{
    [Test]
    [Arguments(null, "default")]
    [Arguments(AlertDialogSize.Small, "sm")]
    public async Task ProcessAsync_WithSize_WritesDataSize(AlertDialogSize? size, string expected)
    {
        // Arrange
        var sut = new AlertDialogContentTagHelper { Size = size };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-alert-dialog-content");
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.ClassList.Contains("sa-alert-dialog-content")).IsTrue();
        await Assert.That(content?.GetAttribute("data-size")).IsEqualTo(expected);
    }
}
