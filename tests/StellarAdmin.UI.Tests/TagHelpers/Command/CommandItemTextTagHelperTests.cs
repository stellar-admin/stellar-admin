using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandItemTextTagHelperTests
{
    [Test]
    public async Task ProcessAsync_RendersUiSdkItemText()
    {
        // Arrange
        var sut = new CommandItemTextTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var text = html.QuerySelector("ui-command-item-text");
        await Assert.That(text?.ClassList.Contains("sa-command-item-text")).IsTrue();
    }
}
