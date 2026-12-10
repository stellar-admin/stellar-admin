using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceValidatorTests
{
    [Test]
    public async Task Create_DiDiscoveredValidator_RunsOnceAndDoesNotDoubleExecute()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    })
                ),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, UniqueProductNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Kiwi";
        values["Entity.Price"] = "15";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(tracker.Calls).IsEquivalentTo(["UniqueProductNameValidator:Create:0"]);
    }

    [Test]
    public async Task Edit_DiDiscoveredValidator_SeesCompleteTrackedEntityWithKeyAndUnconfiguredFields()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit(edit =>
                    edit.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    })
                ),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, InspectEditEntityValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/2");
        values["Entity.Name"] = "Zebra";
        values["Entity.Price"] = "25";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Name']")?.TextContent.Trim())
            .Contains("Another product already uses this name.");
        await Assert
            .That(tracker.Calls)
            .IsEquivalentTo(["InspectEditEntityValidator:Edit:2:Keep apple note"]);

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var unchanged = await db.Set<Product>().SingleAsync(product => product.Number == 2);
        await Assert.That(unchanged.Name).IsEqualTo("Apple");
        await Assert.That(unchanged.Price).IsEqualTo(20);
    }

    [Test]
    public async Task Create_ExplicitUseValidator_RunsWithoutDiRegistration()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
            {
                resource.UseValidator<UniqueProductNameValidator>();
                resource.AllowCreate(create =>
                    create.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    })
                );
            },
            configureServices: services => services.AddSingleton(tracker)
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Zebra";
        values["Entity.Price"] = "12";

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
            .Contains("Another product already uses this name.");
        await Assert.That(tracker.Calls).IsEquivalentTo(["UniqueProductNameValidator:Create:0"]);
    }

    [Test]
    public async Task Create_RunsAfterOnCreatingMutations_AndRollsBackTransactionOnFailure()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowCreate(create =>
                {
                    create.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    });
                    create.Events(events =>
                        events.OnCreating = async (context, cancellationToken) =>
                        {
                            // Mutate the entity and write an auxiliary row in the same transaction
                            context.Entity.Name = "Zebra";
                            context.Db.Add(new Category { Id = 99, Name = "Transient" });
                            await context.Db.SaveChangesAsync(cancellationToken);
                        }
                    );
                }),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, UniqueProductNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Fresh";
        values["Entity.Price"] = "15";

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
            .Contains("Another product already uses this name.");

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        await Assert.That(await db.Set<Product>().IgnoreQueryFilters().CountAsync()).IsEqualTo(5);
        await Assert
            .That(await db.Set<Category>().AnyAsync(category => category.Id == 99))
            .IsFalse();
    }

    [Test]
    public async Task Create_WhenOnCreatingFails_DoesNotRunValidator()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowCreate(create =>
                {
                    create.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    });
                    create.Events(events =>
                        events.OnCreating = (context, _) =>
                        {
                            context.Fail("Stopped by event.");
                            return Task.CompletedTask;
                        }
                    );
                }),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, UniqueProductNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Zebra";
        values["Entity.Price"] = "15";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector(".validation-summary-errors")?.TextContent)
            .Contains("Stopped by event.");
        await Assert.That(tracker.Calls).IsEmpty();
    }

    [Test]
    public async Task Create_WhenOnCreatingCallsHandled_DoesNotRunValidator()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowCreate(create =>
                {
                    create.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    });
                    create.Events(events =>
                        events.OnCreating = async (context, cancellationToken) =>
                        {
                            await context.Db.SaveChangesAsync(cancellationToken);
                            context.Handled();
                        }
                    );
                }),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, UniqueProductNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Name"] = "Zebra";
        values["Entity.Price"] = "15";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(tracker.Calls).IsEmpty();
    }

    [Test]
    public async Task Edit_WrappedModel_PrefixesEntityValidatorPathsAndRunsFormValidator()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit<WrappedProductModel>(
                    model => model.Product,
                    edit =>
                    {
                        edit.Fields(fields =>
                        {
                            fields.Add(model => model.Product.Name);
                            fields.Add(model => model.Product.Price);
                            fields.Add(model => model.Note);
                        });
                        edit.UseValidator<WrappedProductModelValidator>();
                    }
                ),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, UniqueAndSummaryProductValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/edit/2");
        values["Entity.Product.Name"] = "Zebra";
        values["Entity.Product.Price"] = "25";
        values["Entity.Note"] = "bad";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                document
                    .QuerySelector("[data-valmsg-for='Entity.Product.Name']")
                    ?.TextContent.Trim()
            )
            .Contains("Another product already uses this name.");
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Note']")?.TextContent.Trim())
            .Contains("Note cannot be bad.");
        await Assert
            .That(document.QuerySelector(".validation-summary-errors")?.TextContent)
            .Contains("Product summary failure.");

        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var unchanged = await db.Set<Product>().SingleAsync(product => product.Number == 2);
        await Assert.That(unchanged.Name).IsEqualTo("Apple");
    }

    [Test]
    public async Task Create_WrappedModel_PrefixesEntityValidatorPaths()
    {
        // Arrange
        var tracker = new ValidationTracker();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowCreate<WrappedProductModel>(
                    model => model.Product,
                    create =>
                        create.Fields(fields =>
                        {
                            fields.Add(model => model.Product.Name);
                            fields.Add(model => model.Product.Price);
                            fields.Add(model => model.Note);
                        })
                ),
            configureServices: services =>
            {
                services.AddSingleton(tracker);
                services.AddScoped<IResourceValidator<Product>, UniqueProductNameValidator>();
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["Entity.Product.Name"] = "Zebra";
        values["Entity.Product.Price"] = "15";
        values["Entity.Note"] = "ok";

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                document
                    .QuerySelector("[data-valmsg-for='Entity.Product.Name']")
                    ?.TextContent.Trim()
            )
            .Contains("Another product already uses this name.");
        await Assert.That(document.QuerySelector(".validation-summary-errors")).IsNull();
    }

    private sealed class ValidationTracker
    {
        public List<string> Calls { get; } = [];
    }

    private sealed class UniqueProductNameValidator(CatalogDbContext db, ValidationTracker tracker)
        : IResourceValidator<Product>
    {
        public async Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            tracker.Calls.Add(
                $"{nameof(UniqueProductNameValidator)}:{context.Operation}:{context.Resource.Number}"
            );
            var exists = await db.Set<Product>()
                .AsNoTracking()
                .AnyAsync(
                    product =>
                        product.Name == context.Resource.Name
                        && product.Number != context.Resource.Number,
                    cancellationToken
                );
            if (exists)
            {
                context.Fail(product => product.Name, "Another product already uses this name.");
            }
        }
    }

    private sealed class InspectEditEntityValidator(CatalogDbContext db, ValidationTracker tracker)
        : IResourceValidator<Product>
    {
        public async Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            tracker.Calls.Add(
                $"{nameof(InspectEditEntityValidator)}:{context.Operation}:{context.Resource.Number}:{context.Resource.Details.InternalNote}"
            );
            var exists = await db.Set<Product>()
                .AsNoTracking()
                .AnyAsync(
                    product =>
                        product.Name == context.Resource.Name
                        && product.Number != context.Resource.Number,
                    cancellationToken
                );
            if (exists)
            {
                context.Fail("Name", "Another product already uses this name.");
            }
        }
    }

    private sealed class UniqueAndSummaryProductValidator(
        CatalogDbContext db,
        ValidationTracker tracker
    ) : IResourceValidator<Product>
    {
        public async Task ValidateAsync(
            ResourceValidationContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            tracker.Calls.Add(
                $"{nameof(UniqueAndSummaryProductValidator)}:{context.Operation}:{context.Resource.Number}"
            );
            var exists = await db.Set<Product>()
                .AsNoTracking()
                .AnyAsync(
                    product =>
                        product.Name == context.Resource.Name
                        && product.Number != context.Resource.Number,
                    cancellationToken
                );
            if (exists)
            {
                context.Fail("Name", "Another product already uses this name.");
                context.Fail("Product summary failure.");
            }
        }
    }

    private sealed class WrappedProductModel
    {
        public string Note { get; set; } = "";

        public Product Product { get; set; } = new();
    }

    private sealed class WrappedProductModelValidator : IResourceValidator<WrappedProductModel>
    {
        public Task ValidateAsync(
            ResourceValidationContext<WrappedProductModel> context,
            CancellationToken cancellationToken
        )
        {
            if (context.Resource.Note == "bad")
            {
                context.Fail(model => model.Note, "Note cannot be bad.");
            }

            return Task.CompletedTask;
        }
    }
}
