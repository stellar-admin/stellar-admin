using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using StellarAdmin.UI.Tests.Support;
using TUnit.Assertions.Enums;

namespace StellarAdmin.UI.Tests.TagHelpers.DataGrid;

public class DataGridColumnTagHelperTests
{
    [Test]
    public async Task ProcessAsync_WithEmptyValueAndEmptyText_ShowsEmptyText()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateColumn(context, new TemplateViewEngine());
        sut.Field = nameof(GridProduct.Name);
        sut.EmptyText = "Unnamed";

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct { Name = " " });

        // Assert
        await Assert.That(cells[0]).IsEqualTo("Unnamed");
    }

    [Test]
    public async Task ProcessAsync_WithEmptyValueAndNullDisplayText_ShowsNullDisplayText()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateColumn(context, new TemplateViewEngine());
        sut.Field = nameof(GridProduct.Notes);

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct());

        // Assert
        await Assert.That(cells[0]).IsEqualTo("No notes");
    }

    [Test]
    public async Task ProcessAsync_WithTemplate_RendersTemplateWithFieldMetadata()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateColumn(context, new TemplateViewEngine());
        sut.Field = nameof(GridProduct.Notes);
        sut.Template = "Notes";

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct { Notes = "Fragile" });

        // Assert
        await Assert.That(cells[0]).IsEqualTo("Notes:No notes:Fragile");
    }

    [Test]
    public async Task ProcessAsync_WithTemplateAndEmptyValue_SkipsTemplate()
    {
        // Arrange
        using var context = new RenderingContext();
        var viewEngine = new TemplateViewEngine();
        var sut = CreateColumn(context, viewEngine);
        sut.Field = nameof(GridProduct.Notes);
        sut.Template = "Notes";
        sut.EmptyText = "None";

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct());

        // Assert
        await Assert.That(cells[0]).IsEqualTo("None");
        await Assert.That(viewEngine.Renders).IsEqualTo(0);
    }

    [Test]
    public async Task ProcessAsync_WithTemplateRendersEmptyAndEmptyValue_RendersTemplate()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateColumn(context, new TemplateViewEngine());
        sut.Field = nameof(GridProduct.Notes);
        sut.Template = "Notes";
        sut.TemplateRendersEmpty = true;
        sut.EmptyText = "None";

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct());

        // Assert
        await Assert.That(cells[0]).IsEqualTo("Notes:No notes:");
    }

    [Test]
    public async Task ProcessAsync_WithTemplateRendersEmptyAndNoTemplate_ShowsEmptyText()
    {
        // Arrange
        using var context = new RenderingContext();
        var viewEngine = new TemplateViewEngine();
        var sut = CreateColumn(context, viewEngine);
        sut.Field = nameof(GridProduct.Notes);
        sut.TemplateRendersEmpty = true;

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct());

        // Assert
        await Assert.That(cells[0]).IsEqualTo("No notes");
        await Assert.That(viewEngine.Renders).IsEqualTo(0);
    }

    [Test]
    public async Task ProcessAsync_WithComputedFieldFor_ShowsTheValueOfEachRow()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateColumn(context, new TemplateViewEngine());
        sut.FieldFor =
            (Expression<Func<GridProduct, string>>)(
                product => product.Name + " (" + product.Notes + ")"
            );

        // Act
        var cells = await RenderCellsAsync(
            context,
            sut,
            new GridProduct { Name = "Tent", Notes = "Fragile" },
            new GridProduct { Name = "Map" }
        );

        // Assert
        await Assert
            .That(cells)
            .IsEquivalentTo(["Tent (Fragile)", "Map ()"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ProcessAsync_WithComputedFieldForThroughNull_ShowsEmptyText()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateColumn(context, new TemplateViewEngine());
        sut.FieldFor =
            (Expression<Func<GridProduct, string>>)(product => product.Notes!.ToUpperInvariant());
        sut.EmptyText = "None";

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct());

        // Assert
        await Assert.That(cells[0]).IsEqualTo("None");
    }

    [Test]
    public async Task ProcessAsync_WithComputedFieldForAndTemplate_RendersTemplateWithValue()
    {
        // Arrange
        using var context = new RenderingContext();
        var sut = CreateColumn(context, new TemplateViewEngine());
        sut.FieldFor =
            (Expression<Func<GridProduct, string>>)(product => product.Name.ToUpperInvariant());
        sut.Template = "Notes";

        // Act
        var cells = await RenderCellsAsync(context, sut, new GridProduct { Name = "Tent" });

        // Assert
        await Assert.That(cells[0]).IsEqualTo("::TENT");
    }

    [Test]
    public async Task ProcessAsync_WithPlainFieldColumns_SkipsPerRowChildContentReexecution()
    {
        // Arrange
        using var context = new RenderingContext();
        var viewEngine = new TemplateViewEngine();
        var nameColumn = CreateColumn(context, viewEngine);
        nameColumn.Field = nameof(GridProduct.Name);
        var notesColumn = CreateColumn(context, viewEngine);
        notesColumn.FieldFor = (Expression<Func<GridProduct, string?>>)(product => product.Notes);

        var grid = new DataGridTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Items = new[]
            {
                new GridProduct { Name = "Tent", Notes = "Fragile" },
                new GridProduct { Name = "Map" },
                new GridProduct { Name = "Rope", Notes = "Heavy" },
            },
        };
        var gridChildPasses = 0;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            grid,
            async gridContext =>
            {
                gridChildPasses++;
                return await TagHelperRenderer.RenderChildAsync(nameColumn, gridContext)
                    + await TagHelperRenderer.RenderChildAsync(notesColumn, gridContext);
            }
        );

        // Assert
        var cells = html.QuerySelectorAll("tbody td").Select(cell => cell.InnerHtml).ToArray();
        await Assert.That(gridChildPasses).IsEqualTo(1);
        await Assert
            .That(cells)
            .IsEquivalentTo(
                ["Tent", "Fragile", "Map", "No notes", "Rope", "Heavy"],
                CollectionOrdering.Matching
            );
    }

    [Test]
    public async Task ProcessAsync_WithItemTemplateAndPlainColumn_SkipsPlainColumnChildContentOnRowPasses()
    {
        // Arrange
        using var context = new RenderingContext();
        var viewEngine = new TemplateViewEngine();
        var nameColumn = CreateColumn(context, viewEngine);
        nameColumn.Field = nameof(GridProduct.Name);
        var customColumn = CreateColumn(context, viewEngine);
        customColumn.Title = "Custom";
        var itemTemplate = new DataGridItemTemplateTagHelper();

        var grid = new DataGridTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Items = new[]
            {
                new GridProduct { Name = "Tent" },
                new GridProduct { Name = "Map" },
            },
        };
        var plainColumnChildPasses = 0;

        // Act
        using var html = await TagHelperRenderer.RenderAsync(
            grid,
            async gridContext =>
            {
                var plain = await TagHelperRenderer.RenderChildAsync(
                    nameColumn,
                    gridContext,
                    _ =>
                    {
                        plainColumnChildPasses++;
                        return Task.FromResult("");
                    }
                );
                var custom = await TagHelperRenderer.RenderChildAsync(
                    customColumn,
                    gridContext,
                    columnContext =>
                        TagHelperRenderer.RenderChildAsync(
                            itemTemplate,
                            columnContext,
                            _ =>
                            {
                                var item = (GridProduct)
                                    context.ViewContext.ViewData[DataGridConsts.ItemKey]!;
                                return Task.FromResult($"<strong>{item.Name}</strong>");
                            }
                        )
                );
                return plain + custom;
            }
        );

        // Assert
        var cells = html.QuerySelectorAll("tbody td").Select(cell => cell.InnerHtml).ToArray();
        await Assert.That(plainColumnChildPasses).IsEqualTo(1);
        await Assert
            .That(cells)
            .IsEquivalentTo(
                ["Tent", "<strong>Tent</strong>", "Map", "<strong>Map</strong>"],
                CollectionOrdering.Matching
            );
    }

    private static DataGridColumnTagHelper CreateColumn(
        RenderingContext context,
        ICompositeViewEngine viewEngine
    ) => new(viewEngine, context.Metadata) { ViewContext = context.ViewContext };

    private static async Task<string[]> RenderCellsAsync(
        RenderingContext context,
        DataGridColumnTagHelper column,
        params GridProduct[] items
    )
    {
        var grid = new DataGridTagHelper(context.Generator, context.Icons)
        {
            ViewContext = context.ViewContext,
            Items = items,
        };
        using var html = await TagHelperRenderer.RenderAsync(
            grid,
            gridContext => TagHelperRenderer.RenderChildAsync(column, gridContext)
        );

        return html.QuerySelectorAll("tbody td").Select(cell => cell.InnerHtml).ToArray();
    }

    public sealed class GridProduct
    {
        public string Name { get; set; } = "";

        [DisplayFormat(NullDisplayText = "No notes")]
        public string? Notes { get; set; }
    }

    // Finds every template, which writes the property its metadata describes, the property's null
    // display text and the value
    private sealed class TemplateViewEngine : ICompositeViewEngine
    {
        public int Renders { get; private set; }

        public IReadOnlyList<IViewEngine> ViewEngines => [];

        public ViewEngineResult FindView(ActionContext context, string viewName, bool isMainPage) =>
            ViewEngineResult.Found(viewName, new TemplateView(this, viewName));

        public ViewEngineResult GetView(
            string? executingFilePath,
            string viewPath,
            bool isMainPage
        ) => ViewEngineResult.Found(viewPath, new TemplateView(this, viewPath));

        private sealed class TemplateView(TemplateViewEngine engine, string path) : IView
        {
            public string Path => path;

            public Task RenderAsync(ViewContext context)
            {
                engine.Renders++;
                var metadata = context.ViewData.ModelMetadata;
                return context.Writer.WriteAsync(
                    $"{metadata.PropertyName}:{metadata.NullDisplayText}:{context.ViewData.Model}"
                );
            }
        }
    }
}
