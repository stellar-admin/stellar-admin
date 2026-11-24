using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tabs;

public class TabPanelTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InTabs_RendersPanelForItsTab()
    {
        // Arrange
        var sut = new TabPanelTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper(),
            async context =>
                await TagHelperRenderer.RenderChildAsync(
                    new TabTagHelper { For = "summary" },
                    context
                ) + await RenderPanelAsync(sut, context, "summary")
        );

        // Assert
        var panel = html.QuerySelector("#summary");
        await Assert.That(panel?.LocalName).IsEqualTo("ui-tabs-panel");
        await Assert.That(panel?.GetAttribute("value")).IsEqualTo("summary");
        await Assert.That(panel?.HasAttribute("hidden")).IsFalse();
        await Assert.That(panel?.GetAttribute("data-slot")).IsEqualTo("tabs-panel");
        await Assert.That(panel?.HasAttribute("data-selected")).IsTrue();
        await Assert.That(panel?.ClassList).Contains("sa-tab-panel");
        await Assert.That(panel?.ClassList).Contains("existing-class");
    }

    [Test]
    public async Task ProcessAsync_WhenNotSelected_RendersHiddenPanel()
    {
        // Arrange
        var sut = new TabPanelTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper { Value = "itinerary" },
            async context => await RenderPanelAsync(sut, context, "summary")
        );

        // Assert
        var panel = html.QuerySelector("#summary");
        await Assert.That(panel?.HasAttribute("hidden")).IsTrue();
        await Assert.That(panel?.HasAttribute("data-selected")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithTabListInsideWithoutItsOwnTabs_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new TabPanelTagHelper();

        // Act
        var act = async () =>
            await TagHelperRenderer.RenderAsync(
                new TabsTagHelper(),
                async context =>
                    await RenderPanelAsync(
                        sut,
                        context,
                        "summary",
                        async panel =>
                            await TagHelperRenderer.RenderChildAsync(new TabListTagHelper(), panel)
                    )
            );

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_OutsideTabs_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new TabPanelTagHelper();

        // Act
        var act = async () =>
            await TagHelperRenderer.RenderAsync(
                sut,
                outputAttributes: [new TagHelperAttribute("id", "summary")]
            );

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_WithoutId_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new TabPanelTagHelper();

        // Act
        var act = async () =>
            await TagHelperRenderer.RenderAsync(
                new TabsTagHelper(),
                async context => await TagHelperRenderer.RenderChildAsync(sut, context)
            );

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    private static Task<string> RenderPanelAsync(
        TabPanelTagHelper sut,
        TagHelperContext context,
        string id,
        Func<TagHelperContext, Task<string>>? children = null
    ) =>
        TagHelperRenderer.RenderChildAsync(
            sut,
            context,
            children,
            [new TagHelperAttribute("id", id)]
        );
}
