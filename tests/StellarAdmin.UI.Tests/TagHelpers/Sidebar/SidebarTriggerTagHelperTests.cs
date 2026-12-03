using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Sidebar;

public class SidebarTriggerTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenEmpty_RendersTriggerPartWrappingDefaultIconButton()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SidebarTriggerTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var part = html.QuerySelector("ui-sa-sidebar-trigger");
        var button = part?.QuerySelector("button[data-slot=sidebar-trigger]");
        await Assert.That(part).IsNotNull();
        await Assert.That(part?.HasAttribute("for")).IsFalse();
        await Assert.That(button).IsNotNull();
        await Assert.That(button?.GetAttribute("type")).IsEqualTo("button");
        await Assert.That(button?.GetAttribute("aria-label")).IsEqualTo("Toggle Sidebar");
        await Assert.That(button?.GetAttribute("aria-expanded")).IsEqualTo("true");
        await Assert.That(button?.GetAttribute("data-state")).IsEqualTo("open");
        await Assert.That(button?.HasAttribute("command")).IsFalse();
        await Assert.That(button?.HasAttribute("commandfor")).IsFalse();
        await Assert.That(button?.ClassList.Contains("sa-button-variant-ghost")).IsTrue();
        await Assert.That(button?.ClassList.Contains("sa-button-size-icon-sm")).IsTrue();
        await Assert.That(button?.ClassList.Contains("existing-class")).IsTrue();
        await Assert.That(button?.QuerySelector("svg")).IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_WhenForIsSet_RendersForOnWrapperOnly()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SidebarTriggerTagHelper(context.Icons) { For = "app-sidebar" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var part = html.QuerySelector("ui-sa-sidebar-trigger");
        var button = part?.QuerySelector("button");
        await Assert.That(part?.GetAttribute("for")).IsEqualTo("app-sidebar");
        await Assert.That(button?.HasAttribute("for")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithCustomContentAndAriaLabel_MovesAttributesToButton()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new SidebarTriggerTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<span class=\"custom-icon\">Menu</span>"),
            outputAttributes: [new TagHelperAttribute("aria-label", "Toggle navigation")]
        );

        // Assert
        var part = html.QuerySelector("ui-sa-sidebar-trigger");
        var button = part?.QuerySelector("button");
        await Assert.That(part?.HasAttribute("aria-label")).IsFalse();
        await Assert.That(button?.GetAttribute("aria-label")).IsEqualTo("Toggle navigation");
        await Assert.That(button?.QuerySelector(".custom-icon")?.TextContent).IsEqualTo("Menu");
    }

    [Test]
    public async Task ProcessAsync_InsideCollapsedWrapper_RendersAriaExpandedFalse()
    {
        // Arrange
        using var context = new RenderingContext();
        var wrapper = new SidebarWrapperTagHelper { Open = false };
        var trigger = new SidebarTriggerTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            wrapper,
            parent => TagHelperRenderer.RenderChildAsync(trigger, parent)
        );

        // Assert
        var button = html.QuerySelector("ui-sa-sidebar-trigger > button");
        await Assert.That(button?.GetAttribute("aria-expanded")).IsEqualTo("false");
        await Assert.That(button?.GetAttribute("data-state")).IsEqualTo("closed");
    }
}
