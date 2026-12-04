using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Popover;

public class PopoverPartsTagHelperTests
{
    [Test]
    public async Task ProcessAsync_TriggerWithAttributes_RendersUiPopoverTrigger()
    {
        // Arrange
        var sut = new PopoverTriggerTagHelper
        {
            For = "details-popover",
            Shortcut = "mod+i",
            Disabled = true,
            FocusableWhenDisabled = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<button>Details</button>")
        );

        // Assert
        var trigger = html.QuerySelector("ui-popover-trigger");
        await Assert.That(trigger?.GetAttribute("for")).IsEqualTo("details-popover");
        await Assert.That(trigger?.GetAttribute("shortcut")).IsEqualTo("mod+i");
        await Assert.That(trigger?.HasAttribute("disabled")).IsTrue();
        await Assert.That(trigger?.HasAttribute("focusable-when-disabled")).IsTrue();
        await Assert.That(html.QuerySelector("ui-popover-trigger > button")).IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_CloseWithFor_RendersUiPopoverClose()
    {
        // Arrange
        var sut = new PopoverCloseTagHelper { For = "details-popover" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<button>Done</button>")
        );

        // Assert
        var close = html.QuerySelector("ui-popover-close");
        await Assert.That(close?.GetAttribute("for")).IsEqualTo("details-popover");
        await Assert.That(html.QuerySelector("ui-popover-close > button")).IsNotNull();
    }

    [Test]
    public async Task ProcessAsync_Arrow_RendersUiPopoverArrow()
    {
        // Arrange
        var sut = new PopoverArrowTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var arrow = html.QuerySelector("ui-popover-arrow");
        await Assert.That(arrow?.ClassList.Contains("sa-popover-arrow")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_TitleAndDescription_RenderUiPopoverPartsWithOptionalAsChild()
    {
        // Arrange
        var title = new PopoverTitleTagHelper { AsChild = true };
        var description = new PopoverDescriptionTagHelper();

        // Act
        using var titleHtml = await TagHelperRenderer.RenderAsync(
            title,
            _ => Task.FromResult("<h3>Details</h3>")
        );
        using var descHtml = await TagHelperRenderer.RenderAsync(
            description,
            _ => Task.FromResult("Extra context.")
        );

        // Assert
        var titleEl = titleHtml.QuerySelector("ui-popover-title");
        await Assert.That(titleEl?.HasAttribute("as-child")).IsTrue();
        await Assert.That(titleEl?.ClassList.Contains("sa-popover-title")).IsTrue();

        var descEl = descHtml.QuerySelector("ui-popover-description");
        await Assert.That(descEl?.HasAttribute("as-child")).IsFalse();
        await Assert.That(descEl?.ClassList.Contains("sa-popover-description")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_Shortcut_RendersUiPopoverShortcut()
    {
        // Arrange
        var sut = new PopoverShortcutTagHelper { Shortcut = "mod+i" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var shortcut = html.QuerySelector("ui-popover-shortcut");
        await Assert.That(shortcut?.GetAttribute("shortcut")).IsEqualTo("mod+i");
        await Assert.That(shortcut?.ClassList.Contains("sa-popover-shortcut")).IsTrue();
    }
}
