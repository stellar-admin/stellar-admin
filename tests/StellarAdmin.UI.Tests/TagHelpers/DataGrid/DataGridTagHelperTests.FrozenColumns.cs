using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Tests.Support;

namespace StellarAdmin.UI.Tests.TagHelpers.DataGrid;

public partial class DataGridTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithoutFrozenColumns_DoesNotEmitFrozenAttributesOrWrapper()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        var reference = CreateColumn(context, "Reference");
        var id = CreateColumn(context, "Id");

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async gridContext =>
                await TagHelperRenderer.RenderChildAsync(reference, gridContext)
                + await TagHelperRenderer.RenderChildAsync(id, gridContext)
        );

        // Assert
        await Assert.That(html.QuerySelector("ui-sa-table")).IsNull();
        await Assert.That(html.QuerySelector("table[data-has-frozen]")).IsNull();
        await Assert.That(html.QuerySelector("[data-frozen-emphasis]")).IsNull();
        await Assert.That(html.QuerySelector("[data-freeze]")).IsNull();
    }

    [Test]
    public async Task ProcessAsync_WithStartAndEndFrozenColumns_EmitsFreezeAttributesAndTableWrapper()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        var reference = CreateColumn(context, "Reference");
        reference.Freeze = DataGridColumnFreeze.Start;
        var middle = CreateColumn(context, "Id");
        middle.Title = "Middle";
        var actions = CreateColumn(context, "Id");
        actions.Title = "Actions";
        actions.Freeze = DataGridColumnFreeze.End;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async gridContext =>
                await TagHelperRenderer.RenderChildAsync(reference, gridContext)
                + await TagHelperRenderer.RenderChildAsync(middle, gridContext)
                + await TagHelperRenderer.RenderChildAsync(actions, gridContext)
        );

        // Assert
        var tableElement = html.QuerySelector("ui-sa-table");
        await Assert.That(tableElement).IsNotNull();
        await Assert.That(tableElement!.HasAttribute("data-frozen-columns")).IsTrue();

        var container = html.QuerySelector(".sa-table-container");
        await Assert.That(container!.GetAttribute("data-frozen-emphasis")).IsEqualTo("tinted");

        var table = html.QuerySelector("table.sa-table");
        await Assert.That(table!.HasAttribute("data-has-frozen")).IsTrue();

        var heads = html.QuerySelectorAll("thead > tr > th");
        await Assert.That(heads[0].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(heads[0].GetAttribute("data-freeze-edge")).IsEqualTo("start");
        await Assert.That(heads[0].HasAttribute("data-header-bottom")).IsTrue();
        await Assert.That(heads[1].HasAttribute("data-freeze")).IsFalse();
        await Assert.That(heads[2].GetAttribute("data-freeze")).IsEqualTo("end");
        await Assert.That(heads[2].GetAttribute("data-freeze-edge")).IsEqualTo("end");

        var cells = html.QuerySelectorAll("tbody > tr:first-child > td");
        await Assert.That(cells[0].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(cells[0].GetAttribute("data-freeze-edge")).IsEqualTo("start");
        await Assert.That(cells[1].HasAttribute("data-freeze")).IsFalse();
        await Assert.That(cells[2].GetAttribute("data-freeze")).IsEqualTo("end");
        await Assert.That(cells[2].GetAttribute("data-freeze-edge")).IsEqualTo("end");
    }

    [Test]
    public async Task ProcessAsync_WithFrozenColumnsOutOfOrder_PartitionsStartNoneEndPreservingRelativeOrder()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        var normalFirst = CreateColumn(context, "Id");
        normalFirst.Title = "Normal 1";
        var endFirst = CreateColumn(context, "Id");
        endFirst.Title = "End 1";
        endFirst.Freeze = DataGridColumnFreeze.End;
        var startFirst = CreateColumn(context, "Reference");
        startFirst.Title = "Start 1";
        startFirst.Freeze = DataGridColumnFreeze.Start;
        var normalSecond = CreateColumn(context, "Reference");
        normalSecond.Title = "Normal 2";
        var startSecond = CreateColumn(context, "Id");
        startSecond.Title = "Start 2";
        startSecond.Freeze = DataGridColumnFreeze.Start;
        var endSecond = CreateColumn(context, "Reference");
        endSecond.Title = "End 2";
        endSecond.Freeze = DataGridColumnFreeze.End;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async gridContext =>
                await TagHelperRenderer.RenderChildAsync(normalFirst, gridContext)
                + await TagHelperRenderer.RenderChildAsync(endFirst, gridContext)
                + await TagHelperRenderer.RenderChildAsync(startFirst, gridContext)
                + await TagHelperRenderer.RenderChildAsync(normalSecond, gridContext)
                + await TagHelperRenderer.RenderChildAsync(startSecond, gridContext)
                + await TagHelperRenderer.RenderChildAsync(endSecond, gridContext)
        );

        // Assert
        var heads = html.QuerySelectorAll("thead > tr > th");
        await Assert
            .That(heads.Select(h => h.TextContent).ToArray())
            .IsEquivalentTo(["Start 1", "Start 2", "Normal 1", "Normal 2", "End 1", "End 2"]);

        await Assert.That(heads[0].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(heads[0].HasAttribute("data-freeze-edge")).IsFalse();
        await Assert.That(heads[1].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(heads[1].GetAttribute("data-freeze-edge")).IsEqualTo("start");
        await Assert.That(heads[4].GetAttribute("data-freeze")).IsEqualTo("end");
        await Assert.That(heads[4].GetAttribute("data-freeze-edge")).IsEqualTo("end");
        await Assert.That(heads[5].GetAttribute("data-freeze")).IsEqualTo("end");
        await Assert.That(heads[5].HasAttribute("data-freeze-edge")).IsFalse();

        var firstRowCells = html.QuerySelectorAll("tbody > tr:first-child > td");
        await Assert
            .That(firstRowCells.Select(c => c.TextContent).ToArray())
            .IsEquivalentTo(["VG-24817", "24817", "24817", "VG-24817", "24817", "VG-24817"]);
    }

    [Test]
    public async Task ProcessAsync_WithRowsOnlyAndFrozenColumns_RendersRowsInPartitionedOrder()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, [Bookings[0]]);
        sut.RowsOnly = true;
        var normal = CreateColumn(context, "Id");
        normal.Title = "Id";
        var start = CreateColumn(context, "Reference");
        start.Title = "Ref";
        start.Freeze = DataGridColumnFreeze.Start;

        // Act
        using var html = await TagHelperRenderer.RenderInTableBodyAsync(
            sut,
            async gridContext =>
                await TagHelperRenderer.RenderChildAsync(normal, gridContext)
                + await TagHelperRenderer.RenderChildAsync(start, gridContext)
        );

        // Assert
        var cells = html.QuerySelectorAll("tbody > tr > td");
        await Assert
            .That(cells.Select(c => c.TextContent).ToArray())
            .IsEquivalentTo(["VG-24817", "24817"]);
        await Assert.That(cells[0].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(cells[0].GetAttribute("data-freeze-edge")).IsEqualTo("start");
        await Assert.That(cells[1].HasAttribute("data-freeze")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithStartFrozenColumnAndAuxiliaryStartColumns_AutoFreezesSelectionAndStartToggle()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        sut.KeyField = "Id";
        var selection = new DataGridSelectionTagHelper();
        var rowDetail = new DataGridRowDetailTagHelper { Toggle = DataGridRowDetailToggle.Start };
        var reference = CreateColumn(context, "Reference");
        reference.Freeze = DataGridColumnFreeze.Start;
        var id = CreateColumn(context, "Id");

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async gridContext =>
                await TagHelperRenderer.RenderChildAsync(selection, gridContext)
                + await TagHelperRenderer.RenderChildAsync(reference, gridContext)
                + await TagHelperRenderer.RenderChildAsync(id, gridContext)
                + await RowDetailChildren(rowDetail)(gridContext)
        );

        // Assert
        var heads = html.QuerySelectorAll("thead > tr > th");
        await Assert.That(heads[0].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(heads[0].HasAttribute("data-freeze-edge")).IsFalse();
        await Assert.That(heads[1].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(heads[1].HasAttribute("data-freeze-edge")).IsFalse();
        await Assert.That(heads[2].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(heads[2].GetAttribute("data-freeze-edge")).IsEqualTo("start");
        await Assert.That(heads[3].HasAttribute("data-freeze")).IsFalse();

        var cells = html.QuerySelectorAll("tbody > tr:first-child > td");
        await Assert.That(cells[0].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(cells[1].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(cells[2].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(cells[2].GetAttribute("data-freeze-edge")).IsEqualTo("start");
        await Assert.That(cells[3].HasAttribute("data-freeze")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithEndFrozenColumnAndEndToggle_AutoFreezesEndToggleAndLeavesStartSelectionUnfrozen()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        sut.KeyField = "Id";
        var selection = new DataGridSelectionTagHelper();
        var rowDetail = new DataGridRowDetailTagHelper { Toggle = DataGridRowDetailToggle.End };
        var reference = CreateColumn(context, "Reference");
        var id = CreateColumn(context, "Id");
        id.Freeze = DataGridColumnFreeze.End;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async gridContext =>
                await TagHelperRenderer.RenderChildAsync(selection, gridContext)
                + await TagHelperRenderer.RenderChildAsync(reference, gridContext)
                + await TagHelperRenderer.RenderChildAsync(id, gridContext)
                + await RowDetailChildren(rowDetail)(gridContext)
        );

        // Assert
        var heads = html.QuerySelectorAll("thead > tr > th");
        await Assert.That(heads[0].HasAttribute("data-freeze")).IsFalse();
        await Assert.That(heads[1].HasAttribute("data-freeze")).IsFalse();
        await Assert.That(heads[2].GetAttribute("data-freeze")).IsEqualTo("end");
        await Assert.That(heads[2].GetAttribute("data-freeze-edge")).IsEqualTo("end");
        await Assert.That(heads[3].GetAttribute("data-freeze")).IsEqualTo("end");
        await Assert.That(heads[3].HasAttribute("data-freeze-edge")).IsFalse();
    }

    [Test]
    public async Task ProcessAsync_WithFrozenTopLevelColumnGroup_FreezesGroupHeaderAndChildColumns()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        var normal = CreateColumn(context, "Id");
        normal.Title = "Normal";
        var group = new DataGridColumnGroupTagHelper
        {
            Title = "Identity",
            Freeze = DataGridColumnFreeze.Start,
        };
        var reference = CreateColumn(context, "Reference");
        var id = CreateColumn(context, "Id");

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            async gridContext =>
                await TagHelperRenderer.RenderChildAsync(normal, gridContext)
                + await TagHelperRenderer.RenderChildAsync(
                    group,
                    gridContext,
                    async innerContext =>
                        await TagHelperRenderer.RenderChildAsync(reference, innerContext)
                        + await TagHelperRenderer.RenderChildAsync(id, innerContext)
                )
        );

        // Assert
        var headerRows = html.QuerySelectorAll("thead > tr");
        await Assert.That(headerRows.Length).IsEqualTo(2);

        var groupHead = headerRows[0].Children[0];
        await Assert.That(groupHead.TextContent).IsEqualTo("Identity");
        await Assert.That(groupHead.GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(groupHead.GetAttribute("data-freeze-edge")).IsEqualTo("start");

        var normalHead = headerRows[0].Children[1];
        await Assert.That(normalHead.TextContent).IsEqualTo("Normal");
        await Assert.That(normalHead.HasAttribute("data-freeze")).IsFalse();
        await Assert.That(normalHead.HasAttribute("data-header-bottom")).IsTrue();

        var leafHeads = headerRows[1].Children;
        await Assert.That(leafHeads[0].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(leafHeads[0].HasAttribute("data-freeze-edge")).IsFalse();
        await Assert.That(leafHeads[1].GetAttribute("data-freeze")).IsEqualTo("start");
        await Assert.That(leafHeads[1].GetAttribute("data-freeze-edge")).IsEqualTo("start");
    }

    [Test]
    public async Task ProcessAsync_WithFreezeOnColumnInsideGroup_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        var group = new DataGridColumnGroupTagHelper { Title = "Identity" };
        var reference = CreateColumn(context, "Reference");
        reference.Freeze = DataGridColumnFreeze.Start;

        // Act & Assert
        await Assert
            .That(async () =>
                await TagHelperRenderer.RenderAsync(
                    sut,
                    gridContext =>
                        TagHelperRenderer.RenderChildAsync(
                            group,
                            gridContext,
                            innerContext => TagHelperRenderer.RenderChildAsync(reference, innerContext)
                        )
                )
            )
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_WithFreezeOnNestedColumnGroup_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateGrid(context, Bookings);
        var outer = new DataGridColumnGroupTagHelper { Title = "Outer" };
        var inner = new DataGridColumnGroupTagHelper
        {
            Title = "Inner",
            Freeze = DataGridColumnFreeze.Start,
        };
        var reference = CreateColumn(context, "Reference");

        // Act & Assert
        await Assert
            .That(async () =>
                await TagHelperRenderer.RenderAsync(
                    sut,
                    gridContext =>
                        TagHelperRenderer.RenderChildAsync(
                            outer,
                            gridContext,
                            outerContext =>
                                TagHelperRenderer.RenderChildAsync(
                                    inner,
                                    outerContext,
                                    innerContext =>
                                        TagHelperRenderer.RenderChildAsync(reference, innerContext)
                                )
                        )
                )
            )
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task ProcessAsync_WithConfiguredDataGridOptions_UsesConfiguredFrozenEmphasis()
    {
        // Arrange
        using var context = new RenderingContext();
        var options = Options.Create(
            new StellarAdminDataGridOptions { FrozenEmphasis = DataGridFrozenEmphasis.Line }
        );
        var sut = new DataGridTagHelper(context.Generator, context.Icons, options)
        {
            ViewContext = context.ViewContext,
            Items = Bookings,
        };
        var reference = CreateColumn(context, "Reference");
        reference.Freeze = DataGridColumnFreeze.Start;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            gridContext => TagHelperRenderer.RenderChildAsync(reference, gridContext)
        );

        // Assert
        var container = html.QuerySelector(".sa-table-container");
        await Assert.That(container!.GetAttribute("data-frozen-emphasis")).IsEqualTo("line");
    }

    [Test]
    public async Task ProcessAsync_WithGridFrozenEmphasisAttribute_OverridesConfiguredDefault()
    {
        // Arrange
        using var context = new RenderingContext();
        var options = Options.Create(
            new StellarAdminDataGridOptions { FrozenEmphasis = DataGridFrozenEmphasis.Tinted }
        );
        var sut = new DataGridTagHelper(context.Generator, context.Icons, options)
        {
            ViewContext = context.ViewContext,
            Items = Bookings,
            FrozenEmphasis = DataGridFrozenEmphasis.Line,
        };
        var reference = CreateColumn(context, "Reference");
        reference.Freeze = DataGridColumnFreeze.Start;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            sut,
            gridContext => TagHelperRenderer.RenderChildAsync(reference, gridContext)
        );

        // Assert
        var container = html.QuerySelector(".sa-table-container");
        await Assert.That(container!.GetAttribute("data-frozen-emphasis")).IsEqualTo("line");
    }
}
