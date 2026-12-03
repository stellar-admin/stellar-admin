using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandPageTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenValueIsSet_RendersNamedUiSdkPage()
    {
        // Arrange
        var sut = new CommandPageTagHelper { Value = "bookings" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var page = html.QuerySelector("ui-command-page");
        await Assert.That(page?.GetAttribute("value")).IsEqualTo("bookings");
        await Assert.That(page?.ClassList.Contains("sa-command-page")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenValueIsNotSet_RendersFirstUiSdkPage()
    {
        // Arrange
        var sut = new CommandPageTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-command-page")?.HasAttribute("value")).IsFalse();
    }
}
