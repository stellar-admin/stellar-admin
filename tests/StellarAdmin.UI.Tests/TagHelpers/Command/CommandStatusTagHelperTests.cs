using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandStatusTagHelperTests
{
    [Test]
    public async Task ProcessAsync_RendersUiSdkStatus()
    {
        // Arrange
        var sut = new CommandStatusTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var status = html.QuerySelector("ui-command-status");
        await Assert.That(status?.ClassList.Contains("sa-command-status")).IsTrue();
    }
}
