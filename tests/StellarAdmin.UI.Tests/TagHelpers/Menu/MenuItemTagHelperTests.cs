using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menu;

public class MenuItemTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithDefaults_RendersPlainMenuItem()
    {
        // Arrange
        var sut = new MenuItemTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var item = html.QuerySelector("ui-menu-item");
        await Assert.That(item?.HasAttribute("as-child")).IsFalse();
        await Assert.That(item?.ClassList).Contains("sa-menu-item");
        await Assert.That(item?.ClassList).Contains("existing-class");
        await Assert.That(html.QuerySelector("button")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithAsChild_KeepsChildAsItem()
    {
        // Arrange
        var sut = new MenuItemTagHelper { AsChild = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            _ => Task.FromResult("<a href=\"/trips\">Trips</a>")
        );

        // Assert
        var link = html.QuerySelector("ui-menu-item[as-child] > a");
        await Assert.That(link?.GetAttribute("href")).IsEqualTo("/trips");
    }

    [Test]
    public async Task ProcessAsync_WhenStateIsSet_RendersStateAttributes()
    {
        // Arrange
        var sut = new MenuItemTagHelper
        {
            CloseOnSelect = false,
            Disabled = true,
            Inset = true,
            Label = "Save",
            Shortcut = "mod+s",
            Value = "save",
            Variant = MenuItemVariant.Destructive,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var item = html.QuerySelector("ui-menu-item");
        await Assert.That(item?.GetAttribute("close-on-select")).IsEqualTo("false");
        await Assert.That(item?.HasAttribute("disabled")).IsTrue();
        await Assert.That(item?.GetAttribute("data-inset")).IsEqualTo("true");
        await Assert.That(item?.GetAttribute("label")).IsEqualTo("Save");
        await Assert.That(item?.GetAttribute("shortcut")).IsEqualTo("mod+s");
        await Assert.That(item?.GetAttribute("value")).IsEqualTo("save");
        await Assert.That(item?.HasAttribute("destructive")).IsTrue();
    }

    [Test]
    public async Task ProcessAsync_WhenStateIsNotSet_OmitsStateAttributes()
    {
        // Arrange
        var sut = new MenuItemTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var item = html.QuerySelector("ui-menu-item");
        await Assert.That(item?.HasAttribute("close-on-select")).IsFalse();
        await Assert.That(item?.HasAttribute("disabled")).IsFalse();
        await Assert.That(item?.HasAttribute("data-inset")).IsFalse();
        await Assert.That(item?.HasAttribute("label")).IsFalse();
        await Assert.That(item?.HasAttribute("shortcut")).IsFalse();
        await Assert.That(item?.HasAttribute("destructive")).IsFalse();
    }
}
