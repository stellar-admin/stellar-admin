using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Collapsible;

public class CollapsibleTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenOpenIsNotSet_RendersClosedCollapsible()
    {
        // Arrange
        var sut = new CollapsibleTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-collapsible");
        await Assert.That(root?.GetAttribute("data-slot")).IsEqualTo("collapsible");
        await Assert.That(root?.HasAttribute("open")).IsFalse();
        await Assert.That(root?.HasAttribute("data-closed")).IsTrue();
        await Assert.That(root?.HasAttribute("disabled")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenOpen_RendersOpenCollapsible()
    {
        // Arrange
        var sut = new CollapsibleTagHelper { Open = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-collapsible");
        await Assert.That(root?.HasAttribute("open")).IsTrue();
        await Assert.That(root?.HasAttribute("data-open")).IsTrue();
        await Assert.That(root?.HasAttribute("data-closed")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenDisabled_RendersDisabledCollapsible()
    {
        // Arrange
        var sut = new CollapsibleTagHelper { Disabled = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-collapsible");
        await Assert.That(root?.HasAttribute("disabled")).IsTrue();
        await Assert.That(root?.HasAttribute("data-disabled")).IsTrue();
    }
}
