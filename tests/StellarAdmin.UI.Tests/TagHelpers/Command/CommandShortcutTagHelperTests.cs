using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandShortcutTagHelperTests
{
    [Test]
    public async Task ProcessAsync_RendersUiSdkShortcut()
    {
        // Arrange
        var sut = new CommandShortcutTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var shortcut = html.QuerySelector("ui-command-shortcut");
        await Assert.That(shortcut?.ClassList.Contains("sa-command-shortcut")).IsTrue();
    }
}
