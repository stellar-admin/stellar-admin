using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Popover;

public class PopoverContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersHiddenBottomCenterPanel()
    {
        // Arrange
        var sut = new PopoverContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-popover-content");
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("bottom");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("center");
        await Assert.That(content?.GetAttribute("side-offset")).IsEqualTo("8");
        await Assert.That(content?.ClassList.Contains("sa-popover-content")).IsTrue();
    }

    [Test]
    [Arguments(PopoverSide.Top, PopoverAlign.Start, "top", "start")]
    [Arguments(PopoverSide.Right, PopoverAlign.Center, "right", "center")]
    [Arguments(PopoverSide.Bottom, PopoverAlign.End, "bottom", "end")]
    [Arguments(PopoverSide.Left, PopoverAlign.Start, "left", "start")]
    public async Task ProcessAsync_WithSideAndAlign_WritesPlacementAttributes(
        PopoverSide side,
        PopoverAlign align,
        string expectedSide,
        string expectedAlign
    )
    {
        // Arrange
        var sut = new PopoverContentTagHelper { Side = side, Align = align };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-popover-content");
        await Assert.That(content?.GetAttribute("side")).IsEqualTo(expectedSide);
        await Assert.That(content?.GetAttribute("align")).IsEqualTo(expectedAlign);
    }

    [Test]
    public async Task ProcessAsync_WithOffsetsAnchorFocusAndKeepMounted_WritesAttributes()
    {
        // Arrange
        var sut = new PopoverContentTagHelper
        {
            SideOffset = 16,
            AlignOffset = -8,
            CollisionPadding = 12,
            ArrowPadding = 10,
            Anchor = "#search-input",
            Container = "#popover-host",
            InitialFocus = "[data-autofocus]",
            FinalFocus = "none",
            KeepMounted = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-popover-content");
        await Assert.That(content?.GetAttribute("side-offset")).IsEqualTo("16");
        await Assert.That(content?.GetAttribute("align-offset")).IsEqualTo("-8");
        await Assert.That(content?.GetAttribute("collision-padding")).IsEqualTo("12");
        await Assert.That(content?.GetAttribute("arrow-padding")).IsEqualTo("10");
        await Assert.That(content?.GetAttribute("anchor")).IsEqualTo("#search-input");
        await Assert.That(content?.GetAttribute("container")).IsEqualTo("#popover-host");
        await Assert.That(content?.GetAttribute("initial-focus")).IsEqualTo("[data-autofocus]");
        await Assert.That(content?.GetAttribute("final-focus")).IsEqualTo("none");
        await Assert.That(content?.HasAttribute("keep-mounted")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenInline_WritesInlineAndOmitsDefaultPlacement()
    {
        // Arrange
        var sut = new PopoverContentTagHelper { Inline = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-popover-content");
        await Assert.That(content?.HasAttribute("inline")).IsTrue();
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.HasAttribute("side")).IsFalse();
        await Assert.That(content?.HasAttribute("align")).IsFalse();
        await Assert.That(content?.HasAttribute("side-offset")).IsFalse();
    }
}
