using System.Collections.Concurrent;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceQueryEventsTests
{
    [Test]
    public async Task OnQuerying_FiltersIndexAndScopesWithListKind()
    {
        // Arrange
        var kinds = new ConcurrentBag<EfCoreQueryKind>();
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Events(events =>
                events.OnQuerying = (context, _) =>
                {
                    kinds.Add(context.Kind);
                    context.Query = context.Query.Where(product => !product.Hidden);

                    return Task.CompletedTask;
                }
            );
            resource.Index(index =>
                index.EnableScopes(scopes =>
                {
                    scopes.Add("all", "All");
                    scopes.Add("expensive", "Expensive", product => product.Price >= 40);
                })
            );
        });
        using var client = sut.CreateClient();

        // Act
        using var allResponse = await client.GetAsync("/stellaradmin/products");
        var allDocument = await allResponse.ReadDocumentAsync();
        using var expensiveResponse = await client.GetAsync(
            "/stellaradmin/products?scope=expensive"
        );
        var expensiveDocument = await expensiveResponse.ReadDocumentAsync();

        // Assert
        await Assert.That(allResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(allDocument.Body!.TextContent).Contains("Banana");
        await Assert.That(allDocument.Body.TextContent).DoesNotContain("Hidden");
        await Assert.That(expensiveDocument.Body!.TextContent).Contains("Banana");
        await Assert.That(expensiveDocument.Body.TextContent).DoesNotContain("Hidden");
        await Assert.That(kinds).Contains(EfCoreQueryKind.List);
    }

    [Test]
    public async Task OnQuerying_FilteredRecord_ReturnsNotFoundOnViewEditUpdateAndDelete()
    {
        // Arrange
        var kinds = new ConcurrentBag<EfCoreQueryKind>();
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Events(events =>
                events.OnQuerying = (context, _) =>
                {
                    kinds.Add(context.Kind);
                    context.Query = context.Query.Where(product => !product.Hidden);

                    return Task.CompletedTask;
                }
            );
            resource.AllowView(view => view.Fields(fields => fields.Add(product => product.Name)));
            resource.AllowEdit(edit => edit.Fields(fields => fields.Add(product => product.Name)));
            resource.AllowDelete();
        });
        using var client = sut.CreateClient();
        var editValues = await PrepareForm(client, "/stellaradmin/products/edit/1");
        editValues["Entity.Name"] = "Updated";

        // Act
        using var viewHidden = await client.GetAsync("/stellaradmin/products/view/5");
        using var editHidden = await client.GetAsync("/stellaradmin/products/edit/5");
        using var postEditHidden = await client.PostAsync(
            "/stellaradmin/products/edit/5",
            new FormUrlEncodedContent(editValues)
        );
        using var visibleView = await client.GetAsync("/stellaradmin/products/view/1");

        using var scope = sut.Services.CreateScope();
        var dataSource =
            (IResourceCrudDataSource<Product>)
                scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();
        var deleteHidden = await dataSource.DeleteAsync("5", CancellationToken.None);

        // Assert
        await Assert.That(viewHidden.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(editHidden.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(postEditHidden.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(visibleView.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(deleteHidden.IsNotFound).IsTrue();
        await Assert.That(kinds).Contains(EfCoreQueryKind.Read);
        await Assert.That(kinds).Contains(EfCoreQueryKind.Write);
    }

    [Test]
    public async Task OnQuerying_IncludeNavigation_LoadsRelatedEntity()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.Events(events =>
                events.OnQuerying = (context, _) =>
                {
                    if (context.Kind is EfCoreQueryKind.List or EfCoreQueryKind.Read)
                    {
                        context.Query = context.Query.Include(product => product.Category);
                    }

                    return Task.CompletedTask;
                }
            )
        );

        // Act
        using var scope = sut.Services.CreateScope();
        var dataSource =
            (IResourceCrudDataSource<Product>)
                scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();
        var found = await dataSource.FindAsync("1", CancellationToken.None);

        // Assert
        await Assert.That(found).IsNotNull();
        await Assert.That(found!.Category).IsNotNull();
        await Assert.That(found.Category!.Name).IsEqualTo("Office");
    }

    [Test]
    public async Task OnQuerying_FiltersResourceReferenceChoicesWithReferenceKind()
    {
        // Arrange
        var kinds = new ConcurrentBag<EfCoreQueryKind>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            configure: resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields =>
                        fields.Add(product => product.CategoryId).UseNativeSelectEditor()
                    )
                ),
            configureAdmin: admin =>
                admin.AddEfCoreResource<Category>(categories =>
                {
                    categories.UseTitle(category => category.Name);
                    categories.Events(events =>
                        events.OnQuerying = (context, _) =>
                        {
                            kinds.Add(context.Kind);
                            context.Query = context.Query.Where(category =>
                                category.Name != "Beverage"
                            );

                            return Task.CompletedTask;
                        }
                    );
                })
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/create");
        var document = await response.ReadDocumentAsync();
        var options = document
            .QuerySelectorAll("select[name='Entity.CategoryId'] option")
            .Select(option => option.TextContent.Trim())
            .ToArray();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(options).DoesNotContain("Beverage");
        await Assert.That(options).Contains("Office");
        await Assert.That(kinds).Contains(EfCoreQueryKind.Reference);
    }

    [Test]
    public async Task OnQuerying_FilteredLookupSelection_DoesNotResolveRestrictedRecord()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            configure: resource =>
                resource.AllowCreate(create =>
                    create.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.CategoryId).UseLookupSelectEditor();
                    })
                ),
            configureAdmin: admin =>
                admin.AddEfCoreResource<Category>(categories =>
                {
                    categories.UseTitle(category => category.Name);
                    categories.Events(events =>
                        events.OnQuerying = (context, _) =>
                        {
                            context.Query = context.Query.Where(category =>
                                category.Name != "Beverage"
                            );

                            return Task.CompletedTask;
                        }
                    );
                })
        );
        int beverageId;
        await using (var scope = sut.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
            beverageId = db.Set<Category>().Single(category => category.Name == "Beverage").Id;
        }

        using var client = sut.CreateClient();
        using var getResponse = await client.GetAsync("/stellaradmin/products/create");
        var form = await getResponse.ReadDocumentAsync();
        var token = form.QuerySelector("input[name='__RequestVerificationToken']")!
            .GetAttribute("value")!;

        // Act: post with empty Name (triggers validation re-render) and a filtered-out CategoryId
        using var postResponse = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = token,
                    ["Entity.Name"] = "",
                    ["Entity.CategoryId"] = beverageId.ToString(),
                }
            )
        );
        var html = await postResponse.Content.ReadAsStringAsync();

        // Assert
        await Assert.That(postResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(html).DoesNotContain("Beverage");
    }

    [Test]
    public async Task UseEvents_ResolvesScopedEventsClassWithServices()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            configure: resource => resource.UseEvents<MinPriceQueryEvents>(),
            configureServices: services => services.AddScoped(_ => new MinPriceFilter(30))
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(document.Body!.TextContent).Contains("Banana");
        await Assert.That(document.Body.TextContent).DoesNotContain("Zebra");
    }

    [Test]
    public async Task OnQuerying_AssigningNullQuery_ThrowsArgumentNullException()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.Events(events =>
                events.OnQuerying = (context, _) =>
                {
                    context.Query = null!;

                    return Task.CompletedTask;
                }
            )
        );
        using var scope = sut.Services.CreateScope();
        var dataSource =
            (IResourceCrudDataSource<Product>)
                scope.ServiceProvider.GetRequiredService<IResourceDataSource<Product>>();

        // Act / Assert
        await Assert
            .That(async () => await dataSource.FindAsync("1", CancellationToken.None))
            .Throws<ArgumentNullException>();
    }

    private sealed record MinPriceFilter(int MinimumPrice);

    private sealed class MinPriceQueryEvents(MinPriceFilter filter) : EfCoreResourceEvents<Product>
    {
        public override Task QueryingAsync(
            EfCoreQueryContext<Product> context,
            CancellationToken cancellationToken
        )
        {
            context.Query = context.Query.Where(product => product.Price >= filter.MinimumPrice);

            return Task.CompletedTask;
        }
    }
}
