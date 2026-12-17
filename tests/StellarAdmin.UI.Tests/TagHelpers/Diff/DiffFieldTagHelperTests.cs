using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Diff;

public class DiffFieldTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithBeforeAndAfterAttributes_InfersModifiedAndRendersValues()
    {
        // Arrange
        var sut = new DiffFieldTagHelper
        {
            Label = "Base Price",
            Meta = "basePrice",
            Before = "$2,490.00",
            After = "$2,890.00",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var field = html.QuerySelector("[data-slot='diff-field']");
        await Assert.That(field?.GetAttribute("data-change")).IsEqualTo("modified");
        await Assert.That(html.QuerySelector(".sa-diff-label-name")?.TextContent).IsEqualTo("Base Price");
        await Assert.That(html.QuerySelector(".sa-diff-label-meta")?.TextContent).IsEqualTo("basePrice");
        await Assert.That(html.QuerySelector("[data-slot='diff-before']")?.TextContent).IsEqualTo("$2,490.00");
        await Assert.That(html.QuerySelector("[data-slot='diff-after']")?.TextContent).IsEqualTo("$2,890.00");
        await Assert.That(html.QuerySelector("[data-slot='diff-arrow']")?.TextContent).IsEqualTo("→");
    }

    [Test]
    public async Task ProcessAsync_WithBeforeAndAfterChildTags_RendersRichMarkup()
    {
        // Arrange
        var sut = new DiffFieldTagHelper { Label = "Status" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async ctx =>
                string.Concat(
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffBeforeTagHelper(),
                        ctx,
                        _ => Task.FromResult("<span class=\"badge\">Draft</span>")
                    ),
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffAfterTagHelper(),
                        ctx,
                        _ => Task.FromResult("<span class=\"badge\">Published</span>")
                    )
                )
        );

        // Assert
        var field = html.QuerySelector("[data-slot='diff-field']");
        await Assert.That(field?.GetAttribute("data-change")).IsEqualTo("modified");
        await Assert.That(html.QuerySelector("[data-slot='diff-before'] .badge")?.TextContent).IsEqualTo("Draft");
        await Assert.That(html.QuerySelector("[data-slot='diff-after'] .badge")?.TextContent).IsEqualTo("Published");
    }

    [Test]
    public async Task ProcessAsync_WithOnlyAfterValue_InfersAddedAndRendersEmptyPlaceholderInBefore()
    {
        // Arrange
        var sut = new DiffFieldTagHelper
        {
            Label = "Promo Code",
            After = "WINTER26",
            EmptyText = "None",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var field = html.QuerySelector("[data-slot='diff-field']");
        await Assert.That(field?.GetAttribute("data-change")).IsEqualTo("added");
        await Assert.That(html.QuerySelector("[data-slot='diff-before'] .sa-diff-empty")?.TextContent).IsEqualTo("None");
        await Assert.That(html.QuerySelector("[data-slot='diff-after']")?.TextContent).IsEqualTo("WINTER26");
    }

    [Test]
    public async Task ProcessAsync_WithOnlyBeforeValue_InfersRemovedAndRendersEmptyPlaceholderInAfter()
    {
        // Arrange
        var sut = new DiffFieldTagHelper { Label = "Legacy Tag", Before = "archived" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var field = html.QuerySelector("[data-slot='diff-field']");
        await Assert.That(field?.GetAttribute("data-change")).IsEqualTo("removed");
        await Assert.That(html.QuerySelector("[data-slot='diff-before']")?.TextContent).IsEqualTo("archived");
        await Assert.That(html.QuerySelector("[data-slot='diff-after'] .sa-diff-empty")?.TextContent).IsEqualTo("Empty");
    }

    [Test]
    public async Task ProcessAsync_WithEqualBeforeAndAfterAttributes_InfersUnchangedAndRendersSameSlot()
    {
        // Arrange
        var sut = new DiffFieldTagHelper
        {
            Label = "Country",
            Before = "Norway",
            After = "Norway",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var field = html.QuerySelector("[data-slot='diff-field']");
        await Assert.That(field?.GetAttribute("data-change")).IsEqualTo("unchanged");
        await Assert.That(html.QuerySelector("[data-slot='diff-same']")?.TextContent).IsEqualTo("Norway");
        await Assert.That(html.QuerySelector("[data-slot='diff-before']")).IsNull();
        await Assert.That(html.QuerySelector("[data-slot='diff-after']")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithEqualBeforeAndAfterChildTags_InfersUnchangedAndRendersSameSlot()
    {
        // Arrange
        var sut = new DiffFieldTagHelper { Label = "Status" };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async ctx =>
                string.Concat(
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffBeforeTagHelper(),
                        ctx,
                        _ => Task.FromResult("<span class=\"badge\">Published</span>")
                    ),
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffAfterTagHelper(),
                        ctx,
                        _ => Task.FromResult(" <span class=\"badge\">Published</span> ")
                    )
                )
        );

        // Assert
        var field = html.QuerySelector("[data-slot='diff-field']");
        await Assert.That(field?.GetAttribute("data-change")).IsEqualTo("unchanged");
        await Assert.That(html.QuerySelector("[data-slot='diff-same'] .badge")?.TextContent).IsEqualTo("Published");
        await Assert.That(html.QuerySelector("[data-slot='diff-before']")).IsNull();
        await Assert.That(html.QuerySelector("[data-slot='diff-after']")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithExplicitUnchangedAndSingleSide_RendersSameSlot()
    {
        // Arrange
        var sut = new DiffFieldTagHelper
        {
            Label = "Currency",
            Change = DiffChange.Unchanged,
            After = "USD",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var field = html.QuerySelector("[data-slot='diff-field']");
        await Assert.That(field?.GetAttribute("data-change")).IsEqualTo("unchanged");
        await Assert.That(html.QuerySelector("[data-slot='diff-same']")?.TextContent).IsEqualTo("USD");
    }

    [Test]
    public async Task ProcessAsync_WhenBeforeAttributeAndChildAreBothSet_Throws()
    {
        // Arrange
        var sut = new DiffFieldTagHelper { Label = "Title", Before = "Old" };

        // Act & Assert
        await Assert.That(async () =>
            await TagHelperRenderer.RenderAsync(
                sut,
                async ctx =>
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffBeforeTagHelper(),
                        ctx,
                        _ => Task.FromResult("Also Old")
                    )
            )
        ).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_WhenAfterAttributeAndChildAreBothSet_Throws()
    {
        // Arrange
        var sut = new DiffFieldTagHelper { Label = "Title", After = "New" };

        // Act & Assert
        await Assert.That(async () =>
            await TagHelperRenderer.RenderAsync(
                sut,
                async ctx =>
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffAfterTagHelper(),
                        ctx,
                        _ => Task.FromResult("Also New")
                    )
            )
        ).Throws<InvalidOperationException>();
    }
}
