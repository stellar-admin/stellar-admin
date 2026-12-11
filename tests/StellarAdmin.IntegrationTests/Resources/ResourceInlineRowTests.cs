using System.Net;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class ResourceInlineRowTests
{
    [Test]
    public async Task InlineEdit_HidesTheTablesEditLinksAndKeepsTheEditPage()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        var index = await client.GetDocumentAsync("/stellaradmin/products");
        var view = await client.GetDocumentAsync("/stellaradmin/products/view/7");

        // Assert
        await Assert.That(index.QuerySelector("a[href*='/view/7']")).IsNotNull();
        await Assert.That(index.QuerySelector("a[href*='/edit/']")).IsNull();
        await Assert.That(view.QuerySelector("a[href*='/edit/7']")).IsNotNull();
    }

    [Test]
    public async Task InlineCreate_HidesCreateLink()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        await Assert.That(document.Body!.TextContent).Contains("Notebook");
        await Assert.That(document.QuerySelector("a[href$='/create']")).IsNull();
    }

    [Test]
    [Arguments("create")]
    [Arguments("edit/7")]
    public async Task InlineOperation_KeepsItsPage(string path)
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync($"/stellaradmin/products/{path}");

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task EditRow_RendersRowInEditMode()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/editrow/7");

        // Assert
        var rows = (await response.ReadRowsAsync()).QuerySelectorAll("tbody > tr");
        await Assert.That(rows.Length).IsEqualTo(1);
        await Assert.That(rows[0].GetAttribute("data-key")).IsEqualTo("7");
        await Assert.That(rows[0].HasAttribute("data-editing")).IsTrue();
        await Assert
            .That(rows[0].RequiredElement("input[name='rows[7].Name']").GetAttribute("value"))
            .IsEqualTo("Notebook");
        await Assert.That(rows[0].QuerySelector("input[name='rows[7].Price']")).IsNotNull();
        await Assert
            .That(rows[0].RequiredElement("[data-row-save]").GetAttribute("hx-post"))
            .IsEqualTo("/stellaradmin/products/editrow/7");
        await Assert
            .That(rows[0].QuerySelector("input[name='__RequestVerificationToken']"))
            .IsNotNull();
        await Assert.That(rows[0].QuerySelector("[data-row-cancel]")).IsNotNull();
    }

    [Test]
    public async Task EditRow_SaveKeepingInPlace_UpdatesAndRendersDisplayRow()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
                ConfigureInlineRows(
                    resource,
                    edit: inline => inline.AfterSave = InlineRowAfterSave.KeepInPlace
                )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[7].Name"] = "Fountain pen";
        values["rows[7].Price"] = "12.00";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/editrow/7", content);

        // Assert
        var rows = (await response.ReadRowsAsync()).QuerySelectorAll("tbody > tr");
        await Assert.That(state.Products[0].Name).IsEqualTo("Fountain pen");
        await Assert.That(rows.Length).IsEqualTo(1);
        await Assert.That(rows[0].GetAttribute("data-key")).IsEqualTo("7");
        await Assert.That(rows[0].HasAttribute("data-editing")).IsFalse();
        await Assert.That(rows[0].TextContent).Contains("Fountain pen");
        await Assert.That(state.ListRequests[^1].Keys).IsEquivalentTo(["7"]);
        await Assert.That(state.ListRequests[^1].Paging).IsNull();
    }

    [Test]
    public async Task EditRow_SaveWithInvalidValue_RendersErrorUnderCell()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(state, ConfigureInlineRows);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[7].Name"] = "Notebook";
        values["rows[7].Price"] = "0";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/editrow/7", content);

        // Assert
        var document = await response.ReadRowsAsync();
        var row = document.RequiredElement("tr[data-key='7']");
        await Assert.That(row.HasAttribute("data-editing")).IsTrue();
        await Assert
            .That(row.RequiredElement(".sa-cell-error").Id)
            .IsEqualTo("rows_7__Price-error");
        await Assert.That(document.QuerySelector(".sa-row-message")).IsNull();
        await Assert.That(state.UpdateCalls).IsEqualTo(0);
    }

    [Test]
    public async Task EditRow_SaveRejectedByHandler_RendersRowMessage()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            UpdateResult = ResourceOperationResult.ValidationFailed(null, "Notebooks are locked."),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(state, ConfigureInlineRows);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[7].Name"] = "Notebook";
        values["rows[7].Price"] = "9.00";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/editrow/7", content);

        // Assert
        var rows = (await response.ReadRowsAsync()).QuerySelectorAll("tbody > tr");
        await Assert.That(rows.Length).IsEqualTo(2);
        await Assert.That(rows[0].HasAttribute("data-editing")).IsTrue();
        await Assert.That(rows[1].ClassList.Contains("sa-row-message")).IsTrue();
        await Assert
            .That(rows[1].RequiredElement("[role='alert']").TextContent.Trim())
            .IsEqualTo("Notebooks are locked.");
        await Assert.That(rows[1].RequiredElement("td").GetAttribute("colspan")).IsEqualTo("3");
    }

    [Test]
    public async Task EditRow_Save_BindsOnlyEditFields()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                {
                    edit.Fields(fields => fields.Add(product => product.Name));
                });
                resource.Index(index =>
                    index.AddTable("table", table => table.EnableInlineEditing())
                );
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/create");
        values["rows[7].Name"] = "Fountain pen";
        values["rows[7].Price"] = "99.00";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/editrow/7", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.Products[0].Name).IsEqualTo("Fountain pen");
        await Assert.That(state.Products[0].Price).IsEqualTo(8.50m);
    }

    [Test]
    public async Task EditRow_WithUnknownKey_ReturnsNotFound()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureInlineRows
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[99].Name"] = "Fountain pen";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var get = await client.GetAsync("/stellaradmin/products/editrow/99");
        using var post = await client.PostAsync("/stellaradmin/products/editrow/99", content);

        // Assert
        await Assert.That(get.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(post.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    [Arguments("editrow/7")]
    [Arguments("createrow")]
    public async Task RowRequests_WithoutInlineRows_ReturnNotFound(string path)
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Name))
                );
            }
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync($"/stellaradmin/products/{path}");

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task CreateRow_RendersNewRowInEditMode()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/createrow");

        // Assert
        var rows = (await response.ReadRowsAsync()).QuerySelectorAll("tbody > tr");
        await Assert.That(rows.Length).IsEqualTo(1);
        await Assert.That(rows[0].GetAttribute("data-key")).IsEqualTo("new");
        await Assert.That(rows[0].HasAttribute("data-editing")).IsTrue();
        await Assert.That(rows[0].QuerySelector("input[name='rows[new].Name']")).IsNotNull();
        await Assert
            .That(rows[0].RequiredElement("[data-row-save]").GetAttribute("hx-post"))
            .IsEqualTo("/stellaradmin/products/createrow");
    }

    [Test]
    public async Task CreateRow_SaveKeepingInPlace_CreatesAndRendersDisplayRow()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(state, KeepCreatedInPlace);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[new].Name"] = "Fountain pen";
        values["rows[new].Price"] = "12.00";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/createrow", content);

        // Assert
        var rows = (await response.ReadRowsAsync()).QuerySelectorAll("tbody > tr");
        await Assert.That(state.Products.Count).IsEqualTo(2);
        await Assert.That(rows.Length).IsEqualTo(1);
        await Assert.That(rows[0].GetAttribute("data-key")).IsEqualTo("2");
        await Assert.That(rows[0].HasAttribute("data-editing")).IsFalse();
        await Assert.That(rows[0].TextContent).Contains("Fountain pen");
    }

    [Test]
    public async Task CreateRow_SaveWithInvalidValue_RendersNewRowWithError()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(state, ConfigureInlineRows);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[new].Name"] = "";
        values["rows[new].Price"] = "12.00";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/createrow", content);

        // Assert
        var row = (await response.ReadRowsAsync()).RequiredElement("tr[data-key='new']");
        await Assert.That(row.HasAttribute("data-editing")).IsTrue();
        await Assert
            .That(row.RequiredElement(".sa-cell-error").Id)
            .IsEqualTo("rows_new__Name-error");
        await Assert
            .That(row.RequiredElement("input[name='rows[new].Price']").GetAttribute("value"))
            .IsEqualTo("12.00");
        await Assert.That(state.Products.Count).IsEqualTo(1);
    }

    [Test]
    public async Task CreateRow_SaveKeepingInPlaceWithoutKey_RefreshesPage()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)])
        {
            CreateResult = ResourceOperationResult.Success(),
        };
        await using var sut = await StellarAdminTestHost.CreateAsync(state, KeepCreatedInPlace);
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[new].Name"] = "Fountain pen";
        values["rows[new].Price"] = "12.00";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/createrow", content);

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Headers.GetValues("HX-Refresh")).IsEquivalentTo(["true"]);
    }

    [Test]
    public async Task InlineCreate_RendersAddButtonsInHeaderAndGrid()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        var header = document
            .QuerySelectorAll("[data-row-add]")
            .Single(button => button.Closest("table") is null);
        await Assert
            .That(header.GetAttribute("hx-get"))
            .IsEqualTo("/stellaradmin/products/createrow");
        await Assert
            .That(header.GetAttribute("hx-target"))
            .IsEqualTo("#index-page-grid .sa-table-add-row");
        await Assert.That(header.GetAttribute("hx-swap")).IsEqualTo("afterend");
        var rows = document.QuerySelectorAll("#index-page-grid tbody > tr");
        await Assert.That(rows[0].ClassList.Contains("sa-table-add-row")).IsTrue();
        var add = rows[0].RequiredElement("[data-row-add]");
        await Assert.That(add.GetAttribute("hx-get")).IsEqualTo("/stellaradmin/products/createrow");
        await Assert.That(add.GetAttribute("hx-target")).IsEqualTo("closest tr");
        await Assert.That(add.GetAttribute("hx-swap")).IsEqualTo("afterend");
        await Assert.That(add.GetAttribute("hx-select")).IsEmpty();
    }

    [Test]
    public async Task InlineCreate_WithHeaderButtonAtBottom_AddsLastInGrid()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
                ConfigureInlineRows(
                    resource,
                    create: inline =>
                    {
                        inline.AddButton = InlineAddButton.Header;
                        inline.Position = InlineCreatePosition.Bottom;
                    }
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        var add = document.RequiredElement("[data-row-add]");
        await Assert
            .That(add.GetAttribute("hx-target"))
            .IsEqualTo("#index-page-grid .sa-table-body");
        await Assert.That(add.GetAttribute("hx-swap")).IsEqualTo("beforeend");
        await Assert.That(document.QuerySelector(".sa-table-add-row")).IsNull();
    }

    [Test]
    public async Task InlineCreate_WithGridButtonAtBottom_RendersOnlyLastAddRow()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
                ConfigureInlineRows(
                    resource,
                    create: inline =>
                    {
                        inline.AddButton = InlineAddButton.Grid;
                        inline.Position = InlineCreatePosition.Bottom;
                    }
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        var add = document.RequiredElement("[data-row-add]");
        await Assert
            .That(add.Closest("tr"))
            .IsEqualTo(document.QuerySelectorAll("#index-page-grid tbody > tr").Last());
        await Assert.That(add.GetAttribute("hx-swap")).IsEqualTo("beforebegin");
        await Assert.That(document.QuerySelectorAll("[data-row-add]").Length).IsEqualTo(1);
    }

    [Test]
    [Arguments(true, true, "edit create")]
    [Arguments(false, true, "create")]
    [Arguments(true, false, "edit")]
    [Arguments(false, false, "")]
    public async Task InlineRows_MarkGridWithOperationsThatDimOtherRows(
        bool editDims,
        bool createDims,
        string expected
    )
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
                ConfigureInlineRows(
                    resource,
                    create: inline => inline.DimOtherRows = createDims,
                    edit: inline => inline.DimOtherRows = editDims
                )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products");

        // Assert
        await Assert
            .That(document.RequiredElement("#index-page-grid").GetAttribute("data-inline-dim"))
            .IsEqualTo(expected);
    }

    [Test]
    [Arguments(null, false, "Product added")]
    [Arguments(null, true, "New Product in stock")]
    [Arguments("Saved to the catalogue", true, "Saved to the catalogue")]
    public async Task CreateRow_Save_SendsCreatedToast(
        string? message,
        bool configureLabels,
        string expected
    )
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                ConfigureInlineRows(resource);
                resource.Index(index =>
                {
                    index.CreatedMessage = message;
                    index.AddTable("table");
                });
            },
            admin =>
            {
                if (configureLabels)
                {
                    admin.ConfigureResourceLabels(labels =>
                        labels.Index(index =>
                        {
                            index.CreatedMessage = resource =>
                                $"New {resource.SingularLabel} in stock";
                        })
                    );
                }
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[new].Name"] = "Fountain pen";
        values["rows[new].Price"] = "12.00";
        // A script's request, whose toasts come back in a header
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/stellaradmin/products/createrow"
        )
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("Sec-Fetch-Mode", "cors");

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        await Assert
            .That(response.Headers.GetValues("SA-Toasts").Single())
            .IsEqualTo($$"""[{"title":"{{expected}}","type":"success"}]""");
    }

    [Test]
    public async Task Index_WithPageQuery_CarriesItToRowRequests()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureSearchableInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync(
            "/stellaradmin/products?search=note&sortBy=Name&sortDirection=desc"
        );

        // Assert
        var query = "?search=note&sortBy=Name&sortDirection=desc";
        await Assert
            .That(document.RequiredElement("[data-row-edit]").GetAttribute("hx-get"))
            .IsEqualTo("/stellaradmin/products/editrow/7" + query);
        await Assert
            .That(
                document
                    .QuerySelectorAll("[data-row-add]")
                    .Select(button => button.GetAttribute("hx-get"))
            )
            .IsEquivalentTo([
                "/stellaradmin/products/createrow" + query,
                "/stellaradmin/products/createrow" + query,
            ]);
    }

    [Test]
    public async Task EditRow_WithPageQuery_CarriesItToSave()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            ConfigureSearchableInlineRows
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/editrow/7?page=2&search=note"
        );

        // Assert
        var row = (await response.ReadRowsAsync()).RequiredElement("tr[data-key='7']");
        await Assert
            .That(row.RequiredElement("[data-row-save]").GetAttribute("hx-post"))
            .IsEqualTo("/stellaradmin/products/editrow/7?page=2&search=note");
    }

    [Test]
    public async Task EditRow_Save_ReloadsGridForPageQuery()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m), new(8, "Atlas", 30m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            ConfigureSearchableInlineRows
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[7].Name"] = "Notepad";
        values["rows[7].Price"] = "9.00";

        // Act
        using var response = await PostRowAsync(
            client,
            "/stellaradmin/products/editrow/7?search=note",
            values
        );

        // Assert
        var document = await response.ReadDocumentAsync();
        var rows = document.QuerySelectorAll("#index-page-data-grid tbody > tr[data-key]");
        await Assert.That(state.Products[0].Name).IsEqualTo("Notepad");
        await Assert.That(rows.Select(row => row.GetAttribute("data-key"))).IsEquivalentTo(["7"]);
        await Assert.That(rows[0].TextContent).Contains("Notepad");
        await Assert.That(state.ListRequests[^1].Search).IsEqualTo("note");
        await Assert
            .That(response.Headers.GetValues("HX-Retarget").Single())
            .IsEqualTo("#index-page-data-grid");
        await Assert.That(response.Headers.GetValues("HX-Reswap").Single()).IsEqualTo("outerHTML");
        await Assert
            .That(response.Headers.GetValues("HX-Reselect").Single())
            .IsEqualTo("#index-page-data-grid");
        await Assert.That(response.Headers.GetValues("SA-Saved-Row").Single()).IsEqualTo("7");
        await Assert.That(response.Headers.Contains("SA-Toasts")).IsFalse();
    }

    [Test]
    public async Task EditRow_SaveNoLongerShown_ReloadsGridWithToast()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m), new(8, "Atlas", 30m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            ConfigureSearchableInlineRows
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[7].Name"] = "Fountain pen";
        values["rows[7].Price"] = "9.00";

        // Act
        using var response = await PostRowAsync(
            client,
            "/stellaradmin/products/editrow/7?search=note",
            values
        );

        // Assert
        var document = await response.ReadDocumentAsync();
        await Assert
            .That(document.QuerySelectorAll("#index-page-data-grid tbody > tr[data-key]"))
            .IsEmpty();
        await Assert.That(response.Headers.Contains("SA-Saved-Row")).IsFalse();
        await Assert
            .That(response.Headers.GetValues("SA-Toasts").Single())
            .IsEqualTo(
                """[{"title":"Product saved","description":"It isn\u0027t on this page with the current search, scope and sort.","type":"success"}]"""
            );
    }

    [Test]
    [Arguments("Notepad", "Product added", true)]
    [Arguments("Fountain pen", "Product added", false)]
    public async Task CreateRow_Save_ReloadsGridForPageQuery(string name, string toast, bool shown)
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            ConfigureSearchableInlineRows
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[new].Name"] = name;
        values["rows[new].Price"] = "12.00";

        // Act
        using var response = await PostRowAsync(
            client,
            "/stellaradmin/products/createrow?search=note",
            values
        );

        // Assert
        var document = await response.ReadDocumentAsync();
        var keys = document
            .QuerySelectorAll("#index-page-data-grid tbody > tr[data-key]")
            .Select(row => row.GetAttribute("data-key"));
        await Assert.That(state.Products.Count).IsEqualTo(2);
        await Assert.That(keys).IsEquivalentTo(shown ? new[] { "7", "2" } : ["7"]);
        await Assert.That(response.Headers.Contains("SA-Saved-Row")).IsEqualTo(shown);
        await Assert
            .That(response.Headers.GetValues("SA-Toasts").Single())
            .IsEqualTo(
                shown
                    ? $$"""[{"title":"{{toast}}","type":"success"}]"""
                    : $$"""[{"title":"{{toast}}","description":"It isn\u0027t on this page with the current search, scope and sort.","type":"success"}]"""
            );
    }

    [Test]
    public async Task EditRow_SaveNoLongerShown_UsesConfiguredMessages()
    {
        // Arrange
        await using var sut = await StellarAdminTestHost.CreateAsync(
            new ProductState([new(7, "Notebook", 8.50m)]),
            resource =>
            {
                ConfigureSearchableInlineRows(resource);
                resource.Index(index =>
                {
                    index.SavedMessage = "Stock updated";
                    index.NotShownMessage = "Clear the search to see it.";
                    index.AddTable("table");
                });
            },
            admin =>
                admin.ConfigureResourceLabels(labels =>
                    labels.Index(index =>
                    {
                        index.SavedMessage = resource => "Ignored";
                        index.NotShownMessage = resource => "Ignored";
                    })
                )
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products");
        values["rows[7].Name"] = "Fountain pen";
        values["rows[7].Price"] = "9.00";

        // Act
        using var response = await PostRowAsync(
            client,
            "/stellaradmin/products/editrow/7?search=note",
            values
        );

        // Assert
        await Assert
            .That(response.Headers.GetValues("SA-Toasts").Single())
            .IsEqualTo(
                """[{"title":"Stock updated","description":"Clear the search to see it.","type":"success"}]"""
            );
    }

    [Test]
    public async Task EditRow_SelectEditor_RendersCompactSelectAndClearsOptionalValueOnSave()
    {
        // Arrange
        var store = new InlineSelectStore([new(7, "Notebook", Cabin.Business)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(configureAdmin: admin =>
        {
            admin.Services.AddSingleton(store);
            admin.AddResource<InlineSelectRecord>(
                "items",
                resource =>
                {
                    resource.UseDataSource<InlineSelectDataSource>();
                    resource.UseKey(record => record.Id);
                    resource.AllowEdit(edit =>
                        edit.Fields(fields =>
                        {
                            fields.Add(record => record.Name);
                            fields
                                .Add(record => record.Cabin)
                                .UseSelectEditor(select => select.EnableSearch());
                        })
                    );
                    resource.Index(index =>
                        index.AddTable(
                            "table",
                            table =>
                            {
                                table.Columns(columns =>
                                {
                                    columns.Add(record => record.Name);
                                    columns.Add(record => record.Cabin);
                                });
                                table.EnableInlineEditing(inline =>
                                    inline.AfterSave = InlineRowAfterSave.KeepInPlace
                                );
                            }
                        )
                    );
                }
            );
        });
        using var client = sut.CreateClient();

        // Act
        using var editRowResponse = await client.GetAsync("/stellaradmin/items/editrow/7");
        var editRow = (await editRowResponse.ReadRowsAsync()).RequiredElement("tr[data-key='7']");
        var values = await PrepareForm(client, "/stellaradmin/items/editrow/7");
        values["rows[7].Name"] = "Notebook";
        values["__sa_select.rows[7].Cabin"] = "true";
        using var saveResponse = await PostRowAsync(
            client,
            "/stellaradmin/items/editrow/7",
            values
        );

        // Assert
        var select = editRow.RequiredElement("ui-select[name='rows[7].Cabin']");
        await Assert.That(select.ClassList.Contains("sa-cell-editor")).IsTrue();
        await Assert.That(select.Closest("[data-slot='field']")).IsNull();
        await Assert
            .That(select.RequiredElement("[data-slot='select-trigger']").GetAttribute("data-size"))
            .IsEqualTo("sm");
        await Assert.That(select.QuerySelector("ui-select-clear")).IsNotNull();
        await Assert.That(saveResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(store.Records[0].Cabin).IsNull();
    }

    [Test]
    public async Task EditRow_SaveReplacingKeyKeepingInPlace_LoadsAndRendersReplacementRow()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<Product, KeyReplacingProductEditHandler>(builder =>
                    builder.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    })
                );
                resource.Index(index =>
                    index.AddTable(
                        "table",
                        table =>
                            table.EnableInlineEditing(inline =>
                                inline.AfterSave = InlineRowAfterSave.KeepInPlace
                            )
                    )
                );
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/editrow/7");
        values["rows[7].Name"] = "Fountain pen";
        values["rows[7].Price"] = "12.00";
        using var content = new FormUrlEncodedContent(values);

        // Act
        using var response = await client.PostAsync("/stellaradmin/products/editrow/7", content);

        // Assert
        var rows = (await response.ReadRowsAsync()).QuerySelectorAll("tbody > tr");
        await Assert.That(rows.Length).IsEqualTo(1);
        await Assert.That(rows[0].GetAttribute("data-key")).IsEqualTo("42");
        await Assert.That(rows[0].TextContent).Contains("Fountain pen");
        await Assert.That(state.ListRequests[^1].Keys).IsEquivalentTo(["42"]);
    }

    [Test]
    public async Task EditRow_SaveReplacingKeyReloadingGrid_HighlightsReplacementRow()
    {
        // Arrange
        var state = new ProductState([new(7, "Notebook", 8.50m)]);
        await using var sut = await StellarAdminTestHost.CreateAsync(
            state,
            resource =>
            {
                resource.UseKey(product => product.Id);
                resource.AllowEdit<Product, KeyReplacingProductEditHandler>(builder =>
                    builder.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Price);
                    })
                );
                resource.Index(index =>
                    index.AddTable("table", table => table.EnableInlineEditing())
                );
            }
        );
        using var client = sut.CreateClient();
        var values = await PrepareForm(client, "/stellaradmin/products/editrow/7");
        values["rows[7].Name"] = "Fountain pen";
        values["rows[7].Price"] = "12.00";

        // Act
        using var response = await PostRowAsync(
            client,
            "/stellaradmin/products/editrow/7",
            values
        );

        // Assert
        var document = await response.ReadDocumentAsync();
        var rows = document.QuerySelectorAll("#index-page-data-grid tbody > tr[data-key]");
        await Assert
            .That(rows.Select(row => row.GetAttribute("data-key")!))
            .IsEquivalentTo(["42"]);
        await Assert.That(rows[0].TextContent).Contains("Fountain pen");
        await Assert.That(response.Headers.GetValues("SA-Saved-Row").Single()).IsEqualTo("42");
        await Assert.That(response.Headers.Contains("SA-Toasts")).IsFalse();
    }

    private sealed class KeyReplacingProductEditHandler(ProductState state)
        : IResourceEditHandler<Product>
    {
        public Task<Product?> FindAsync(string id, CancellationToken cancellationToken) =>
            Task.FromResult(
                state
                    .Products.Where(product => product.Id.ToString() == id)
                    .Select(product => new Product(product.Id, product.Name, product.Price))
                    .FirstOrDefault()
            );

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            Product model,
            CancellationToken cancellationToken
        )
        {
            var index = state.Products.FindIndex(product => product.Id.ToString() == id);
            if (index < 0)
            {
                return Task.FromResult(ResourceOperationResult.NotFound());
            }

            state.Products[index] = new Product(42, model.Name, model.Price);
            return Task.FromResult(ResourceOperationResult.Success("42"));
        }
    }

    private sealed class InlineSelectRecord(int id, string name, Cabin? cabin)
    {
        public Cabin? Cabin { get; set; } = cabin;

        public int Id { get; set; } = id;

        public string Name { get; set; } = name;

        public InlineSelectRecord()
            : this(0, "", null) { }
    }

    private sealed class InlineSelectStore(List<InlineSelectRecord> records)
    {
        public List<InlineSelectRecord> Records { get; } = records;
    }

    private sealed class InlineSelectDataSource(InlineSelectStore store)
        : IResourceDataSource<InlineSelectRecord>,
            IResourceEditHandler<InlineSelectRecord>
    {
        public Task<InlineSelectRecord?> FindAsync(
            string id,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                store
                    .Records.Where(record => record.Id.ToString() == id)
                    .Select(record => new InlineSelectRecord(record.Id, record.Name, record.Cabin))
                    .FirstOrDefault()
            );

        public Task<ResourceListResult<InlineSelectRecord>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new ResourceListResult<InlineSelectRecord>(store.Records, store.Records.Count)
            );

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            InlineSelectRecord model,
            CancellationToken cancellationToken
        )
        {
            var existing = store.Records.Single(record => record.Id.ToString() == id);
            existing.Name = model.Name;
            existing.Cabin = model.Cabin;
            return Task.FromResult(ResourceOperationResult.Success());
        }
    }

    // A script's request, whose toasts come back in a header
    private static async Task<HttpResponseMessage> PostRowAsync(
        HttpClient client,
        string url,
        Dictionary<string, string> values
    )
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new FormUrlEncodedContent(values),
        };
        request.Headers.Add("Sec-Fetch-Mode", "cors");

        return await client.SendAsync(request);
    }

    private static void KeepCreatedInPlace(ResourceBuilder<Product> resource) =>
        ConfigureInlineRows(
            resource,
            create: inline => inline.AfterSave = InlineRowAfterSave.KeepInPlace
        );

    private static void ConfigureSearchableInlineRows(ResourceBuilder<Product> resource)
    {
        ConfigureInlineRows(resource);
        resource.Index(index =>
        {
            index.EnableSearch();
            index.AddTable("table");
        });
    }

    private static void ConfigureInlineRows(ResourceBuilder<Product> resource) =>
        ConfigureInlineRows(resource, create: null);

    private static void ConfigureInlineRows(
        ResourceBuilder<Product> resource,
        Action<ResourceInlineCreateBuilder>? create = null,
        Action<ResourceInlineEditBuilder>? edit = null
    )
    {
        resource.UseKey(product => product.Id);
        resource.AllowView(view => view.Fields(fields => fields.Add(product => product.Name)));
        resource.AllowDelete();
        resource.AllowEdit(builder =>
        {
            builder.Fields(fields =>
            {
                fields.Add(product => product.Name);
                fields.Add(product => product.Price);
            });
        });
        resource.Index(index =>
            index.AddTable(
                "table",
                table => table.EnableInlineEditing(inline => edit?.Invoke(inline))
            )
        );
        resource.AllowCreate(builder =>
        {
            builder.Fields(fields =>
            {
                fields.Add(product => product.Name);
                fields.Add(product => product.Price);
            });
        });
        resource.Index(index =>
            index.AddTable(
                "table",
                table => table.EnableInlineCreate(inline => create?.Invoke(inline))
            )
        );
    }
}
