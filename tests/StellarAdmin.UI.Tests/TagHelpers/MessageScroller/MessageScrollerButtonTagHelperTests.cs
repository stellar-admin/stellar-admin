using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.MessageScroller;

public class MessageScrollerButtonTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenEmpty_RendersSecondaryIconButtonWithDefaultLabel()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new MessageScrollerButtonTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var part = html.QuerySelector("ui-scroll-area-scroll-to-end");
        var button = part?.QuerySelector("button");
        await Assert.That(part).IsNotNull();
        await Assert.That(part?.GetAttribute("data-slot")).IsEqualTo("scroll-area-scroll-to-end");
        await Assert.That(part?.ClassList.Contains("sa-message-scroller-button")).IsTrue();
        await Assert.That(button?.GetAttribute("type")).IsEqualTo("button");
        await Assert.That(button?.GetAttribute("aria-label")).IsEqualTo("Scroll to end");
        await Assert.That(button?.ClassList.Contains("sa-button-variant-secondary")).IsTrue();
        await Assert.That(button?.ClassList.Contains("sa-button-size-icon-sm")).IsTrue();
        await Assert.That(button?.QuerySelector("svg")).IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_WhenEmptyWithAriaLabelAndStyle_MovesLabelAndAppliesButtonClasses()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new MessageScrollerButtonTagHelper(context.Icons)
        {
            Variant = ButtonVariant.Outline,
            Size = ButtonSize.Icon,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new("aria-label", "Jump to latest")]
        );

        // Assert
        var part = html.QuerySelector("ui-scroll-area-scroll-to-end");
        var button = part?.QuerySelector("button");
        await Assert.That(part?.HasAttribute("aria-label")).IsFalse();
        await Assert.That(button?.GetAttribute("aria-label")).IsEqualTo("Jump to latest");
        await Assert.That(button?.ClassList.Contains("sa-button-variant-outline")).IsTrue();
        await Assert.That(button?.ClassList.Contains("sa-button-size-icon")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WithContent_WrapsAuthorButton()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new MessageScrollerButtonTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<button id=\"custom-jump\">Latest</button>")
        );

        // Assert
        var buttons = html.QuerySelectorAll("ui-scroll-area-scroll-to-end > button");
        await Assert.That(buttons.Length).IsEqualTo(1);
        await Assert.That(buttons[0].Id).IsEqualTo("custom-jump");
    }

    [Test]
    public async Task ProcessAsync_WhenForIsSet_RendersForAttribute()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new MessageScrollerButtonTagHelper(context.Icons) { For = "chat-transcript" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-scroll-area-scroll-to-end")?.GetAttribute("for"))
            .IsEqualTo("chat-transcript");
    }
}
