using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.AlertDialog;

public class AlertDialogTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithChildren_RendersThemInsideTheRoot()
    {
        // Arrange
        var sut = new AlertDialogTagHelper { Dismissible = false };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ =>
                Task.FromResult(
                    "<ui-alert-dialog-trigger><button>Open</button></ui-alert-dialog-trigger>"
                )
        );

        // Assert
        var root = html.QuerySelector("ui-alert-dialog");
        await Assert.That(root?.GetAttribute("dismissible")).IsEqualTo("false");
        await Assert
            .That(html.QuerySelector("ui-alert-dialog > ui-alert-dialog-trigger > button"))
            .IsNotNull();
        await Assert.That(html.QuerySelector("ui-alert-dialog-backdrop")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithPendingAnnouncement_WritesPendingAnnouncement()
    {
        // Arrange
        var sut = new AlertDialogTagHelper { PendingAnnouncement = "Deleting trip" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-alert-dialog")?.GetAttribute("pending-announcement"))
            .IsEqualTo("Deleting trip");
    }
}
