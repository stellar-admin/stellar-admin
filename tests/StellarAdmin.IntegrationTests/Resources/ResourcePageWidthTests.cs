using System.Net;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Testing;
using StellarAdmin.UI;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourcePageWidthTests
{
    [Test]
    public async Task DefaultPageWidths_RenderExpectedDataWidthAttributes()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Index(index =>
                    index.AddTable(
                        "table",
                        table => table.Columns(columns => columns.Add(p => p.Name))
                    )
                );
                resource.AllowCreate(create =>
                    create.Fields(fields => fields.Add(product => product.Name))
                );
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Name))
                );
                resource.AllowView(view =>
                    view.Fields(fields => fields.Add(product => product.Name))
                );
            }
        );
        using var client = sut.CreateClient();

        // Act
        using var indexResponse = await client.GetAsync("/stellaradmin/products");
        using var createResponse = await client.GetAsync("/stellaradmin/products/create");
        using var editResponse = await client.GetAsync("/stellaradmin/products/edit/7");
        using var viewResponse = await client.GetAsync("/stellaradmin/products/view/7");

        // Assert
        await AssertPageWidthAsync(indexResponse, "full");
        await AssertPageWidthAsync(createResponse, "large");
        await AssertPageWidthAsync(editResponse, "large");
        await AssertPageWidthAsync(viewResponse, "large");
    }

    [Test]
    public async Task ConfiguredPageWidths_RenderConfiguredDataWidthAttributes()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Index(index =>
                {
                    index.Width = PageContainerWidth.Medium;
                    index.AddTable(
                        "table",
                        table => table.Columns(columns => columns.Add(p => p.Name))
                    );
                });
                resource.AllowCreate(create =>
                {
                    create.Width = PageContainerWidth.Small;
                    create.Fields(fields => fields.Add(product => product.Name));
                });
                resource.AllowEdit(edit =>
                {
                    edit.Width = PageContainerWidth.ExtraLarge;
                    edit.Fields(fields => fields.Add(product => product.Name));
                });
                resource.AllowView(view =>
                {
                    view.Width = PageContainerWidth.Full;
                    view.Fields(fields => fields.Add(product => product.Name));
                });
            }
        );
        using var client = sut.CreateClient();

        // Act
        using var indexResponse = await client.GetAsync("/stellaradmin/products");
        using var createResponse = await client.GetAsync("/stellaradmin/products/create");
        using var editResponse = await client.GetAsync("/stellaradmin/products/edit/7");
        using var viewResponse = await client.GetAsync("/stellaradmin/products/view/7");

        // Assert
        await AssertPageWidthAsync(indexResponse, "medium");
        await AssertPageWidthAsync(createResponse, "small");
        await AssertPageWidthAsync(editResponse, "extra-large");
        await AssertPageWidthAsync(viewResponse, "full");
    }

    private static async Task AssertPageWidthAsync(HttpResponseMessage response, string expected)
    {
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(
                document.RequiredElement("[data-slot='page-container']").GetAttribute("data-width")
            )
            .IsEqualTo(expected);
    }
}
