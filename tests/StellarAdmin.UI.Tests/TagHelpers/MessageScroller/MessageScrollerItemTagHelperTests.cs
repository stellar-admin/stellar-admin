using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.MessageScroller;

public class MessageScrollerItemTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersItemContainer()
    {
        // Arrange
        var sut = new MessageScrollerItemTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var item = html.QuerySelector("div");
        await Assert.That(item).IsNotNull();
        await Assert.That(item?.GetAttribute("data-slot")).IsEqualTo("message-scroller-item");
        await Assert.That(item?.ClassList.Contains("sa-message-scroller-item")).IsTrue();
    }
}
