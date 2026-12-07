using System.Net;
using Microsoft.AspNetCore.TestHost;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using TUnit.Assertions.Enums;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

// Items filtered by the form's values: categories whose parent is the product's number
public class ResourceDependentItemsTests
{
    [Test]
    public async Task ChoiceWhere_ReadsTheForm_FiltersTheChoices()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit =>
                edit.Fields(fields =>
                {
                    fields.Add(product => product.Number);
                    fields
                        .Add(product => product.CategoryId)
                        .DependsOn(product => product.Number)
                        .UseNativeSelectEditor(select =>
                            select.UseItems<Category>(
                                category => category.Id,
                                category => category.Name,
                                items =>
                                    items.Where(
                                        (Category category, Product product) =>
                                            category.ParentId == product.Number
                                    )
                            )
                        );
                })
            )
        );
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/1");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                document
                    .QuerySelectorAll("select[name='Entity.CategoryId'] option")
                    .Select(option => option.TextContent.Trim())
            )
            .IsEquivalentTo(["Not set", "Technology"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task LookupWhere_ReadsTheSentValues_FiltersTheSearch()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit =>
                edit.Fields(fields =>
                {
                    fields.Add(product => product.Number);
                    fields
                        .Add(product => product.CategoryId)
                        .DependsOn(product => product.Number)
                        .UseLookupSelectEditor(lookup =>
                            lookup.UseItems<Category>(
                                category => category.Id,
                                category => category.Name,
                                items =>
                                    items.Where(
                                        (Category category, Product product) =>
                                            category.ParentId == product.Number
                                    )
                            )
                        );
                })
            )
        );
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect/1?form=edit&field=CategoryId&Model.Number=1"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                document
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value"))
            )
            .IsEquivalentTo(["3"]);
    }
}
