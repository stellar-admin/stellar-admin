using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tabs;

public class TabTagHelperTests
{
    [Test]
    public async Task ProcessAsync_InTabs_RendersTabButtonForPanel()
    {
        // Arrange
        var sut = new TabTagHelper { For = "summary" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper(),
            async context =>
                await TagHelperRenderer.RenderChildAsync(
                    sut,
                    context,
                    _ => Task.FromResult("Summary")
                )
        );

        // Assert
        var tab = html.QuerySelector("ui-tabs-tab[value=summary] > #summary-tab");
        await Assert.That(tab?.TagName).IsEqualTo("BUTTON");
        await Assert.That(tab?.GetAttribute("type")).IsEqualTo("button");
        await Assert.That(tab?.GetAttribute("role")).IsEqualTo("tab");
        await Assert.That(tab?.ClassList).Contains("sa-tabs-trigger");
        await Assert.That(tab?.ClassList).Contains("existing-class");
        await Assert.That(tab?.TextContent).IsEqualTo("Summary");
    }

    [Test]
    public async Task ProcessAsync_WhenSelected_RendersSelectedFocusableTab()
    {
        // Arrange
        var sut = new TabTagHelper { For = "summary" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper { Value = "summary" },
            async context => await TagHelperRenderer.RenderChildAsync(sut, context)
        );

        // Assert
        var tab = html.QuerySelector("#summary-tab");
        await Assert.That(tab?.GetAttribute("aria-selected")).IsEqualTo("true");
        await Assert.That(tab?.GetAttribute("tabindex")).IsEqualTo("0");
    }

    [Test]
    public async Task ProcessAsync_WhenNotSelected_RendersUnselectedTabOutOfTabOrder()
    {
        // Arrange
        var sut = new TabTagHelper { For = "summary" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper { Value = "itinerary" },
            async context => await TagHelperRenderer.RenderChildAsync(sut, context)
        );

        // Assert
        var tab = html.QuerySelector("#summary-tab");
        await Assert.That(tab?.GetAttribute("aria-selected")).IsEqualTo("false");
        await Assert.That(tab?.GetAttribute("tabindex")).IsEqualTo("-1");
    }

    [Test]
    public async Task ProcessAsync_WhenDisabled_DisablesTab()
    {
        // Arrange
        var sut = new TabTagHelper { For = "summary", Disabled = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper(),
            async context => await TagHelperRenderer.RenderChildAsync(sut, context)
        );

        // Assert
        await Assert
            .That(html.QuerySelector("ui-tabs-tab[value=summary]")?.HasAttribute("disabled"))
            .IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WithId_KeepsAuthorId()
    {
        // Arrange
        var sut = new TabTagHelper { For = "summary" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            new TabsTagHelper(),
            async context =>
                await TagHelperRenderer.RenderChildAsync(
                    sut,
                    context,
                    outputAttributes: [new TagHelperAttribute("id", "summary-trigger")]
                )
        );

        // Assert
        await Assert
            .That(html.QuerySelector("ui-tabs-tab[value=summary] > #summary-trigger"))
            .IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_OutsideTabs_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new TabTagHelper { For = "summary" };

        // Act
        var act = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_WithoutFor_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new TabTagHelper();

        // Act
        var act = async () =>
            await TagHelperRenderer.RenderAsync(
                new TabsTagHelper(),
                async context => await TagHelperRenderer.RenderChildAsync(sut, context)
            );

        // Assert
        await Assert.That(act).Throws<InvalidOperationException>();
    }
}
