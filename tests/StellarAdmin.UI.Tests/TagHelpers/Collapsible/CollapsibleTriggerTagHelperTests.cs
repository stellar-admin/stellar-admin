using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Collapsible;

public class CollapsibleTriggerTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InOpenCollapsible_RendersTriggerWithOpenState()
    {
        // Arrange
        var collapsible = new CollapsibleTagHelper { Open = true };
        var sut = new CollapsibleTriggerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            collapsible,
            async parent => await TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var trigger = html.QuerySelector("ui-collapsible > ui-collapsible-trigger");
        await Assert.That(trigger?.GetAttribute("data-slot")).IsEqualTo("collapsible-trigger");
        await Assert.That(trigger?.HasAttribute("data-open")).IsTrue();
    }
}
