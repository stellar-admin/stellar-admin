using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Tooltip;

public class TooltipContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersHiddenAboveCenteredWithDefaultOffset()
    {
        // Arrange
        var sut = new TooltipContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-tooltip-content");
        await Assert.That(content).IsNotNull();
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("top");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("center");
        await Assert.That(content?.GetAttribute("side-offset")).IsEqualTo("8");
        await Assert.That(content?.ClassList.Contains("sa-tooltip-content")).IsTrue();
        await Assert.That(content?.HasAttribute("align-offset")).IsFalse();
        await Assert.That(content?.HasAttribute("collision-padding")).IsFalse();
        await Assert.That(content?.HasAttribute("arrow-padding")).IsFalse();
        await Assert.That(content?.HasAttribute("anchor")).IsFalse();
        await Assert.That(content?.HasAttribute("container")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithPlacementAndOffsets_WritesAttributes()
    {
        // Arrange
        var sut = new TooltipContentTagHelper
        {
            Side = TooltipSide.Left,
            Align = TooltipAlign.End,
            SideOffset = 16,
            AlignOffset = 4,
            CollisionPadding = 12,
            ArrowPadding = 10,
            Anchor = "#field-row",
            Container = "#tooltips",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-tooltip-content");
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("left");
        await Assert.That(content?.GetAttribute("align")).IsEqualTo("end");
        await Assert.That(content?.GetAttribute("side-offset")).IsEqualTo("16");
        await Assert.That(content?.GetAttribute("align-offset")).IsEqualTo("4");
        await Assert.That(content?.GetAttribute("collision-padding")).IsEqualTo("12");
        await Assert.That(content?.GetAttribute("arrow-padding")).IsEqualTo("10");
        await Assert.That(content?.GetAttribute("anchor")).IsEqualTo("#field-row");
        await Assert.That(content?.GetAttribute("container")).IsEqualTo("#tooltips");
    }

    [Test]
    public async Task ProcessAsync_WithUserClass_AppendsToComponentClass()
    {
        // Arrange
        var sut = new TooltipContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-tooltip-content");
        await Assert.That(content?.ClassList.Contains("sa-tooltip-content")).IsTrue();
        await Assert.That(content?.ClassList.Contains("existing-class")).IsTrue();
    }
}
