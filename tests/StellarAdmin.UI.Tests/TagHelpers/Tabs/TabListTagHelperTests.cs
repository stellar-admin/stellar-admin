using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tabs;

public class TabListTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithLinkTabs_RendersPlainList()
    {
        // Arrange
        var sut = new TabListTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var host = html.QuerySelector("div.sa-tabs");
        var list = html.QuerySelector("div.sa-tabs > div[data-slot=tabs-list]");
        await Assert.That(host?.GetAttribute("data-orientation")).IsEqualTo("horizontal");
        await Assert.That(host?.ClassList).Contains("existing-class");
        await Assert.That(list?.ClassList).Contains("sa-tabs-list-variant-default");
        await Assert.That(list?.HasAttribute("role")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_InTabs_RendersTabsListAndVerticalTabs()
    {
        // Arrange
        var sut = new TabListTagHelper { Orientation = TabListOrientation.Vertical };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper(),
            async context => await TagHelperRenderer.RenderChildAsync(sut, context)
        );

        // Assert
        await Assert
            .That(
                html.QuerySelector(
                    ".sa-tabs[data-orientation=vertical] > ui-tabs-list.sa-tabs-list"
                )
            )
            .IsNotNull();
        await Assert
            .That(html.QuerySelector("ui-tabs")?.GetAttribute("orientation"))
            .IsEqualTo("vertical");
    }

    [Test]
    public async Task ProcessAsync_WithLineVariant_RendersLineList()
    {
        // Arrange
        var sut = new TabListTagHelper { Variant = TabListVariant.Line };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var list = html.QuerySelector("[data-slot=tabs-list]");
        await Assert.That(list?.GetAttribute("data-variant")).IsEqualTo("line");
        await Assert.That(list?.ClassList).Contains("sa-tabs-list-variant-line");
    }
}
