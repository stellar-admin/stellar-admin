using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Options;
using StellarAdmin.UI;

namespace StellarAdmin.Tests.Resources.Options;

public class ResourceFrozenColumnsTests
{
    [Test]
    public async Task RowActions_Freeze_DefaultsToTrue()
    {
        // Arrange
        var options = CreateTableOptions(table =>
            table.Columns(columns => columns.Add(product => product.Name))
        );

        // Act
        var table = options.Index.RecordTables.Single();

        // Assert
        await Assert.That(table.RowActions.Freeze).IsTrue();
    }

    [Test]
    public async Task RowActions_Freeze_CanOptOut()
    {
        // Arrange
        var options = CreateTableOptions(table =>
        {
            table.Columns(columns => columns.Add(product => product.Name));
            table.RowActions(actions => actions.Freeze = false);
        });

        // Act
        var table = options.Index.RecordTables.Single();

        // Assert
        await Assert.That(table.RowActions.Freeze).IsFalse();
    }

    [Test]
    public async Task ColumnAndGroup_Freeze_SetsOptions()
    {
        // Arrange
        var options = CreateTableOptions(table =>
            table.Columns(columns =>
            {
                columns.Add(product => product.Id, c => c.Freeze = DataGridColumnFreeze.Start);
                columns.AddGroup(
                    "Pricing",
                    group =>
                    {
                        group.Freeze = DataGridColumnFreeze.End;
                        group.Add(product => product.Price);
                    }
                );
            })
        );

        // Act
        var table = options.Index.RecordTables.Single();

        // Assert
        await Assert.That(table.Columns[0].Freeze).IsEqualTo(DataGridColumnFreeze.Start);
        await Assert.That(table.Columns[1].Freeze).IsEqualTo(DataGridColumnFreeze.None);
        await Assert.That(table.Columns[1].Group!.Freeze).IsEqualTo(DataGridColumnFreeze.End);
        await Assert.That(options.Problems).IsEmpty();
    }

    [Test]
    public async Task Table_FrozenEmphasis_DefaultsToNullAndCanBeSet()
    {
        // Arrange
        var defaultOptions = CreateTableOptions(table =>
            table.Columns(columns => columns.Add(product => product.Name))
        );
        var lineOptions = CreateTableOptions(table =>
        {
            table.FrozenEmphasis = DataGridFrozenEmphasis.Line;
            table.Columns(columns => columns.Add(product => product.Name));
        });

        // Act
        var defaultTable = defaultOptions.Index.RecordTables.Single();
        var lineTable = lineOptions.Index.RecordTables.Single();

        // Assert
        await Assert.That(defaultTable.FrozenEmphasis).IsNull();
        await Assert.That(lineTable.FrozenEmphasis).IsEqualTo(DataGridFrozenEmphasis.Line);
    }

    [Test]
    public async Task ResourceIndexCheck_ColumnFreezeInsideGroup_ReportsProblemAndClearsInnerFreeze()
    {
        // Arrange
        var options = CreateTableOptions(table =>
            table.Columns(columns =>
                columns.AddGroup(
                    "Details",
                    group =>
                        group.Add(
                            product => product.Name,
                            c => c.Freeze = DataGridColumnFreeze.Start
                        )
                )
            )
        );

        // Act
        var table = options.Index.RecordTables.Single();

        // Assert
        await Assert.That(table.Columns[0].Freeze).IsEqualTo(DataGridColumnFreeze.None);
        await Assert
            .That(
                options.Problems.Any(problem =>
                    problem.Kind == ConfigurationProblemKind.NestedFrozenColumn
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task ResourceIndexCheck_NestedGroupFreeze_ReportsProblemAndClearsInnerFreeze()
    {
        // Arrange
        var options = CreateTableOptions(table =>
            table.Columns(columns =>
                columns.AddGroup(
                    "Outer",
                    outer =>
                        outer.AddGroup(
                            "Inner",
                            inner =>
                            {
                                inner.Freeze = DataGridColumnFreeze.Start;
                                inner.Add(product => product.Name);
                            }
                        )
                )
            )
        );

        // Act
        var table = options.Index.RecordTables.Single();

        // Assert
        await Assert.That(table.Columns[0].Group!.Freeze).IsEqualTo(DataGridColumnFreeze.None);
        await Assert
            .That(
                options.Problems.Any(problem =>
                    problem.Kind == ConfigurationProblemKind.NestedFrozenColumn
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task ConfigureDataGrids_ViaAddStellarAdminUI_SetsFrozenEmphasis()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddStellarAdminUI(ui =>
            ui.ConfigureDataGrids(grids => grids.FrozenEmphasis = DataGridFrozenEmphasis.Line)
        );
        using var provider = services.BuildServiceProvider();

        // Act
        var dataGridOptions = provider.GetRequiredService<IOptions<StellarAdminDataGridOptions>>().Value;

        // Assert
        await Assert.That(dataGridOptions.FrozenEmphasis).IsEqualTo(DataGridFrozenEmphasis.Line);
    }

    private static ResourceOptions<Product> CreateTableOptions(
        Action<ResourceTableDataLayoutBuilder<Product>> configure
    )
    {
        var services = new ServiceCollection();
        services
            .AddStellarAdmin()
            .AddResource<Product>()
            .Index(index => index.AddTable("products", configure));
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;
    }

    public sealed class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public decimal Price { get; set; }
    }
}
