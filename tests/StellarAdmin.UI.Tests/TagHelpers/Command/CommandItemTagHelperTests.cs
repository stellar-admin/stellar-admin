using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Command;

public class CommandItemTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenStateIsSet_WritesItOnUiSdkItem()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CommandItemTagHelper(context.Icons)
        {
            Value = "kyoto",
            Keywords = "japan",
            Label = "Kyoto",
            CommandPage = "kyoto-trips",
            Shortcut = "mod+k",
            Disabled = true,
            Checked = true,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var item = html.QuerySelector("ui-command-item");
        await Assert.That(item?.GetAttribute("value")).IsEqualTo("kyoto");
        await Assert.That(item?.GetAttribute("keywords")).IsEqualTo("japan");
        await Assert.That(item?.GetAttribute("label")).IsEqualTo("Kyoto");
        await Assert.That(item?.GetAttribute("page")).IsEqualTo("kyoto-trips");
        await Assert.That(item?.GetAttribute("shortcut")).IsEqualTo("mod+k");
        await Assert.That(item?.HasAttribute("disabled")).IsTrue();
        await Assert.That(item?.GetAttribute("data-checked")).IsEqualTo("true");
        await Assert.That(item?.HasAttribute("data-value")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WhenStateIsNotSet_OmitsStateAttributes()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = new CommandItemTagHelper(context.Icons);

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var item = html.QuerySelector("ui-command-item");
        await Assert.That(item?.HasAttribute("value")).IsFalse();
        await Assert.That(item?.HasAttribute("keywords")).IsFalse();
        await Assert.That(item?.HasAttribute("label")).IsFalse();
        await Assert.That(item?.HasAttribute("page")).IsFalse();
        await Assert.That(item?.HasAttribute("shortcut")).IsFalse();
        await Assert.That(item?.HasAttribute("disabled")).IsFalse();
        await Assert.That(item?.HasAttribute("data-checked")).IsFalse();
        await Assert.That(item?.QuerySelector(".sa-command-item-indicator")).IsNotNull();
    }
}
