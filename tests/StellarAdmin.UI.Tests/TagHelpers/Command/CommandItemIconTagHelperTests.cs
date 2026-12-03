using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandItemIconTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenMirrorIsTrue_WritesUiSdkMirror()
    {
        // Arrange
        var sut = new CommandItemIconTagHelper { Mirror = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var icon = html.QuerySelector("ui-command-item-icon");
        await Assert.That(icon?.HasAttribute("mirror")).IsTrue();
        await Assert.That(icon?.ClassList.Contains("sa-command-item-icon")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenMirrorIsNotSet_OmitsMirror()
    {
        // Arrange
        var sut = new CommandItemIconTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-command-item-icon")?.HasAttribute("mirror"))
            .IsFalse();
    }
}
