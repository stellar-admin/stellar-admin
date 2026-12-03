using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Net.Http.Headers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Sidebar;

public class SidebarWrapperTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersExpandedUiSaSidebar()
    {
        // Arrange
        var sut = new SidebarWrapperTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-sa-sidebar");
        await Assert.That(root).IsNotNull();
        await Assert.That(root?.GetAttribute("data-slot")).IsEqualTo("sidebar");
        await Assert.That(root?.GetAttribute("data-state")).IsEqualTo("expanded");
        await Assert.That(root?.GetAttribute("data-mobile")).IsEqualTo("closed");
        await Assert.That(root?.HasAttribute("default-open")).IsFalse();
        await Assert.That(root?.HasAttribute("cookie")).IsFalse();
        await Assert.That(root?.Id).StartsWith("--sa-sidebar-");
        await Assert
            .That(root?.GetAttribute("class"))
            .IsEqualTo("sa-sidebar-wrapper existing-class");
    }

    [Test]
    public async Task ProcessAsync_WithUserSuppliedId_PreservesId()
    {
        // Arrange
        var sut = new SidebarWrapperTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes: [new TagHelperAttribute("id", "app-sidebar")]
        );

        // Assert
        await Assert.That(html.QuerySelector("ui-sa-sidebar")?.Id).IsEqualTo("app-sidebar");
    }

    [Test]
    public async Task ProcessAsync_WhenOpenIsFalse_RendersCollapsedAndDefaultOpenFalse()
    {
        // Arrange
        var sut = new SidebarWrapperTagHelper { Open = false };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-sa-sidebar");
        await Assert.That(root?.GetAttribute("data-state")).IsEqualTo("collapsed");
        await Assert.That(root?.GetAttribute("default-open")).IsEqualTo("false");
    }

    [Test]
    public async Task ProcessAsync_WithCollapsedCookie_OverridesDefaultOpen()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.HttpContext.Request.Headers[HeaderNames.Cookie] =
            "app-sidebar=collapsed";
        var sut = new SidebarWrapperTagHelper
        {
            ViewContext = context.ViewContext,
            Cookie = "app-sidebar",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-sa-sidebar");
        await Assert.That(root?.GetAttribute("cookie")).IsEqualTo("app-sidebar");
        await Assert.That(root?.GetAttribute("data-state")).IsEqualTo("collapsed");
        await Assert.That(root?.GetAttribute("default-open")).IsEqualTo("false");
    }

    [Test]
    public async Task ProcessAsync_WithExpandedCookie_OverridesOpenFalse()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.HttpContext.Request.Headers[HeaderNames.Cookie] =
            "app-sidebar=expanded";
        var sut = new SidebarWrapperTagHelper
        {
            ViewContext = context.ViewContext,
            Open = false,
            Cookie = "app-sidebar",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-sa-sidebar");
        await Assert.That(root?.GetAttribute("data-state")).IsEqualTo("expanded");
        await Assert.That(root?.HasAttribute("default-open")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithInvalidCookieValue_FallsBackToOpenAttribute()
    {
        // Arrange
        using var context = new RenderingContext();
        context.ViewContext.HttpContext.Request.Headers[HeaderNames.Cookie] = "app-sidebar=unknown";
        var sut = new SidebarWrapperTagHelper
        {
            ViewContext = context.ViewContext,
            Open = false,
            Cookie = "app-sidebar",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-sa-sidebar");
        await Assert.That(root?.GetAttribute("data-state")).IsEqualTo("collapsed");
        await Assert.That(root?.GetAttribute("default-open")).IsEqualTo("false");
    }
}
