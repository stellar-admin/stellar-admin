using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tabs;

public class TabListTagHelperTests
{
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
                html.QuerySelector("ui-tabs > ui-tabs-list.sa-tabs-list[data-orientation=vertical]")
            )
            .IsNotNull();
        await Assert.That(html.QuerySelectorAll("ui-tabs").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelector("ui-tabs")?.GetAttribute("orientation"))
            .IsEqualTo("vertical");
    }

    [Test]
    public async Task ProcessAsync_WithAriaLabel_KeepsItOnList()
    {
        // Arrange
        var sut = new TabListTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper(),
            async context =>
                await TagHelperRenderer.RenderChildAsync(
                    sut,
                    context,
                    outputAttributes: [new TagHelperAttribute("aria-label", "Booking")]
                )
        );

        // Assert
        var list = html.QuerySelector("ui-tabs-list");
        await Assert.That(list?.GetAttribute("aria-label")).IsEqualTo("Booking");
        await Assert.That(list?.GetAttribute("data-slot")).IsEqualTo("tabs-list");
        await Assert.That(list?.ClassList).Contains("sa-tabs-list-variant-default");
    }

    [Test]
    public async Task ProcessAsync_WithLineVariant_RendersLineList()
    {
        // Arrange
        var sut = new TabListTagHelper { Variant = TabListVariant.Line };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper(),
            async context => await TagHelperRenderer.RenderChildAsync(sut, context)
        );

        // Assert
        var list = html.QuerySelector("ui-tabs-list");
        await Assert.That(list?.GetAttribute("data-variant")).IsEqualTo("line");
        await Assert.That(list?.ClassList).Contains("sa-tabs-list-variant-line");
    }

    [Test]
    public async Task ProcessAsync_OutsideTabs_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new TabListTagHelper();

        // Act
        var act = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }
}
