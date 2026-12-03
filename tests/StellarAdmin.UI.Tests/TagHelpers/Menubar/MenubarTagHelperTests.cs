using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Menubar;

public class MenubarTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithOptions_WritesThem()
    {
        // Arrange
        var sut = new MenubarTagHelper
        {
            Disabled = true,
            Loop = false,
            Modal = MenubarModal.Modal,
            Orientation = MenubarOrientation.Vertical,
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var menubar = html.QuerySelector("ui-menubar");
        await Assert.That(menubar?.HasAttribute("disabled")).IsTrue();
        await Assert.That(menubar?.GetAttribute("loop")).IsEqualTo("false");
        await Assert.That(menubar?.GetAttribute("modal")).IsEqualTo("true");
        await Assert.That(menubar?.GetAttribute("orientation")).IsEqualTo("vertical");
    }

    [Test]
    public async Task ProcessAsync_WithNoOptions_OmitsThem()
    {
        // Arrange
        var sut = new MenubarTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var menubar = html.QuerySelector("ui-menubar");
        await Assert.That(menubar?.ClassList).Contains("sa-menubar");
        await Assert.That(menubar?.HasAttribute("disabled")).IsFalse();
        await Assert.That(menubar?.HasAttribute("loop")).IsFalse();
        await Assert.That(menubar?.HasAttribute("modal")).IsFalse();
        await Assert.That(menubar?.HasAttribute("orientation")).IsFalse();
    }

    [Test]
    [Arguments(MenubarModal.Pointer, "pointer")]
    [Arguments(MenubarModal.Modal, "true")]
    [Arguments(MenubarModal.NonModal, "false")]
    public async Task ProcessAsync_WithModal_WritesUiSdkValue(MenubarModal modal, string expected)
    {
        // Arrange
        var sut = new MenubarTagHelper { Modal = modal };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert
            .That(html.QuerySelector("ui-menubar")?.GetAttribute("modal"))
            .IsEqualTo(expected);
    }

    [Test]
    public async Task ProcessAsync_WithMenuTrigger_RendersMenubarTrigger()
    {
        // Arrange
        var sut = new MenubarTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new MenuTriggerTagHelper { Variant = ButtonVariant.Default },
                    parent
                )
        );

        // Assert
        var button = html.QuerySelector("ui-menubar ui-menu-trigger > button");
        await Assert.That(button?.ClassList).Contains("sa-menubar-trigger");
        await Assert.That(button?.ClassList).DoesNotContain("sa-button");
    }

    [Test]
    public async Task ProcessAsync_WithMenuContent_AlignsContentWithBar()
    {
        // Arrange
        var sut = new MenubarTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(new MenuContentTagHelper(), parent)
        );

        // Assert
        var content = html.QuerySelector("ui-menu-content");
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("bottom");
        await Assert.That(content?.GetAttribute("align-offset")).IsEqualTo("-4");
    }

    [Test]
    public async Task ProcessAsync_WithVerticalOrientation_OpensContentBesideBar()
    {
        // Arrange
        var sut = new MenubarTagHelper { Orientation = MenubarOrientation.Vertical };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(new MenuContentTagHelper(), parent)
        );

        // Assert
        await Assert
            .That(html.QuerySelector("ui-menu-content")?.GetAttribute("side"))
            .IsEqualTo("right");
    }

    [Test]
    public async Task ProcessAsync_WithContentPlacement_KeepsIt()
    {
        // Arrange
        var sut = new MenubarTagHelper { Orientation = MenubarOrientation.Vertical };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async parent =>
                await TagHelperRenderer.RenderChildAsync(
                    new MenuContentTagHelper { AlignOffset = 0, Side = MenuSide.Left },
                    parent
                )
        );

        // Assert
        var content = html.QuerySelector("ui-menu-content");
        await Assert.That(content?.GetAttribute("side")).IsEqualTo("left");
        await Assert.That(content?.GetAttribute("align-offset")).IsEqualTo("0");
    }
}
