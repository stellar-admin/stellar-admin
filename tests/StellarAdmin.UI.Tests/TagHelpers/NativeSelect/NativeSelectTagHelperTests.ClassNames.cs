using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.NativeSelect;

public partial class NativeSelectTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenClassNamesAreConfigured_AppliesClassesToExpectedElements()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new NativeSelectTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            ClassNames = new NativeSelectClassNames { Control = "select-control" },
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelectorAll(".select-control").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("div.sa-native-select-wrapper.select-control").Length)
            .IsEqualTo(1);
        await Assert.That(html.QuerySelectorAll(".existing-class").Length).IsEqualTo(1);
        await Assert
            .That(html.QuerySelectorAll("div.sa-native-select-wrapper.existing-class").Length)
            .IsEqualTo(1);
    }
}
