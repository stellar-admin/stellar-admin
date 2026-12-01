using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Dialog;

public class DialogTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithChildren_RendersThemInsideTheRoot()
    {
        // Arrange
        var sut = new DialogTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<ui-dialog-trigger><button>Open</button></ui-dialog-trigger>"),
            [new TagHelperAttribute("id", "trip-dialog")]
        );

        // Assert
        var root = html.QuerySelector("ui-dialog");
        await Assert.That(root?.Id).IsEqualTo("trip-dialog");
        await Assert.That(root?.GetAttribute("close-on-outside-press")).IsEqualTo("false");
        await Assert.That(root?.HasAttribute("hidden")).IsFalse();
        await Assert.That(html.QuerySelector("ui-dialog > ui-dialog-trigger > button")).IsNotNull();
        await Assert.That(html.QuerySelector("ui-dialog-backdrop")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WhenNotDismissible_WritesDismissibleFalse()
    {
        // Arrange
        var sut = new DialogTagHelper { Dismissible = false };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-dialog")?.GetAttribute("dismissible"))
            .IsEqualTo("false");
    }
}
