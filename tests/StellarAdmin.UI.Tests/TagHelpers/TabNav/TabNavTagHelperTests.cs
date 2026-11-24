using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.TabNav;

public class TabNavTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersNavWithTabsLook()
    {
        // Arrange
        var sut = new TabNavTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            outputAttributes:
            [
                new TagHelperAttribute("id", "scopes"),
                new TagHelperAttribute("aria-label", "Scopes"),
            ]
        );

        // Assert
        var nav = html.QuerySelector("nav#scopes");
        await Assert.That(nav?.GetAttribute("aria-label")).IsEqualTo("Scopes");
        await Assert.That(nav?.GetAttribute("data-slot")).IsEqualTo("tab-nav");
        await Assert.That(nav?.GetAttribute("data-orientation")).IsEqualTo("horizontal");
        await Assert.That(nav?.GetAttribute("data-variant")).IsEqualTo("default");
        await Assert.That(nav?.ClassList).Contains("sa-tabs-list");
        await Assert.That(nav?.ClassList).Contains("sa-tabs-list-variant-default");
        await Assert.That(nav?.ClassList).Contains("existing-class");
        await Assert.That(nav?.HasAttribute("role")).IsFalse();
        await Assert.That(html.QuerySelector("ui-tabs")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithLineVariantAndVertical_RendersThem()
    {
        // Arrange
        var sut = new TabNavTagHelper
        {
            Orientation = TabNavOrientation.Vertical,
            Variant = TabNavVariant.Line,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var nav = html.QuerySelector("nav");
        await Assert.That(nav?.GetAttribute("data-orientation")).IsEqualTo("vertical");
        await Assert.That(nav?.GetAttribute("data-variant")).IsEqualTo("line");
        await Assert.That(nav?.ClassList).Contains("sa-tabs-list-variant-line");
    }
}
