using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.MessageScroller;

public class MessageScrollerViewportTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersViewportWithRegionAndDefaultLabel()
    {
        // Arrange
        var sut = new MessageScrollerViewportTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var viewport = html.QuerySelector("ui-scroll-area-viewport");
        await Assert.That(viewport).IsNotNull();
        await Assert.That(viewport?.GetAttribute("data-slot")).IsEqualTo("scroll-area-viewport");
        await Assert.That(viewport?.GetAttribute("role")).IsEqualTo("region");
        await Assert.That(viewport?.GetAttribute("aria-label")).IsEqualTo("Messages");
        await Assert.That(viewport?.HasAttribute("tabindex")).IsFalse();
        await Assert.That(viewport?.ClassList.Contains("sa-message-scroller-viewport")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenAriaLabelledByIsProvided_DoesNotAddDefaultAriaLabel()
    {
        // Arrange
        var sut = new MessageScrollerViewportTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new("aria-labelledby", "heading-id")]
        );

        // Assert
        var viewport = html.QuerySelector("ui-scroll-area-viewport");
        await Assert.That(viewport?.GetAttribute("aria-labelledby")).IsEqualTo("heading-id");
        await Assert.That(viewport?.HasAttribute("aria-label")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenRoleAndLabelAreProvided_PreservesUserAttributes()
    {
        // Arrange
        var sut = new MessageScrollerViewportTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new("role", "log"), new("aria-label", "Support chat")]
        );

        // Assert
        var viewport = html.QuerySelector("ui-scroll-area-viewport");
        await Assert.That(viewport?.GetAttribute("role")).IsEqualTo("log");
        await Assert.That(viewport?.GetAttribute("aria-label")).IsEqualTo("Support chat");
    }
}
