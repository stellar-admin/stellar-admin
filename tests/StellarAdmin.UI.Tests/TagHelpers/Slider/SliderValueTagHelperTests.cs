using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Slider;

public class SliderValueTagHelperTests
{
    [Test]
    public async Task Process_InsideSlider_RendersEmptyUiSdkValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var slider = new SliderTagHelper(context.Generator) { ViewContext = context.ViewContext };
        var sut = new SliderValueTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            slider,
            parent => TagHelperRenderer.RenderChildAsync(sut, parent)
        );

        // Assert
        var value = html.QuerySelector("ui-slider-value");
        await Assert.That(value?.ClassList).Contains("sa-slider-value");
        await Assert.That(value?.TextContent).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task Process_OutsideSlider_ThrowsInvalidOperationException()
    {
        // Arrange
        var sut = new SliderValueTagHelper();

        // Act
        var render = async () => await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(render).Throws<InvalidOperationException>();
    }
}
