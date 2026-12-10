using System.ComponentModel.DataAnnotations;
using System.Net;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourceCustomEditTests
{
    [Test]
    public async Task CustomModel_LoadsTypedFieldsAndResourceLabels()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            Configure
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/edit/7");

        // Assert
        await Assert
            .That(document.RequiredElement("[data-slot='page-header-title']").TextContent.Trim())
            .IsEqualTo("Edit Product");
        await Assert
            .That(document.RequiredElement("[data-slot='form-section-title']").TextContent.Trim())
            .IsEqualTo("Details");
        await Assert
            .That(
                document.RequiredElement("input[name='Entity.ProductName']").GetAttribute("value")
            )
            .IsEqualTo("Notebook");
        await Assert.That(document.QuerySelector("input[name='Entity.Name']")).IsNull();
        await Assert.That(document.QuerySelector("input[name='Entity.Id']")).IsNull();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CustomSubmission_UsesHandlerAndBindsOnlyConfiguredFields(bool sourceLast)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseDataSource<CreateOnlyDataSource>();
                Configure(resource);
                if (sourceLast)
                {
                    resource.UseDataSource<ProductDataSource>();
                }
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.ProductName"] = "Updated notebook";
        values["Entity.Price"] = "999";
        values["Entity.Id"] = "999";
        values["id"] = "999";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location!.OriginalString)
            .IsEqualTo("/stellaradmin/products");
        await Assert.That(state.Products.Single().Name).IsEqualTo("Updated notebook");
        await Assert.That(state.Products.Single().Id).IsEqualTo(7);
        await Assert.That(state.Products.Single().Price).IsEqualTo(8.50m);
        await Assert.That(state.SubmittedId).IsEqualTo(7);
        await Assert.That(state.UpdateCalls).IsEqualTo(1);
    }

    [Test]
    public async Task MissingAntiforgeryToken_RejectsCustomSubmission()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(state, Configure);
        using var client = sut.CreateClient();
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>());

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(state.UpdateCalls).IsEqualTo(0);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingRecord_ReturnsNotFound(bool post)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(state, Configure);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.ProductName"] = "Updated";
        state.Products.Clear();
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = post
            ? await client.PostAsync("/stellaradmin/products/edit/7", content)
            : await client.GetAsync("/stellaradmin/products/edit/7");

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(state.UpdateCalls).IsEqualTo(0);
    }

    [Test]
    public async Task RecordDisappearsDuringUpdate_ReturnsNotFound()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]) { DisappearOnUpdate = true };
        await using var sut = await StellarAdminTestHost.CreateAsync(state, Configure);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.ProductName"] = "Updated";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(state.UpdateCalls).IsEqualTo(1);
        await Assert.That(state.Products.Single().Name).IsEqualTo("Notebook");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectedSubmission_ShowsErrorsWithoutPersisting(bool handlerRejection)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            UpdateResult = handlerRejection
                ? ResourceOperationResult.ValidationFailed([
                    new(nameof(EditProductModel.ProductName), "This name is taken."),
                    new(null, "Update rejected."),
                    new(nameof(EditProductModel.Price), "Price cannot change."),
                ])
                : null,
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(state, Configure);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.ProductName"] = handlerRejection ? "Attempted name" : "";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.Products.Single().Name).IsEqualTo("Notebook");
        await Assert.That(state.UpdateCalls).IsEqualTo(handlerRejection ? 1 : 0);
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(
                document.RequiredElement("input[name='Entity.ProductName']").GetAttribute("value")
            )
            .IsEqualTo(values["Entity.ProductName"]);
        await Assert
            .That(
                document
                    .RequiredElement("[data-valmsg-for='Entity.ProductName']")
                    .TextContent.Trim()
            )
            .IsNotNullOrEmpty();
        if (handlerRejection)
        {
            await Assert
                .That(document.RequiredElement(".validation-summary-errors").TextContent)
                .Contains("Update rejected.");
            await Assert
                .That(document.RequiredElement(".validation-summary-errors").TextContent)
                .Contains("Price cannot change.");
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RepeatedEdit_UsesOnlyLatestRegistration(bool customModel)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                Configure(resource);
                resource.AllowEdit<EditProductModel, EditProductHandler>(edit =>
                {
                    edit.Title = "Discarded title";
                    edit.SubmitLabel = "Discarded submit";
                    edit.Fields(fields => fields.Add(model => model.Price));
                });
                if (customModel)
                {
                    resource
                        .AllowEdit<EditProductModel, EditProductHandler>()
                        .Fields(fields => fields.Add(model => model.ProductName));
                }
                else
                {
                    resource.AllowEdit().Fields(fields => fields.Add(model => model.Name));
                }
            }
        );
        using var client = sut.CreateClient();
        var field = customModel ? "ProductName" : "Name";
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values[$"Entity.{field}"] = "Updated";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Products.Single().Name).IsEqualTo("Updated");
        var document = await client.GetDocumentAsync("/stellaradmin/products/edit/7");
        // A form model isn't the resource, so its page keeps the label; the product's own form shows its name
        await Assert
            .That(document.RequiredElement("[data-slot='page-header-title']").TextContent.Trim())
            .IsEqualTo(customModel ? "Edit Product" : "Updated");
        await Assert.That(document.QuerySelectorAll("input[name^='Entity.']").Length).IsEqualTo(1);
        await Assert.That(document.QuerySelector($"input[name='Entity.{field}']")).IsNotNull();
        await Assert.That(document.QuerySelector("[data-slot='form-section-title']")).IsNull();
    }

    [Test]
    public async Task ModelError_ShowsInSummaryWithoutPersisting()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<CheckedProductModel, CheckedProductHandler>(edit =>
                    edit.Fields(fields => fields.Add(model => model.ProductName))
                );
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.ProductName"] = "Discontinued";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.UpdateCalls).IsEqualTo(0);
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(document.RequiredElement(".validation-summary-errors").TextContent)
            .Contains("A discontinued product can't be edited.");
    }

    [Test]
    public async Task WrappedEntityModelError_ShowsInSummaryWithoutPersisting()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<WrappedCheckedProductModel, WrappedCheckedProductHandler>(edit =>
                    edit.Fields(fields => fields.Add(model => model.Product.ProductName))
                );
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.Product.ProductName"] = "Discontinued";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.UpdateCalls).IsEqualTo(0);
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(document.RequiredElement(".validation-summary-errors").TextContent)
            .Contains("A discontinued product can't be edited.");
    }

    [Test]
    public async Task WrappedEntityUnconfiguredRequiredProperty_DoesNotBlockSave()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<WrappedUnconfiguredModel, WrappedUnconfiguredHandler>(edit =>
                    edit.Fields(fields => fields.Add(model => model.Product.ProductName))
                );
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.Product.ProductName"] = "Updated notebook";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/edit/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.UpdateCalls).IsEqualTo(1);
        await Assert.That(state.Products.Single().Name).IsEqualTo("Updated notebook");
    }

    private static void Configure(ResourceBuilder<Product> resource)
    {
        resource.UseKey(product => product.Id);
        resource.AllowEdit<EditProductModel, EditProductHandler>(edit =>
            edit.Fields(fields =>
                fields.AddSection(
                    "Details",
                    section =>
                        section.AddGroup(group => group.Columns(2).Add(model => model.ProductName))
                )
            )
        );
    }

    public sealed class CheckedProductModel : IValidatableObject
    {
        public int Id { get; set; }

        public decimal Price { get; set; }

        public string ProductName { get; set; } = "";

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ProductName == "Discontinued")
            {
                yield return new ValidationResult("A discontinued product can't be edited.");
            }
        }
    }

    public sealed class UnconfiguredRequiredProductModel
    {
        public int Id { get; set; }

        public decimal Price { get; set; }

        public string ProductName { get; set; } = "";

        [Required]
        public string UnconfiguredRequired { get; set; } = "";
    }

    public sealed class WrappedCheckedProductModel
    {
        public CheckedProductModel Product { get; set; } = new();
    }

    public sealed class WrappedCheckedProductHandler(ProductDataSource source)
        : IResourceEditHandler<WrappedCheckedProductModel>
    {
        public async Task<WrappedCheckedProductModel?> FindAsync(
            string id,
            CancellationToken cancellationToken
        ) =>
            await source.FindAsync(id, cancellationToken) is { } product
                ? new()
                {
                    Product = new()
                    {
                        Id = product.Id,
                        Price = product.Price,
                        ProductName = product.Name,
                    },
                }
                : null;

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            WrappedCheckedProductModel model,
            CancellationToken cancellationToken
        ) =>
            source.UpdateAsync(
                id,
                new(model.Product.Id, model.Product.ProductName, model.Product.Price),
                cancellationToken
            );
    }

    public sealed class WrappedUnconfiguredModel
    {
        public UnconfiguredRequiredProductModel Product { get; set; } = new();
    }

    public sealed class WrappedUnconfiguredHandler(ProductDataSource source)
        : IResourceEditHandler<WrappedUnconfiguredModel>
    {
        public async Task<WrappedUnconfiguredModel?> FindAsync(
            string id,
            CancellationToken cancellationToken
        ) =>
            await source.FindAsync(id, cancellationToken) is { } product
                ? new()
                {
                    Product = new()
                    {
                        Id = product.Id,
                        Price = product.Price,
                        ProductName = product.Name,
                    },
                }
                : null;

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            WrappedUnconfiguredModel model,
            CancellationToken cancellationToken
        ) =>
            source.UpdateAsync(
                id,
                new(model.Product.Id, model.Product.ProductName, model.Product.Price),
                cancellationToken
            );
    }

    public sealed class CheckedProductHandler(ProductDataSource source)
        : IResourceEditHandler<CheckedProductModel>
    {
        public async Task<CheckedProductModel?> FindAsync(
            string id,
            CancellationToken cancellationToken
        ) =>
            await source.FindAsync(id, cancellationToken) is { } product
                ? new()
                {
                    Id = product.Id,
                    Price = product.Price,
                    ProductName = product.Name,
                }
                : null;

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            CheckedProductModel model,
            CancellationToken cancellationToken
        ) =>
            source.UpdateAsync(
                id,
                new(model.Id, model.ProductName, model.Price),
                cancellationToken
            );
    }

    public sealed class CreateOnlyDataSource(ProductDataSource source)
        : IResourceDataSource<Product>,
            IResourceCreateHandler<Product>
    {
        public Task<ResourceOperationResult> CreateAsync(
            Product model,
            CancellationToken cancellationToken
        ) => source.CreateAsync(model, cancellationToken);

        public Task<ResourceListResult<Product>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) => source.ListAsync(request, cancellationToken);
    }
}
