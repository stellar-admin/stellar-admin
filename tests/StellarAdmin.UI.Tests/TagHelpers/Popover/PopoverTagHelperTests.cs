using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Popover;

public class PopoverTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersUiPopoverRoot()
    {
        // Arrange
        var sut = new PopoverTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<ui-popover-trigger><button>Share</button></ui-popover-trigger>"),
            [new TagHelperAttribute("id", "share-popover")]
        );

        // Assert
        var root = html.QuerySelector("ui-popover");
        await Assert.That(root?.Id).IsEqualTo("share-popover");
        await Assert.That(root?.HasAttribute("open")).IsFalse();
        await Assert.That(root?.HasAttribute("modal")).IsFalse();
        await Assert.That(root?.HasAttribute("dismissible")).IsFalse();
        await Assert.That(root?.HasAttribute("open-on-hover")).IsFalse();
        await Assert.That(root?.HasAttribute("presentation")).IsFalse();
    }

    [Test]
    [Arguments(PopoverModal.NonModal, "false")]
    [Arguments(PopoverModal.TrapFocus, "trap-focus")]
    [Arguments(PopoverModal.Modal, "true")]
    public async Task ProcessAsync_WithModal_WritesExpectedModalAttribute(
        PopoverModal modal,
        string expected
    )
    {
        // Arrange
        var sut = new PopoverTagHelper { Modal = modal };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-popover")?.GetAttribute("modal"))
            .IsEqualTo(expected);
    }

    [Test]
    [Arguments(PopoverPresentation.Popover, "popover")]
    [Arguments(PopoverPresentation.Sheet, "sheet")]
    [Arguments(PopoverPresentation.Auto, "auto")]
    public async Task ProcessAsync_WithPresentation_WritesPresentationAttribute(
        PopoverPresentation presentation,
        string expected
    )
    {
        // Arrange
        var sut = new PopoverTagHelper { Presentation = presentation };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-popover")?.GetAttribute("presentation"))
            .IsEqualTo(expected);
    }

    [Test]
    public async Task ProcessAsync_WithHoverAndStateOptions_WritesAttributes()
    {
        // Arrange
        var sut = new PopoverTagHelper
        {
            Open = true,
            Dismissible = false,
            OpenOnHover = true,
            Delay = 200,
            CloseDelay = 150,
            Container = "#portal-host",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("ui-popover");
        await Assert.That(root?.HasAttribute("open")).IsTrue();
        await Assert.That(root?.GetAttribute("dismissible")).IsEqualTo("false");
        await Assert.That(root?.HasAttribute("open-on-hover")).IsTrue();
        await Assert.That(root?.GetAttribute("delay")).IsEqualTo("200");
        await Assert.That(root?.GetAttribute("close-delay")).IsEqualTo("150");
        await Assert.That(root?.GetAttribute("container")).IsEqualTo("#portal-host");
    }
}
