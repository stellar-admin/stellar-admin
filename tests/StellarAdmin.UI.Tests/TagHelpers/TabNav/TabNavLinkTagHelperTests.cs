using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.TabNav;

public class TabNavLinkTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenActive_MarksLinkCurrent()
    {
        // Arrange
        using var rendering = new RenderingContext();
        var sut = CreateSut(rendering, active: true);

        // Act
        using var html = await RenderAsync(sut, "/pending");

        // Assert
        var link = html.QuerySelector("a");
        await Assert.That(link?.GetAttribute("href")).IsEqualTo("/pending");
        await Assert.That(link?.GetAttribute("aria-current")).IsEqualTo("page");
        await Assert.That(link?.GetAttribute("data-slot")).IsEqualTo("tab-nav-link");
        await Assert.That(link?.ClassList).Contains("sa-tabs-trigger");
        await Assert.That(link?.HasAttribute("role")).IsFalse();
        await Assert.That(html.QuerySelector("ui-tabs-tab")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WhenNotActive_DoesNotMarkLinkCurrent()
    {
        // Arrange
        using var rendering = new RenderingContext();
        var sut = CreateSut(rendering, active: false);

        // Act
        using var html = await RenderAsync(sut, "/all");

        // Assert
        await Assert.That(html.QuerySelector("a")?.HasAttribute("aria-current")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenDisabled_DisablesLinkAndRemovesHref()
    {
        // Arrange
        using var rendering = new RenderingContext();
        var sut = CreateSut(rendering, active: false);
        sut.Disabled = true;

        // Act
        using var html = await RenderAsync(sut, "/all");

        // Assert
        var link = html.QuerySelector("a");
        await Assert.That(link?.HasAttribute("href")).IsFalse();
        await Assert.That(link?.GetAttribute("aria-disabled")).IsEqualTo("true");
        await Assert.That(link?.HasAttribute("data-disabled")).IsTrue();
    }

    private static TabNavLinkTagHelper CreateSut(RenderingContext rendering, bool active)
    {
        return new TabNavLinkTagHelper(rendering.Generator)
        {
            ViewContext = rendering.ViewContext,
            Active = active,
        };
    }

    private static Task<IHtmlDocument> RenderAsync(TabNavLinkTagHelper sut, string href)
    {
        return TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new TagHelperAttribute("href", href)]
        );
    }
}
