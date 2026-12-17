using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.Diff;

public class DiffTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WhenOptionsAreOmitted_RendersUpdateSplitDefaults()
    {
        // Arrange
        var sut = new DiffTagHelper();

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var root = html.QuerySelector("[data-slot='diff']");
        await Assert.That(root?.GetAttribute("data-operation")).IsEqualTo("update");
        await Assert.That(root?.GetAttribute("data-view")).IsEqualTo("split");
        await Assert.That(root?.GetAttribute("data-show-unchanged")).IsEqualTo("false");
        await Assert.That(root?.ClassName).IsEqualTo("sa-diff existing-class");

        var colHeaders = html.QuerySelectorAll("[data-slot='diff-col-head'] > div")
            .Select(el => el.TextContent)
            .ToArray();
        await Assert.That(colHeaders).IsEquivalentTo(["Field", "Before", "After"]);

        var viewButtons = html.QuerySelectorAll("[data-slot='diff-view-btn']");
        await Assert.That(viewButtons.Length).IsEqualTo(3);
        await Assert.That(viewButtons[0].GetAttribute("aria-pressed")).IsEqualTo("true");
        await Assert.That(viewButtons[1].GetAttribute("aria-pressed")).IsEqualTo("false");
        await Assert.That(viewButtons[2].GetAttribute("aria-pressed")).IsEqualTo("false");
    }

    [Test]
    public async Task ProcessAsync_WithChildFields_ComputesSummaryCountsAndUnchangedToggle()
    {
        // Arrange
        var sut = new DiffTagHelper { View = DiffView.Unified, ShowUnchanged = true };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async ctx =>
                string.Concat(
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffFieldTagHelper { Label = "Price", Before = "$10", After = "$12" },
                        ctx
                    ),
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffFieldTagHelper { Label = "Promo", After = "SUMMER" },
                        ctx
                    ),
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffFieldTagHelper { Label = "LegacyCode", Before = "OLD-1" },
                        ctx
                    ),
                    await TagHelperRenderer.RenderChildAsync(
                        new DiffFieldTagHelper { Label = "SKU", Before = "SKU-1", After = "SKU-1" },
                        ctx
                    )
                )
        );

        // Assert
        var root = html.QuerySelector("[data-slot='diff']");
        await Assert.That(root?.GetAttribute("data-view")).IsEqualTo("unified");
        await Assert.That(root?.GetAttribute("data-show-unchanged")).IsEqualTo("true");

        var stats = html.QuerySelectorAll("[data-slot='diff-stat']")
            .Select(el => (el.GetAttribute("data-change") ?? string.Empty, el.TextContent.Trim()))
            .ToArray();
        await Assert.That(stats).IsEquivalentTo(
            [("modified", "1 modified"), ("added", "1 added"), ("removed", "1 removed")]
        );

        var toggle = html.QuerySelector("[data-slot='diff-unchanged-toggle']");
        await Assert.That(toggle).IsNotNull();
        await Assert.That(toggle?.HasAttribute("checked")).IsTrue();
        await Assert.That(html.QuerySelector("[data-slot='diff-toggle']")?.TextContent)
            .Contains("Show unchanged (1)");
    }

    [Test]
    public async Task ProcessAsync_WhenCreateOperation_OmitsColumnHeadersAndViewSwitcher()
    {
        // Arrange
        var sut = new DiffTagHelper { Operation = DiffOperation.Create };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async ctx =>
                await TagHelperRenderer.RenderChildAsync(
                    new DiffFieldTagHelper { Label = "Name", After = "Lofoten" },
                    ctx
                )
        );

        // Assert
        var root = html.QuerySelector("[data-slot='diff']");
        await Assert.That(root?.GetAttribute("data-operation")).IsEqualTo("create");
        await Assert.That(html.QuerySelector("[data-slot='diff-col-head']")).IsNull();
        await Assert.That(html.QuerySelector("[data-slot='diff-switcher']")).IsNull();

        var stat = html.QuerySelector("[data-slot='diff-stat']");
        await Assert.That(stat?.GetAttribute("data-change")).IsEqualTo("added");
        await Assert.That(stat?.TextContent.Trim()).IsEqualTo("1 field added");
    }

    [Test]
    public async Task ProcessAsync_WhenDeleteOperation_RendersRemovedSummaryAndSingleColumn()
    {
        // Arrange
        var sut = new DiffTagHelper
        {
            Operation = DiffOperation.Delete,
            Summary = "Delete Destination #108",
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async ctx =>
                await TagHelperRenderer.RenderChildAsync(
                    new DiffFieldTagHelper { Label = "Name", Before = "Atacama" },
                    ctx
                )
        );

        // Assert
        var root = html.QuerySelector("[data-slot='diff']");
        await Assert.That(root?.GetAttribute("data-operation")).IsEqualTo("delete");
        await Assert.That(html.QuerySelector("[data-slot='diff-col-head']")).IsNull();
        await Assert.That(html.QuerySelector("[data-slot='diff-switcher']")).IsNull();

        var stat = html.QuerySelector("[data-slot='diff-stat']");
        await Assert.That(stat?.GetAttribute("data-change")).IsEqualTo("removed");
        await Assert.That(stat?.TextContent.Trim()).IsEqualTo("Delete Destination #108");
    }

    [Test]
    public async Task ProcessAsync_WhenShowToolbarIsFalse_OmitsHeaderAndScript()
    {
        // Arrange
        var sut = new DiffTagHelper
        {
            ShowToolbar = false,
            ViewContext = new ViewContext { HttpContext = new DefaultHttpContext() },
        };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        await Assert.That(html.QuerySelector("[data-slot='diff-header']")).IsNull();
        await Assert.That(html.QuerySelector("script[type='module']")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithInteractiveToolbar_EmitsDiffModuleScriptOnce()
    {
        // Arrange
        var viewContext = new ViewContext { HttpContext = new DefaultHttpContext() };
        var sut = new DiffTagHelper { ViewContext = viewContext };

        // Act
        using var html = await TagHelperRenderer.RenderAsync(sut);

        // Assert
        var script = html.QuerySelector("script[type='module']");
        await Assert.That(script?.GetAttribute("src")).IsEqualTo("/_content/StellarAdmin.UI/js/diff.js");
    }
}
