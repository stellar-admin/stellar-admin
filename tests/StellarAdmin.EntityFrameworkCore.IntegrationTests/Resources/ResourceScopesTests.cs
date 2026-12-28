using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.TestHost;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Testing;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceScopesTests
{
    [Test]
    [Arguments("", "1", "1–1 of 2")]
    [Arguments("?scope=unknown", "1", "1–1 of 2")]
    [Arguments("?scope=AFFORDABLE&search=Apple", "2", "1 record")]
    [Arguments("?scope=all", "1", "1–1 of 4")]
    [Arguments("?scope=expensive&page=2", "4", "2–2 of 2")]
    [Arguments("?scope=expensive&search=Hidden", null, "0 records")]
    public async Task Scope_FiltersWithSearchBeforeCountingAndPaging(
        string query,
        string? key,
        string range
    )
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.Index(index =>
                {
                    index.EnableScopes(scopes =>
                    {
                        scopes.Add("all", "All products");
                        scopes.Add("affordable", "Affordable", product => product.Price < 30);
                        scopes.Add("expensive", "Expensive", product => product.Price >= 30);
                        scopes.DefaultScope = "affordable";
                    });
                    index.EnableSearch(term => product => product.Name.Contains(term));
                    index.AddTable(
                        "table",
                        table =>
                            table.EnablePaging(paging =>
                            {
                                paging.PageSize = 1;
                                paging.PageSizes = [1, 2];
                            })
                    );
                }),
            commands
        );
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products" + query);
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-slot='data-grid-range']")!.TextContent.Trim())
            .IsEqualTo(range);
        await Assert
            .That(document.QuerySelectorAll("#index-page-scopes a[aria-current]").Length)
            .IsEqualTo(1);
        if (key is not null)
        {
            await Assert
                .That(document.QuerySelector("tbody td")!.TextContent.Trim())
                .IsEqualTo(key);
        }
        if (query != "?scope=all")
        {
            await Assert
                .That(
                    commands.Any(sql =>
                        sql.Contains("COUNT(*)")
                        && sql.Contains("\"Price\"")
                        && !sql.Contains("LIMIT")
                    )
                )
                .IsTrue();
            await Assert
                .That(
                    commands.Any(sql =>
                        sql.Contains("LIMIT") && (sql.Contains("< 30") || sql.Contains(">= 30"))
                    )
                )
                .IsEqualTo(key is not null);
        }
    }

    [Test]
    public async Task RepeatedScopes_ReplacesEntriesPredicatesAndDefault()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Index(index =>
            {
                index.EnableScopes(scopes =>
                {
                    scopes.Add("old", "Old scope", product => false);
                    scopes.DefaultScope = "old";
                });
                index.AddTable("table");
            });
            resource.Index(index =>
            {
                index.EnableScopes().Add("all", "All products");
                index.AddTable("table");
            });
        });
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products?scope=old");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(document.QuerySelectorAll("tbody tr").Length).IsEqualTo(4);
        await Assert.That(document.QuerySelectorAll("#index-page-scopes a").Length).IsEqualTo(1);
        await Assert
            .That(document.QuerySelector("#index-page-scopes")!.TextContent)
            .Contains("All products");
    }

    [Test]
    public async Task BeyondScopedResults_RedirectsToFilteredLastPage()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.Index(index =>
            {
                index.EnableScopes(scopes =>
                    scopes.Add("expensive", "Expensive", product => product.Price >= 30)
                );
                index.EnableSearch(term => product => product.Name.Contains(term));
                index.AddTable(
                    "table",
                    table =>
                        table.EnablePaging(paging =>
                        {
                            paging.PageSize = 1;
                            paging.PageSizes = [1, 2];
                        })
                );
            })
        );
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products?scope=expensive&search=Apple&page=4"
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert
            .That(response.Headers.Location?.OriginalString)
            .IsEqualTo("/stellaradmin/products?page=1&search=Apple&scope=expensive");
    }

    [Test]
    public async Task ResourceLevelScopes_InheritedByIndexWhenIndexDoesNotOverride()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.EnableScopes(scopes =>
            {
                scopes.Add("all", "All products", s => s.Description = "Every product.");
                scopes.Add(
                    "affordable",
                    "Affordable",
                    product => product.Price < 30,
                    s => s.Description = "Products below 30."
                );
                scopes.DefaultScope = "affordable";
            });
            resource.Index(index => index.AddTable("table"));
        });
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(document.QuerySelectorAll("tbody tr").Length).IsEqualTo(2);
        await Assert.That(document.QuerySelectorAll("#index-page-scopes a").Length).IsEqualTo(2);
        await Assert
            .That(
                document
                    .QuerySelector("#index-page-scopes a[aria-current]")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Affordable");
    }

    [Test]
    public async Task IndexScopes_OverridesResourceLevelScopes()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.EnableScopes(scopes =>
            {
                scopes.Add("affordable", "Affordable", product => product.Price < 30);
                scopes.DefaultScope = "affordable";
            });
            resource.Index(index =>
            {
                index.EnableScopes(scopes =>
                {
                    scopes.Add("expensive", "Expensive", product => product.Price >= 30);
                    scopes.DefaultScope = "expensive";
                });
                index.AddTable("table");
            });
        });
        using var client = sut.GetTestClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(document.QuerySelectorAll("tbody tr").Length).IsEqualTo(2);
        await Assert.That(document.QuerySelector("tbody td")!.TextContent.Trim()).IsEqualTo("3");
        await Assert
            .That(
                document
                    .QuerySelector("#index-page-scopes a[aria-current]")!
                    .TextContent.Trim()
            )
            .IsEqualTo("Expensive");
    }
}
