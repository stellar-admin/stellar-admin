using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenFilterIsNotSet_LeavesUiSdkFilter()
    {
        // Arrange
        var sut = new CommandTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var command = html.QuerySelector("ui-command");
        await Assert.That(command?.HasAttribute("filter")).IsFalse();
        await Assert.That(command?.HasAttribute("loop")).IsFalse();
        await Assert.That(command?.HasAttribute("auto-highlight")).IsFalse();
        await Assert.That(command?.HasAttribute("default-pages")).IsFalse();
        await Assert.That(command?.HasAttribute("default-query")).IsFalse();
        await Assert.That(command?.HasAttribute("default-value")).IsFalse();
        await Assert.That(command?.HasAttribute("pending-announcement")).IsFalse();
    }

    [Test]
    [Arguments(CommandFilter.Contains, "contains")]
    [Arguments(CommandFilter.StartsWith, "startsWith")]
    public async Task ProcessAsync_WhenFilterIsSet_WritesUiSdkFilter(
        CommandFilter filter,
        string expected
    )
    {
        // Arrange
        var sut = new CommandTagHelper { Filter = filter };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-command")?.GetAttribute("filter"))
            .IsEqualTo(expected);
    }

    [Test]
    public async Task ProcessAsync_WhenFilterIsFuzzy_LeavesUiSdkDefault()
    {
        // Arrange
        var sut = new CommandTagHelper { Filter = CommandFilter.Fuzzy };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("ui-command")?.HasAttribute("filter")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenStartingStateIsSet_WritesUiSdkDefaults()
    {
        // Arrange
        var sut = new CommandTagHelper
        {
            AutoHighlight = false,
            DefaultPages = "bookings,flights",
            DefaultQuery = "kyo",
            DefaultValue = "kyoto",
            PendingAnnouncement = "Still booking…",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var command = html.QuerySelector("ui-command");
        await Assert.That(command?.GetAttribute("auto-highlight")).IsEqualTo("false");
        await Assert.That(command?.GetAttribute("default-pages")).IsEqualTo("bookings,flights");
        await Assert.That(command?.GetAttribute("default-query")).IsEqualTo("kyo");
        await Assert.That(command?.GetAttribute("default-value")).IsEqualTo("kyoto");
        await Assert
            .That(command?.GetAttribute("pending-announcement"))
            .IsEqualTo("Still booking…");
    }

    [Test]
    public async Task ProcessAsync_WhenAutoHighlightIsTrue_LeavesUiSdkDefault()
    {
        // Arrange
        var sut = new CommandTagHelper { AutoHighlight = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-command")?.HasAttribute("auto-highlight"))
            .IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenFilterIsNone_TurnsOffUiSdkFilter()
    {
        // Arrange
        var sut = new CommandTagHelper { Filter = CommandFilter.None, Loop = false };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var command = html.QuerySelector("ui-command");
        await Assert.That(command?.GetAttribute("filter")).IsEqualTo("false");
        await Assert.That(command?.GetAttribute("loop")).IsEqualTo("false");
    }

    [Test]
    public async Task ProcessAsync_WhenInputAndListAreChildren_LinksInputToListAndLabel()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CommandTagHelper { Label = "Search trips" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new CommandInputTagHelper(context.Icons),
                    parent
                ) + await TagHelperRenderer.RenderChildAsync(new CommandListTagHelper(), parent)
        );

        // Assert
        var commandId = html.QuerySelector("ui-command")?.Id;
        var input = html.QuerySelector("ui-command-input > input");
        var list = html.QuerySelector("ui-command-list");
        var label = html.QuerySelector("label");
        await Assert.That(commandId).StartsWith("sa-command-");
        await Assert.That(input?.Id).IsEqualTo($"{commandId}-input");
        await Assert.That(list?.Id).IsEqualTo($"{commandId}-list");
        await Assert.That(label?.Id).IsEqualTo($"{commandId}-label");
        await Assert.That(label?.TextContent).IsEqualTo("Search trips");
        await Assert.That(input?.GetAttribute("aria-labelledby")).IsEqualTo(label?.Id);
    }

    [Test]
    public async Task ProcessAsync_WhenGroupHasTitle_RendersUiSdkGroupLabel()
    {
        // Arrange
        var sut = new CommandGroupTagHelper { Title = "Flights" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var label = html.QuerySelector("ui-command-group > ui-command-group-label");
        await Assert.That(label?.TextContent).IsEqualTo("Flights");
    }
}
