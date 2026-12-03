using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.MessageScroller;

public class MessageScrollerTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenStickToEndIsNotSet_RendersStickToEndByDefault()
    {
        // Arrange
        var sut = new MessageScrollerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-scroll-area");
        await Assert.That(root).IsNotNull();
        await Assert.That(root?.GetAttribute("data-slot")).IsEqualTo("scroll-area");
        await Assert.That(root?.HasAttribute("stick-to-end")).IsTrue();
        await Assert.That(root?.ClassList.Contains("sa-message-scroller")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenStickToEndIsFalse_OmitsStickToEndAttribute()
    {
        // Arrange
        var sut = new MessageScrollerTagHelper { StickToEnd = false };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-scroll-area");
        await Assert.That(root).IsNotNull();
        await Assert.That(root?.HasAttribute("stick-to-end")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithCustomClass_MergesUserClassLast()
    {
        // Arrange
        var sut = new MessageScrollerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-scroll-area");
        await Assert
            .That(root?.GetAttribute("class"))
            .IsEqualTo("sa-message-scroller existing-class");
    }
}
