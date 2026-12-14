using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Layout;

public class PageContainerTagHelperTests
{
    [Test]
    public async Task Process_WhenWidthIsNotSet_RendersFullWidth()
    {
        // Arrange
        var sut = new PageContainerTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var container = html.QuerySelector("[data-slot='page-container']");
        await Assert.That(container).IsNotNull();
        await Assert.That(container!.GetAttribute("data-width")).IsEqualTo("full");
    }

    [Test]
    [Arguments(PageContainerWidth.Small, "small")]
    [Arguments(PageContainerWidth.Medium, "medium")]
    [Arguments(PageContainerWidth.Large, "large")]
    [Arguments(PageContainerWidth.ExtraLarge, "extra-large")]
    [Arguments(PageContainerWidth.Full, "full")]
    public async Task Process_WhenWidthIsSet_RendersMatchingDataWidthAttribute(
        PageContainerWidth width,
        string expected
    )
    {
        // Arrange
        var sut = new PageContainerTagHelper { Width = width };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var container = html.QuerySelector("[data-slot='page-container']");
        await Assert.That(container).IsNotNull();
        await Assert.That(container!.GetAttribute("data-width")).IsEqualTo(expected);
    }
}
