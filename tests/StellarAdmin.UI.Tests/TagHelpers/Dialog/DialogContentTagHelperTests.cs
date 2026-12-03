using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Dialog;

public class DialogContentTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithUserClass_RendersHiddenContentWithBothClasses()
    {
        // Arrange
        var sut = new DialogContentTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var content = html.QuerySelector("ui-dialog-content");
        await Assert.That(content?.HasAttribute("hidden")).IsTrue();
        await Assert.That(content?.ClassName).IsEqualTo("sa-dialog-content existing-class");
    }
}
