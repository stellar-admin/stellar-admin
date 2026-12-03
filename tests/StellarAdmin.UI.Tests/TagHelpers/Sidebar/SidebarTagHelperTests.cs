using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Sidebar;

public class SidebarTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersBackdropPartWithoutCommands()
    {
        // Arrange
        var wrapper = new SidebarWrapperTagHelper();
        var sidebar = new SidebarTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            wrapper,
            parent => TagHelperRenderer.RenderChildAsync(sidebar, parent)
        );

        // Assert
        var sidebarEl = html.QuerySelector("ui-sa-sidebar > [data-slot=sidebar]");
        var backdropPart = sidebarEl?.QuerySelector("ui-sa-sidebar-backdrop");
        var backdropButton = backdropPart?.QuerySelector("button[data-slot=sidebar-backdrop]");
        await Assert.That(sidebarEl?.GetAttribute("data-state")).IsEqualTo("expanded");
        await Assert.That(sidebarEl?.GetAttribute("data-mobile")).IsEqualTo("closed");
        await Assert.That(sidebarEl?.GetAttribute("data-collapsible")).IsEqualTo("");
        await Assert
            .That(sidebarEl?.GetAttribute("data-collapsible-config"))
            .IsEqualTo("offcanvas");
        await Assert.That(backdropPart).IsNotNull();
        await Assert.That(backdropButton).IsNotNull();
        await Assert.That(backdropButton?.GetAttribute("aria-label")).IsEqualTo("Close sidebar");
        await Assert.That(backdropButton?.GetAttribute("tabindex")).IsEqualTo("-1");
        await Assert.That(backdropButton?.GetAttribute("aria-hidden")).IsEqualTo("true");
        await Assert.That(backdropButton?.HasAttribute("command")).IsFalse();
        await Assert.That(backdropButton?.HasAttribute("commandfor")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_InsideCollapsedWrapperWithIconCollapsible_RendersInitialCollapsedAttributes()
    {
        // Arrange
        var wrapper = new SidebarWrapperTagHelper { Open = false };
        var sidebar = new SidebarTagHelper { Collapsible = SidebarCollapsible.Icon };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            wrapper,
            parent => TagHelperRenderer.RenderChildAsync(sidebar, parent)
        );

        // Assert
        var sidebarEl = html.QuerySelector("ui-sa-sidebar > [data-slot=sidebar]");
        await Assert.That(sidebarEl?.GetAttribute("data-state")).IsEqualTo("collapsed");
        await Assert.That(sidebarEl?.GetAttribute("data-collapsible")).IsEqualTo("icon");
        await Assert.That(sidebarEl?.GetAttribute("data-collapsible-config")).IsEqualTo("icon");
    }

    [Test]
    public async Task ProcessAsync_WhenCollapsibleIsNone_RendersStaticSidebarWithoutBackdrop()
    {
        // Arrange
        var sut = new SidebarTagHelper { Collapsible = SidebarCollapsible.None };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var sidebarEl = html.QuerySelector("[data-slot=sidebar]");
        await Assert.That(sidebarEl?.GetAttribute("data-collapsible")).IsEqualTo("none");
        await Assert.That(sidebarEl?.HasAttribute("data-collapsible-config")).IsFalse();
        await Assert.That(sidebarEl?.ClassList.Contains("sa-sidebar-inner")).IsTrue();
        await Assert.That(html.QuerySelector("ui-sa-sidebar-backdrop")).IsNull();
    }
}
