using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Collapsible;

public class CollapsiblePanelTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InClosedCollapsible_RendersHiddenPanel()
    {
        // Arrange
        var collapsible = new CollapsibleTagHelper();
        var sut = new CollapsiblePanelTagHelper();

        // Act
        using var html = await RenderInCollapsibleAsync(collapsible, sut);

        // Assert
        var panel = html.QuerySelector("ui-collapsible-panel");
        await Assert.That(panel?.GetAttribute("data-slot")).IsEqualTo("collapsible-panel");
        await Assert.That(panel?.GetAttribute("hidden")).IsEqualTo("");
        await Assert.That(panel?.HasAttribute("data-closed")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_InOpenCollapsible_RendersVisiblePanel()
    {
        // Arrange
        var collapsible = new CollapsibleTagHelper { Open = true };
        var sut = new CollapsiblePanelTagHelper();

        // Act
        using var html = await RenderInCollapsibleAsync(collapsible, sut);

        // Assert
        var panel = html.QuerySelector("ui-collapsible-panel");
        await Assert.That(panel?.HasAttribute("hidden")).IsFalse();
        await Assert.That(panel?.HasAttribute("data-open")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenHiddenUntilFound_RendersFindablePanel()
    {
        // Arrange
        var collapsible = new CollapsibleTagHelper();
        var sut = new CollapsiblePanelTagHelper { HiddenUntilFound = true, KeepMounted = true };

        // Act
        using var html = await RenderInCollapsibleAsync(collapsible, sut);

        // Assert
        var panel = html.QuerySelector("ui-collapsible-panel");
        await Assert.That(panel?.GetAttribute("hidden")).IsEqualTo("until-found");
        await Assert.That(panel?.HasAttribute("hidden-until-found")).IsTrue();
        await Assert.That(panel?.HasAttribute("keep-mounted")).IsTrue();
    }

    private static Task<AngleSharp.Html.Dom.IHtmlDocument> RenderInCollapsibleAsync(
        CollapsibleTagHelper collapsible,
        CollapsiblePanelTagHelper panel
    )
    {
        return TagHelperRenderer.RenderAsync(
            collapsible,
            async parent => await TagHelperRenderer.RenderChildAsync(panel, parent)
        );
    }
}
