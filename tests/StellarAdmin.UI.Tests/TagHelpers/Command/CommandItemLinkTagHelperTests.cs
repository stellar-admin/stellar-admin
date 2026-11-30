using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandItemLinkTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenStateIsSet_WritesItOnUiSdkItemAroundLink()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CommandItemLinkTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Value = "trips",
            Label = "My trips",
            CommandPage = "trips",
            Shortcut = "mod+t",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var item = html.QuerySelector("ui-command-item[as-child]");
        var link = item?.QuerySelector(":scope > a.sa-command-item");
        await Assert.That(item?.GetAttribute("value")).IsEqualTo("trips");
        await Assert.That(item?.GetAttribute("label")).IsEqualTo("My trips");
        await Assert.That(item?.GetAttribute("page")).IsEqualTo("trips");
        await Assert.That(item?.GetAttribute("shortcut")).IsEqualTo("mod+t");
        await Assert.That(link).IsNotNull();
    }
}
