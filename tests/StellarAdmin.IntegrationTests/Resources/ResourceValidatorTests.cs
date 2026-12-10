using System.Net;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourceValidatorTests
{
    [Test]
    public async Task Create_DiDiscoveredValidator_ShowsFieldErrorAndDoesNotPersist()
    {
        // Arrange
        var state = new ProductState([]);
        var tracker = new ValidationTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, ForbiddenNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Forbidden";
        values["Entity.Price"] = "12.50";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Name']")?.TextContent.Trim())
            .Contains("Forbidden is not allowed on create.");
        await Assert.That(document.QuerySelector(".validation-summary-errors")).IsNull();
        await Assert.That(state.Products).IsEmpty();
        await Assert.That(state.CreateCalls).IsEqualTo(0);
        await Assert.That(tracker.Calls).IsEquivalentTo(["ForbiddenNameValidator:Create"]);
    }

    [Test]
    public async Task Edit_DiDiscoveredValidator_ReceivesEditOperationAndRejectsWithoutPersisting()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ValidationTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                    edit.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    })
                );
            },
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, ForbiddenNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/7");
        values["Entity.Name"] = "Forbidden";
        values["Entity.Price"] = "8.50";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/7",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Name']")?.TextContent.Trim())
            .Contains("Forbidden is not allowed on edit.");
        await Assert.That(state.Products.Single().Name).IsEqualTo("Notebook");
        await Assert.That(state.UpdateCalls).IsEqualTo(0);
        await Assert.That(tracker.Calls).IsEquivalentTo(["ForbiddenNameValidator:Edit"]);
    }

    [Test]
    public async Task Create_ExplicitUseValidatorOnResource_RunsWithoutDiRegistration()
    {
        // Arrange
        var state = new ProductState([]);
        var tracker = new ValidationTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseValidator<ForbiddenNameValidator>(),
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Forbidden";
        values["Entity.Price"] = "10.00";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Name']")?.TextContent.Trim())
            .Contains("Forbidden is not allowed on create.");
        await Assert.That(tracker.Calls).IsEquivalentTo(["ForbiddenNameValidator:Create"]);
    }

    [Test]
    public async Task Create_ValidatorRegisteredInBothDiAndUseValidator_RunsOnce()
    {
        // Arrange
        var state = new ProductState([]);
        var tracker = new ValidationTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseValidator<ForbiddenNameValidator>(),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, ForbiddenNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Allowed";
        values["Entity.Price"] = "10.00";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(tracker.Calls).IsEquivalentTo(["ForbiddenNameValidator:Create"]);
    }

    [Test]
    public async Task FormLevelUseValidator_RunsOnlyOnItsForm()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ValidationTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowCreate(create =>
                {
                    create.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    });
                    create.UseValidator<CreateOnlyValidator>();
                });
                resource.AllowEdit(edit =>
                {
                    edit.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    });
                    edit.UseValidator<EditOnlyValidator>();
                });
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();

        // Act
        var createValues = await PrepareForm(client, "/stellaradmin/products/create");
        createValues["Entity.Name"] = "Pen";
        createValues["Entity.Price"] = "2.50";
        using var createResponse = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(createValues)
        );

        var editValues = await PrepareForm(client, "/stellaradmin/products/edit/7");
        editValues["Entity.Name"] = "Updated Notebook";
        editValues["Entity.Price"] = "9.50";
        using var editResponse = await client.PostAsync(
            "/stellaradmin/products/edit/7",
            new FormUrlEncodedContent(editValues)
        );

        // Assert
        await Assert.That(createResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(editResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(tracker.Calls)
            .IsEquivalentTo(["CreateOnlyValidator:Create", "EditOnlyValidator:Edit"]);
    }

    [Test]
    public async Task Create_MultipleValidators_CollectsErrorsFromAll()
    {
        // Arrange
        var state = new ProductState([]);
        var tracker = new ValidationTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource => resource.UseValidator<HighPriceValidator>(),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, ForbiddenNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Forbidden";
        values["Entity.Price"] = "9999";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Name']")?.TextContent.Trim())
            .Contains("Forbidden is not allowed on create.");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Price']")?.TextContent.Trim())
            .Contains("Price exceeds the limit.");
        await Assert.That(state.CreateCalls).IsEqualTo(0);
    }

    [Test]
    public async Task Create_CustomModel_RunsModelValidator()
    {
        // Arrange
        var state = new ProductState([]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
                resource.AllowCreate<CustomCreateModel, CustomCreateHandler>(create =>
                {
                    create.Fields(fields => fields.Add(model => model.Title));
                    create.UseValidator<CustomCreateModelValidator>();
                })
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Title"] = "Invalid";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Title']")?.TextContent.Trim())
            .Contains("Title cannot be Invalid.");
        await Assert.That(state.Products).IsEmpty();
    }

    [Test]
    public async Task EditRow_InlineEdit_ShowsValidatorErrorWithoutPersisting()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        var tracker = new ValidationTracker();
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.Index(index =>
                    index.AddTable(
                        "inline",
                        table =>
                        {
                            table.EnableInlineEditing();
                            table.Columns(columns =>
                            {
                                columns.Add(product => product.Name);
                                columns.Add(product => product.Price);
                            });
                        }
                    )
                );
                resource.AllowEdit(edit =>
                    edit.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    })
                );
            },
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, ForbiddenNameValidator>();
            },
            defaultTable: false
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/editrow/7");
        values["rows[7].Name"] = "Forbidden";
        values["rows[7].Price"] = "8.50";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/editrow/7",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadRowsAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(document.Body!.TextContent).Contains("Forbidden is not allowed on edit.");
        await Assert.That(state.Products.Single().Name).IsEqualTo("Notebook");
        await Assert.That(state.UpdateCalls).IsEqualTo(0);
    }

    private sealed class ValidationTracker
    {
        public List<string> Calls { get; } = [];
    }

    private sealed class ForbiddenNameValidator(ValidationTracker tracker)
        : IResourceValidator<Product>
    {
        public Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            tracker.Calls.Add($"{nameof(ForbiddenNameValidator)}:{context.Operation}");
            if (context.Resource.Name == "Forbidden")
            {
                context.Fail(
                    product => product.Name,
                    $"Forbidden is not allowed on {context.Operation.ToString().ToLowerInvariant()}."
                );
            }

            return Task.CompletedTask;
        }
    }

    private sealed class HighPriceValidator(ValidationTracker tracker) : IResourceValidator<Product>
    {
        public Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            tracker.Calls.Add($"{nameof(HighPriceValidator)}:{context.Operation}");
            if (context.Resource.Price > 1000m)
            {
                context.Fail(product => product.Price, "Price exceeds the limit.");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class CreateOnlyValidator(ValidationTracker tracker)
        : IResourceValidator<Product>
    {
        public Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            tracker.Calls.Add($"{nameof(CreateOnlyValidator)}:{context.Operation}");
            return Task.CompletedTask;
        }
    }

    private sealed class EditOnlyValidator(ValidationTracker tracker) : IResourceValidator<Product>
    {
        public Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            tracker.Calls.Add($"{nameof(EditOnlyValidator)}:{context.Operation}");
            return Task.CompletedTask;
        }
    }

    private sealed class CustomCreateModel
    {
        public string Title { get; set; } = "";
    }

    private sealed class CustomCreateHandler(ProductState state)
        : IResourceCreateHandler<CustomCreateModel>
    {
        public Task<ResourceOperationResult> CreateAsync(
            CustomCreateModel model,
            CancellationToken cancellationToken
        )
        {
            var id = state.Products.Count + 1;
            state.Products.Add(new(id, model.Title, 1m));
            return Task.FromResult(ResourceOperationResult.Success(id.ToString()));
        }
    }

    private sealed class CustomCreateModelValidator : IResourceValidator<CustomCreateModel>
    {
        public Task ValidateAsync(
            ResourceValidationContext<CustomCreateModel> context,
            CancellationToken cancellationToken
        )
        {
            if (context.Resource.Title == "Invalid")
            {
                context.Fail(model => model.Title, "Title cannot be Invalid.");
            }

            return Task.CompletedTask;
        }
    }
}
