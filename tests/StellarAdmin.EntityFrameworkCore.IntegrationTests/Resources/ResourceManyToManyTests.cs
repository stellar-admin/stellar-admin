using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Fixtures;
using StellarAdmin.EntityFrameworkCore.IntegrationTests.Infrastructure;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Displays;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;
using StellarAdmin.Testing;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.EntityFrameworkCore.IntegrationTests.Resources;

public class ResourceManyToManyTests
{
    [Test]
    [Arguments("checkboxGroup")]
    [Arguments("toggleGroup")]
    public async Task ChoiceEditor_Edit_ChecksTheRelatedEntities(string editor)
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit =>
                edit.Fields(editor == "checkboxGroup" ? UseCheckboxGroup : UseToggleGroup)
            )
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        var checkboxes = document.QuerySelectorAll("input[type='checkbox'][name='Entity.Tags']");
        await Assert
            .That(checkboxes.Select(checkbox => checkbox.GetAttribute("value")))
            .IsEquivalentTo(["1", "2", "3"]);
        await Assert
            .That(
                checkboxes
                    .Where(checkbox => checkbox.HasAttribute("checked"))
                    .Select(checkbox => checkbox.GetAttribute("value"))
            )
            .IsEquivalentTo(["1", "2"]);
        await Assert.That(checkboxes.Any(checkbox => checkbox.HasAttribute("disabled"))).IsFalse();
    }

    [Test]
    public async Task CheckboxGroup_EditPost_ReplacesTheRelatedEntities()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(UseCheckboxGroup))
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        values.Add(new("Entity.Tags", "2"));
        values.Add(new("Entity.Tags", "3"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([2, 3]);
        await Assert.That(await CountTags(sut)).IsEqualTo(3);
    }

    [Test]
    public async Task CheckboxGroup_EditPostWithoutValues_RemovesTheRelatedEntities()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(UseCheckboxGroup))
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(await ReadTagIds(sut, 2)).IsEmpty();
        await Assert.That(await CountTags(sut)).IsEqualTo(3);
    }

    [Test]
    public async Task EditPost_WithUnknownKey_ShowsTheErrorWithoutSaving()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(UseCheckboxGroup))
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        values.Add(new("Entity.Tags", "3"));
        values.Add(new("Entity.Tags", "99"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Tags']")!.TextContent)
            .Contains("'99' is not a valid choice.");
        await Assert
            .That(
                document
                    .QuerySelectorAll("input[type='checkbox'][name='Entity.Tags'][checked]")
                    .Select(checkbox => checkbox.GetAttribute("value"))
            )
            .IsEquivalentTo(["3"]);
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([1, 2]);
    }

    [Test]
    public async Task EditPost_OverMaxLength_ShowsTheErrorWithoutSaving()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(UseCheckboxGroup))
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        values.Add(new("Entity.Tags", "1"));
        values.Add(new("Entity.Tags", "2"));
        values.Add(new("Entity.Tags", "3"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Tags']")!.TextContent)
            .Contains("Tags");
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([1, 2]);
    }

    [Test]
    public async Task CreatePost_LinksTheExistingRelatedEntities()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowCreate(create =>
                create.Fields(fields =>
                {
                    fields.Add(product => product.Name);
                    fields.Add(product => product.Price);
                    UseCheckboxGroup(fields);
                })
            )
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/create")).ToList();
        values.Add(new("Entity.Name", "Tagged"));
        values.Add(new("Entity.Price", "15"));
        values.Add(new("Entity.Tags", "1"));
        values.Add(new("Entity.Tags", "3"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/create",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var created = await db.Set<Product>()
            .Include(product => product.Tags)
            .SingleAsync(product => product.Name == "Tagged");
        await Assert.That(created.Tags.Select(tag => tag.Id)).IsEquivalentTo([1, 3]);
        await Assert.That(await CountTags(sut)).IsEqualTo(3);
    }

    [Test]
    public async Task LookupSelect_Edit_PostsTheRelatedKeysAndShowsTheirTitles()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(UseLookupSelect))
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        var editor = document.QuerySelector("admin-lookup-select")!;
        var select = editor.QuerySelector("ui-select[name='Entity.Tags']")!;
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("1, 2");
        await Assert
            .That(
                editor
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value"))
            )
            .IsEquivalentTo(["1", "2"]);
        await Assert.That(editor.TextContent).Contains("Sale");
        await Assert.That(editor.TextContent).Contains("Seasonal");
    }

    [Test]
    public async Task EditPost_ValidationAttributeUsingServices_ShowsTheErrorWithoutSaving()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource => resource.AllowEdit(edit => edit.Fields(UseCheckboxGroup)),
            configureAdmin: admin => admin.Services.AddSingleton(new ReservedTags(3))
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        values.Add(new("Entity.Tags", "3"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Tags']")!.TextContent)
            .Contains("can't include a reserved tag");
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([1, 2]);
    }

    [Test]
    public async Task LookupSelect_PinnedSelected_ConvertsTheKeysToTheRelatedKeyType()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(UseLookupSelect))
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/stellaradmin/products/lookupselect?form=edit&field=Tags&selected=3&selected=1"
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var pinned = document.QuerySelector("ui-select-group[data-lookup-select='pinned']")!;
        await Assert.That(pinned.TextContent).Contains("Organic");
        await Assert.That(pinned.TextContent).Contains("Sale");
    }

    [Test]
    public async Task LookupSelect_EditPost_ReplacesTheRelatedEntities()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(UseLookupSelect))
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        values.Add(new("Entity.Tags", "3"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([3]);
    }

    [Test]
    public async Task InlineEditRow_ReplacesTheRelatedEntities()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
        {
            resource.Index(index =>
                index.AddTable(
                    "table",
                    table =>
                    {
                        table.Columns(columns =>
                            columns.Add(
                                product => product.Tags,
                                column =>
                                    column.UseDisplay<BadgeDisplay>(badge =>
                                        badge.UseText<Tag>(tag => tag.Name)
                                    )
                            )
                        );
                        table.EnableInlineEditing();
                    }
                )
            );
            resource.AllowDelete();
            resource.AllowEdit(edit =>
            {
                edit.Fields(UseCheckboxGroup);
            });
        });
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products")).ToList();
        values.Add(new("rows[2].Tags", "3"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/editrow/2",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.IsSuccessStatusCode).IsTrue();
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([3]);
    }

    private static async Task<int> CountTags(WebApplication sut)
    {
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        return await db.Set<Tag>().CountAsync();
    }

    private static async Task<int[]> ReadTagIds(WebApplication sut, int number)
    {
        using var scope = sut.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        return await db.Set<Product>()
            .Where(product => product.Number == number)
            .SelectMany(product => product.Tags)
            .Select(tag => tag.Id)
            .ToArrayAsync();
    }

    [Test]
    public async Task Edit_WithCustomEditor_Starts()
    {
        // Arrange

        // Act
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit =>
                edit.Fields(fields => fields.Add(product => product.Tags).UseEditor<TagEditor>())
            )
        );

        // Assert
        var options = sut.Services.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;
        await Assert.That(options.Edit!.Fields.Single().Editor).IsTypeOf<TagEditor>();
    }

    [Test]
    public async Task Edit_WithSingleValueEditor_LogsProblem()
    {
        // Arrange

        // Act
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit =>
                edit.Fields(fields =>
                    fields
                        .Add(product => product.Tags)
                        .UseNativeSelectEditor(select =>
                            select.UseItems<Tag>(tag => tag.Id, tag => tag.Name)
                        )
                )
            )
        );

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Message.Contains(
                        "because Product.Tags is a many-to-many field, and its editor selects one item."
                    )
                )
            )
            .IsTrue();
        var options = sut.Services.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;
        await Assert.That(options.Edit!.Fields).IsEmpty();
    }

    [Test]
    public async Task Edit_WithoutEditor_UsesLookupSelectOfTagResource()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Tags))
                ),
            configureAdmin: admin => admin.AddEfCoreResource<Tag>()
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        var select = document.QuerySelector("admin-lookup-select ui-select[name='Entity.Tags']")!;
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("1, 2");
        await Assert
            .That(
                select
                    .QuerySelectorAll("ui-select-item")
                    .Select(item => item.GetAttribute("value"))
            )
            .IsEquivalentTo(["1", "2"]);
    }

    [Test]
    public async Task EditPost_WithoutEditor_ReplacesTheRelatedEntities()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
                resource.AllowEdit(edit =>
                    edit.Fields(fields => fields.Add(product => product.Tags))
                ),
            configureAdmin: admin => admin.AddEfCoreResource<Tag>()
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        values.Add(new("Entity.Tags", "3"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([3]);
    }

    [Test]
    public async Task Edit_WithoutEditorOrResource_LeavesFieldOutAndLogsProblem()
    {
        // Arrange

        // Act
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit => edit.Fields(fields => fields.Add(product => product.Tags)))
        );

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        var options = sut.Services.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;
        await Assert.That(options.Edit!.Fields).IsEmpty();
        await Assert
            .That(
                logs.ConfigurationProblems.Any(log =>
                    log.Level == LogLevel.Warning
                    && log.Message.Contains(
                        "because it has no editor, and no resource is registered for Tag."
                    )
                )
            )
            .IsTrue();
    }

    [Test]
    public async Task InlineEditRow_WithoutEditor_UsesLookupSelectOfTagResource()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource =>
            {
                resource.Index(index =>
                    index.AddTable(
                        "table",
                        table =>
                        {
                            table.Columns(columns =>
                            {
                                columns.Add(product => product.Name);
                                columns.Add(
                                    product => product.Tags,
                                    column =>
                                        column.UseDisplay<BadgeDisplay>(badge =>
                                            badge.UseText<Tag>(tag => tag.Name)
                                        )
                                );
                            });
                            table.EnableInlineEditing();
                        }
                    )
                );
                resource.AllowEdit(edit =>
                {
                    edit.Fields(fields =>
                    {
                        fields.Add(product => product.Name);
                        fields.Add(product => product.Tags);
                    });
                });
            },
            configureAdmin: admin => admin.AddEfCoreResource<Tag>()
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/editrow/2");

        // Assert
        var logs = sut.Services.GetRequiredService<RecordingLoggerProvider>();
        var options = sut.Services.GetRequiredService<IOptions<ResourceOptions<Product>>>().Value;
        await Assert.That(logs.ConfigurationProblems).IsEmpty();
        await Assert
            .That(options.Edit?.Fields.Select(field => field.FieldName))
            .IsEquivalentTo(["Name", "Tags"]);
        await Assert
            .That(options.Edit!.Fields.Single(field => field.FieldName == "Tags").Editor)
            .IsTypeOf<LookupSelectEditor<Product>>();
        var select = document.QuerySelector("admin-lookup-select ui-select[name='rows[2].Tags']")!;
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("1, 2");
    }

    [Test]
    public async Task SelectEditor_ManyToManyEdit_RendersSelectedAndReplacesOrClearsOnPost()
    {
        // Arrange
        await using var sut = await EfCoreTestHost.CreateAsync(resource =>
            resource.AllowEdit(edit =>
                edit.Fields(fields =>
                    fields
                        .Add(product => product.Tags)
                        .UseSelectEditor(select =>
                        {
                            select.UseItems<Tag>(tag => tag.Id, tag => tag.Name);
                            select.ShowSelectAll = true;
                        })
                )
            )
        );
        using var client = sut.CreateClient();

        // Act
        var document = await client.GetDocumentAsync("/stellaradmin/products/edit/2");

        var replaceValues = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        replaceValues.Add(new("Entity.Tags", "2"));
        replaceValues.Add(new("Entity.Tags", "3"));
        using var replaceResponse = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(replaceValues)
        );
        var replacedTags = await ReadTagIds(sut, 2);

        var clearValues = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        using var clearResponse = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(clearValues)
        );
        var clearedTags = await ReadTagIds(sut, 2);

        // Assert
        var select = document.RequiredElement("ui-select[name='Entity.Tags']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert.That(select.GetAttribute("default-value")).IsEqualTo("1, 2");
        await Assert
            .That(select.QuerySelectorAll("ui-select-item").Select(i => i.GetAttribute("value")))
            .IsEquivalentTo(["1", "2", "3"]);
        await Assert.That(replaceResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(replacedTags).IsEquivalentTo([2, 3]);
        await Assert.That(clearResponse.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(clearedTags).IsEmpty();
    }

    [Test]
    public async Task LookupSelect_ManyToManyEditGet_DisplaysSelectionsFromCollectionLoadedWithEntity()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource => resource.AllowEdit(edit => edit.Fields(UseLookupSelect)),
            commands
        );
        using var client = sut.CreateClient();

        // Act
        using var response = await client.GetAsync("/stellaradmin/products/edit/2");
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var editor = document.QuerySelector("admin-lookup-select")!;
        await Assert.That(editor.TextContent).Contains("Sale");
        await Assert.That(editor.TextContent).Contains("Seasonal");
        await Assert.That(commands.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ManyToManyEditPost_ReusesBoundRelatedEntitiesAndPreloadsCollection()
    {
        // Arrange
        var commands = new ConcurrentQueue<string>();
        await using var sut = await EfCoreTestHost.CreateAsync(
            resource => resource.AllowEdit(edit => edit.Fields(UseLookupSelect)),
            commands
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, "/stellaradmin/products/edit/2")).ToList();
        values.Add(new("Entity.Tags", "3"));
        commands.Clear();

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/products/edit/2",
            new FormUrlEncodedContent(values)
        );
        var selectCommands = commands
            .Where(command => command.Contains("SELECT ", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(await ReadTagIds(sut, 2)).IsEquivalentTo([3]);
        // Three SELECTs total: EditPost FindAsync, BindAsync for the added tag, and UpdateAsync
        // loading the product with its Tags collection included — no separate LoadAsync or duplicate Tag query
        await Assert.That(selectCommands.Length).IsEqualTo(3);
        await Assert
            .That(selectCommands.Count(command => command.Contains("FROM \"Tag\"")))
            .IsEqualTo(1);
    }

    private static void UseCheckboxGroup(ResourceFieldsBuilder<Product> fields) =>
        fields
            .Add(product => product.Tags)
            .UseCheckboxGroupEditor(editor => editor.UseItems<Tag>(tag => tag.Id, tag => tag.Name));

    private static void UseToggleGroup(ResourceFieldsBuilder<Product> fields) =>
        fields
            .Add(product => product.Tags)
            .UseToggleGroupEditor(editor => editor.UseItems<Tag>(tag => tag.Id, tag => tag.Name));

    private static void UseLookupSelect(ResourceFieldsBuilder<Product> fields) =>
        fields
            .Add(product => product.Tags)
            .UseLookupSelectEditor(editor =>
                editor.UseItems<Tag>(tag => tag.Id, tag => tag.Name)
            );

    private sealed class TagEditor : FieldEditor
    {
        public override string TemplateName => "Tags";
    }
}
