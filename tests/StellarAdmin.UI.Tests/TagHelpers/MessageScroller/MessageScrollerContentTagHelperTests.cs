using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.MessageScroller;

public class MessageScrollerContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersContentWithLogRoleAndAriaRelevant()
    {
        // Arrange
        var sut = new MessageScrollerContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-scroll-area-content");
        await Assert.That(content).IsNotNull();
        await Assert.That(content?.GetAttribute("data-slot")).IsEqualTo("scroll-area-content");
        await Assert.That(content?.GetAttribute("role")).IsEqualTo("log");
        await Assert.That(content?.GetAttribute("aria-relevant")).IsEqualTo("additions");
        await Assert.That(content?.ClassList.Contains("sa-message-scroller-content")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenRoleAndAriaRelevantAreProvided_PreservesUserAttributes()
    {
        // Arrange
        var sut = new MessageScrollerContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new("role", "list"), new("aria-relevant", "all")]
        );

        // Assert
        var content = html.QuerySelector("ui-scroll-area-content");
        await Assert.That(content?.GetAttribute("role")).IsEqualTo("list");
        await Assert.That(content?.GetAttribute("aria-relevant")).IsEqualTo("all");
    }
}
