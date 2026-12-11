using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.IntegrationTests.Fixtures;
using StellarAdmin.IntegrationTests.Infrastructure;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Testing;
using TUnit.Assertions.Enums;
using static StellarAdmin.Testing.FormTestHelpers;

namespace StellarAdmin.IntegrationTests.Resources;

public class FieldConversionTests
{
    private const string CreateUrl = "/stellaradmin/conversion-records/create";
    private const string EditFirstUrl = "/stellaradmin/conversion-records/edit/1";

    private static readonly IReadOnlyList<ChoiceItem> RegionChoices =
    [
        new("AU", "Australia"),
        new("NZ", "New Zealand"),
        new("SG", "Singapore"),
        new("JP", "Japan"),
    ];

    [Test]
    public async Task SelectEditor_StringConvertedToArray_RoundTripsAndClearsWithEmptyMarker()
    {
        // Arrange
        var state = new RecordState([new(1, "AU NZ", "Y", "alpha,beta", "North")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
            {
                // Intentionally call UseSelectEditor before HasConversion to verify chaining order
                fields
                    .Add(record => record.Regions)
                    .UseSelectEditor(select => select.UseItems(RegionChoices))
                    .HasConversion(
                        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values => string.Join(' ', values)
                    );
            }
        );
        using var client = sut.CreateClient();

        // Act - GET edit
        var document = await client.GetDocumentAsync(EditFirstUrl);

        // Assert - GET edit
        var select = document.RequiredElement("ui-select[name='Entity.Regions']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();
        await Assert
            .That(
                select
                    .QuerySelectorAll("ui-select-item[data-selected]")
                    .Select(item => item.GetAttribute("value")!)
            )
            .IsEquivalentTo(["AU", "NZ"], CollectionOrdering.Matching);

        // Act - POST edit with new selection
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Regions", "SG"));
        values.Add(new("Entity.Regions", "JP"));
        using var update = await client.PostAsync(EditFirstUrl, new FormUrlEncodedContent(values));

        // Assert - updated
        await Assert.That(update.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Records[0].Regions).IsEqualTo("SG JP");

        // Act - POST edit clearing all selections via __sa_collection marker
        var clearValues = (await PrepareForm(client, EditFirstUrl)).ToList();
        clearValues.Add(new("__sa_collection.Entity.Regions", "true"));
        using var clear = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(clearValues)
        );

        // Assert - cleared
        await Assert.That(clear.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Records[0].Regions).IsEqualTo("");
    }

    [Test]
    public async Task CheckboxGroupEditor_StringConvertedToList_RoundTrips()
    {
        // Arrange
        var state = new RecordState([new(1, "AU SG", "Y", "", "")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Regions)
                    .HasConversion(
                        convert: value =>
                            value.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList(),
                        convertBack: values => string.Join(' ', values)
                    )
                    .UseCheckboxGroupEditor(group => group.UseItems(RegionChoices))
        );
        using var client = sut.CreateClient();

        // Act - GET edit
        var document = await client.GetDocumentAsync(EditFirstUrl);
        var checkedValues = document
            .QuerySelectorAll("input[type='checkbox'][name='Entity.Regions'][checked]")
            .Select(input => input.GetAttribute("value")!)
            .ToArray();

        // Assert - GET edit
        await Assert.That(checkedValues).IsEquivalentTo(["AU", "SG"], CollectionOrdering.Matching);

        // Act - POST edit
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Regions", "NZ"));
        values.Add(new("Entity.Regions", "JP"));
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );

        // Assert - POST edit
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Records[0].Regions).IsEqualTo("NZ JP");
    }

    [Test]
    public async Task ToggleGroupEditor_StringConvertedToArray_RoundTrips()
    {
        // Arrange
        var state = new RecordState([new(1, "NZ", "Y", "", "")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Regions)
                    .HasConversion(
                        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values => string.Join(' ', values)
                    )
                    .UseToggleGroupEditor(group => group.UseItems(RegionChoices))
        );
        using var client = sut.CreateClient();

        // Act - GET edit
        var document = await client.GetDocumentAsync(EditFirstUrl);

        // Assert - GET edit
        var group = document.RequiredElement("[data-slot='toggle-group']");
        var checkboxes = group.QuerySelectorAll("input[type='checkbox'][name='Entity.Regions']");
        await Assert.That(checkboxes.Length).IsEqualTo(4);
        await Assert
            .That(
                checkboxes
                    .Where(input => input.HasAttribute("checked"))
                    .Select(input => input.GetAttribute("value")!)
            )
            .IsEquivalentTo(["NZ"], CollectionOrdering.Matching);

        // Act - POST edit
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Regions", "AU"));
        values.Add(new("Entity.Regions", "NZ"));
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );

        // Assert - POST edit
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Records[0].Regions).IsEqualTo("AU NZ");
    }

    [Test]
    public async Task ToggleEditor_StringFlagConvertedToBool_RoundTrips()
    {
        // Arrange
        var state = new RecordState([new(1, "", "Y", "", "")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.ActiveFlag)
                    .HasConversion(
                        convert: value => value == "Y",
                        convertBack: value => value ? "Y" : "N"
                    )
                    .UseToggleEditor()
        );
        using var client = sut.CreateClient();

        // Act - GET edit
        var document = await client.GetDocumentAsync(EditFirstUrl);

        // Assert - checked
        var input = document.RequiredElement("input[type='checkbox'][name='Entity.ActiveFlag']");
        await Assert.That(input.HasAttribute("checked")).IsTrue();

        // Act - POST unchecked
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.ActiveFlag", "false"));
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );

        // Assert - stored as "N"
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Records[0].ActiveFlag).IsEqualTo("N");
    }

    [Test]
    public async Task ListEditor_StringConvertedToList_RoundTripsAndRunsCollectionValidation()
    {
        // Arrange
        var state = new RecordState([new(1, "", "Y", "alpha,beta", "")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Tags)
                    .HasConversion(
                        convert: value =>
                            value
                                .Split(
                                    ',',
                                    StringSplitOptions.RemoveEmptyEntries
                                        | StringSplitOptions.TrimEntries
                                )
                                .ToList(),
                        convertBack: values => string.Join(',', values)
                    )
                    .UseListEditor(list => list.Unique = true)
        );
        using var client = sut.CreateClient();

        // Act - POST duplicate items
        var duplicateValues = (await PrepareForm(client, EditFirstUrl)).ToList();
        duplicateValues.Add(new("Entity.Tags[0]", "alpha"));
        duplicateValues.Add(new("Entity.Tags[1]", "alpha"));
        using var invalid = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(duplicateValues)
        );

        // Assert - rejected by CollectionEditorValidator
        await Assert.That(invalid.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.Records[0].Tags).IsEqualTo("alpha,beta");

        // Act - POST valid unique items
        var validValues = (await PrepareForm(client, EditFirstUrl)).ToList();
        validValues.Add(new("Entity.Tags[0]", "one"));
        validValues.Add(new("Entity.Tags[1]", "two"));
        using var valid = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(validValues)
        );

        // Assert - saved joined string
        await Assert.That(valid.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Records[0].Tags).IsEqualTo("one,two");
    }

    [Test]
    public async Task ValidationAttributes_RunAgainstConvertedBackPropertyValue()
    {
        // Arrange
        var state = new RecordState([]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.RequiredCode)
                    .HasConversion(
                        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values => string.Join(' ', values)
                    )
                    .UseSelectEditor(select => select.UseItems(RegionChoices))
        );
        using var client = sut.CreateClient();

        // Act - POST empty selection (violates [Required])
        var emptyValues = (await PrepareForm(client, CreateUrl)).ToList();
        emptyValues.Add(new("__sa_collection.Entity.RequiredCode", "true"));
        using var emptyResponse = await client.PostAsync(
            CreateUrl,
            new FormUrlEncodedContent(emptyValues)
        );
        var emptyDoc = await emptyResponse.ReadDocumentAsync();

        // Assert - [Required] error on field
        await Assert.That(emptyResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                emptyDoc
                    .QuerySelector("[data-valmsg-for='Entity.RequiredCode']")
                    ?.TextContent.Trim()
            )
            .Contains("required");
        await Assert.That(state.Records).IsEmpty();

        // Act - POST three codes = "AU NZ SG" (length 8, violates [MaxLength(5)])
        var longValues = (await PrepareForm(client, CreateUrl)).ToList();
        longValues.Add(new("Entity.RequiredCode", "AU"));
        longValues.Add(new("Entity.RequiredCode", "NZ"));
        longValues.Add(new("Entity.RequiredCode", "SG"));
        using var longResponse = await client.PostAsync(
            CreateUrl,
            new FormUrlEncodedContent(longValues)
        );
        var longDoc = await longResponse.ReadDocumentAsync();

        // Assert - [MaxLength(5)] error on field
        await Assert.That(longResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(
                longDoc.QuerySelector("[data-valmsg-for='Entity.RequiredCode']")?.TextContent.Trim()
            )
            .Contains("5");
        await Assert.That(state.Records).IsEmpty();
    }

    [Test]
    public async Task ConvertBack_ThrowingFormatException_ShowsInlineErrorOnField()
    {
        // Arrange
        var state = new RecordState([]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Regions)
                    .HasConversion(
                        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values =>
                            values.Contains("JP")
                                ? throw new FormatException("JP is not supported here.")
                                : string.Join(' ', values)
                    )
                    .UseSelectEditor(select => select.UseItems(RegionChoices))
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Regions", "AU"));
        values.Add(new("Entity.Regions", "JP"));

        // Act
        using var response = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert
            .That(document.QuerySelector("[data-valmsg-for='Entity.Regions']")?.TextContent.Trim())
            .IsEqualTo("JP is not supported here.");
        await Assert.That(state.Records).IsEmpty();
    }

    [Test]
    public async Task InlineRowEdit_WithConvertedField_RendersAndSaves()
    {
        // Arrange
        var state = new RecordState([new(1, "AU", "Y", "", "North")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Regions)
                    .HasConversion(
                        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values => string.Join(' ', values)
                    )
                    .UseSelectEditor(select => select.UseItems(RegionChoices)),
            enableInlineEdit: true
        );
        using var client = sut.CreateClient();

        // Act - GET inline edit row
        using var getRow = await client.GetAsync("/stellaradmin/conversion-records/editrow/1");
        var rowDoc = await getRow.ReadRowsAsync();

        // Assert - GET inline edit row renders multi-select
        var select = rowDoc.RequiredElement("ui-select[name='rows[1].Regions']");
        await Assert.That(select.HasAttribute("multiple")).IsTrue();

        // Act - POST inline edit row
        var token = rowDoc
            .RequiredElement("input[name='__RequestVerificationToken']")
            .GetAttribute("value")!;
        var values = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", token),
            new("rows[1].Regions", "NZ"),
            new("rows[1].Regions", "SG"),
        };
        using var postRow = await client.PostAsync(
            "/stellaradmin/conversion-records/editrow/1",
            new FormUrlEncodedContent(values)
        );

        // Assert - saved
        await Assert.That(postRow.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.Records[0].Regions).IsEqualTo("NZ SG");
    }

    [Test]
    public async Task AddAnother_KeepingConvertedField_PreselectsPreviousSelection()
    {
        // Arrange
        var state = new RecordState([]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
            {
                fields
                    .Add(record => record.Regions)
                    .HasConversion(
                        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values => string.Join(' ', values)
                    )
                    .UseSelectEditor(select => select.UseItems(RegionChoices));
                fields.Add(record => record.Tags);
            },
            keepRegionsOnAddAnother: true
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, CreateUrl)).ToList();
        values.Add(new("Entity.Regions", "AU"));
        values.Add(new("Entity.Regions", "SG"));
        values.Add(new("Entity.Tags", "first"));
        values.Add(new("after", "add-another"));

        // Act
        using var post = await client.PostAsync(CreateUrl, new FormUrlEncodedContent(values));
        using var next = await client.GetAsync(post.Headers.Location);
        var document = await next.ReadDocumentAsync();

        // Assert
        await Assert.That(post.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        await Assert.That(state.Records[0].Regions).IsEqualTo("AU SG");
        var selected = document
            .RequiredElement("ui-select[name='Entity.Regions']")
            .QuerySelectorAll("ui-select-item[data-selected]")
            .Select(item => item.GetAttribute("value")!)
            .ToArray();
        await Assert.That(selected).IsEquivalentTo(["AU", "SG"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ConvertedFieldAsDependsOnParent_RefreshesDependentChoicesFromConvertedValue()
    {
        // Arrange
        var state = new RecordState([new(1, "AU", "Y", "", "")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
            {
                fields
                    .Add(record => record.Regions)
                    .HasConversion(
                        convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values => string.Join(' ', values)
                    )
                    .UseSelectEditor(select => select.UseItems(RegionChoices));

                fields
                    .Add(record => record.Tags)
                    .DependsOn(record => record.Regions)
                    .UseSelectEditor(select =>
                        select.UseItems(
                            (record, _, _) =>
                                Task.FromResult<IReadOnlyList<ChoiceItem>>(
                                    record
                                        .Regions.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                        .Select(code => new ChoiceItem(
                                            $"{code}-hub",
                                            $"{code} Hub"
                                        ))
                                        .ToList()
                                )
                        )
                    );
            }
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("changed", "Regions"));
        values.Add(new("Model.Regions", "NZ"));
        values.Add(new("Model.Regions", "JP"));

        // Act
        using var response = await client.PostAsync(
            "/stellaradmin/conversion-records/dependents/1?form=edit&prefix=Entity",
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var choices = document
            .RequiredElement("ui-select[name='Entity.Tags']")
            .QuerySelectorAll("ui-select-item")
            .Select(item => item.GetAttribute("value")!)
            .ToArray();
        await Assert
            .That(choices)
            .IsEquivalentTo(["NZ-hub", "JP-hub"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ConvertedCollection_InvalidItemDataAnnotations_RejectsSaveAndPreservesPostedItems()
    {
        // Arrange
        var initialJson = System.Text.Json.JsonSerializer.Serialize(
            new List<ConvertedOptionItem> { new() { Currency = "AUD", Pieces = 1 } }
        );
        var state = new RecordState([new(1, "", "Y", initialJson, "OK")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Tags)
                    .HasConversion(
                        convert: json =>
                            string.IsNullOrWhiteSpace(json)
                                ? []
                                : System.Text.Json.JsonSerializer.Deserialize<
                                    List<ConvertedOptionItem>
                                >(json) ?? [],
                        convertBack: items => System.Text.Json.JsonSerializer.Serialize(items)
                    )
                    .UseEditor<ConvertedOptionsEditor>()
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Tags[0].Currency", ""));
        values.Add(new("Entity.Tags[0].Pieces", "0"));

        // Act
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.Records[0].Tags).IsEqualTo(initialJson);
        await Assert
            .That(
                document
                    .RequiredElement("[data-error='Entity.Tags[0].Currency']")
                    .TextContent.Trim()
            )
            .Contains("Currency");
        await Assert
            .That(
                document
                    .RequiredElement("[data-error='Entity.Tags[0].Pieces']")
                    .TextContent.Trim()
            )
            .Contains("Pieces");
        await Assert
            .That(
                document
                    .RequiredElement("input[name='Entity.Tags[0].Pieces']")
                    .GetAttribute("value")
            )
            .IsEqualTo("0");
    }

    [Test]
    public async Task ConvertedCollection_ValidItems_SavesSerializedValue()
    {
        // Arrange
        var state = new RecordState([new(1, "", "Y", "[]", "OK")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Tags)
                    .HasConversion(
                        convert: json =>
                            string.IsNullOrWhiteSpace(json)
                                ? []
                                : System.Text.Json.JsonSerializer.Deserialize<
                                    List<ConvertedOptionItem>
                                >(json) ?? [],
                        convertBack: items => System.Text.Json.JsonSerializer.Serialize(items)
                    )
                    .UseEditor<ConvertedOptionsEditor>()
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Tags[0].Currency", "AUD"));
        values.Add(new("Entity.Tags[0].Pieces", "2"));

        // Act
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Redirect);
        var saved = System.Text.Json.JsonSerializer.Deserialize<List<ConvertedOptionItem>>(
            state.Records[0].Tags
        )!;
        await Assert.That(saved.Count).IsEqualTo(1);
        await Assert.That(saved[0].Currency).IsEqualTo("AUD");
        await Assert.That(saved[0].Pieces).IsEqualTo(2);
    }

    [Test]
    public async Task ConvertedCollection_ItemBindingError_PreservesAddedRowsAndReportsValidationErrors()
    {
        // Arrange
        var initialJson = System.Text.Json.JsonSerializer.Serialize(
            new List<ConvertedOptionItem> { new() { Currency = "AUD", Pieces = 1 } }
        );
        var state = new RecordState([new(1, "", "Y", initialJson, "OK")]);
        await using var sut = await CreateHostAsync(
            state,
            fields =>
                fields
                    .Add(record => record.Tags)
                    .HasConversion(
                        convert: json =>
                            string.IsNullOrWhiteSpace(json)
                                ? []
                                : System.Text.Json.JsonSerializer.Deserialize<
                                    List<ConvertedOptionItem>
                                >(json) ?? [],
                        convertBack: items => System.Text.Json.JsonSerializer.Serialize(items)
                    )
                    .UseEditor<ConvertedOptionsEditor>()
        );
        using var client = sut.CreateClient();
        var values = (await PrepareForm(client, EditFirstUrl)).ToList();
        values.Add(new("Entity.Tags[0].Currency", "AUD"));
        values.Add(new("Entity.Tags[0].Pieces", ""));
        values.Add(new("Entity.Tags[1].Currency", ""));
        values.Add(new("Entity.Tags[1].Pieces", "2"));

        // Act
        using var response = await client.PostAsync(
            EditFirstUrl,
            new FormUrlEncodedContent(values)
        );
        var document = await response.ReadDocumentAsync();

        // Assert
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(state.Records[0].Tags).IsEqualTo(initialJson);
        await Assert.That(document.QuerySelectorAll("[data-option-row]").Length).IsEqualTo(2);
        await Assert
            .That(
                document
                    .RequiredElement("[data-error='Entity.Tags[0].Pieces']")
                    .TextContent.Trim()
            )
            .IsNotEmpty();
        await Assert
            .That(
                document
                    .RequiredElement("[data-error='Entity.Tags[1].Currency']")
                    .TextContent.Trim()
            )
            .Contains("Currency");
    }

    private static Task<WebApplication> CreateHostAsync(
        RecordState state,
        Action<ResourceFieldsBuilder<ConversionRecord>> configureFields,
        bool enableInlineEdit = false,
        bool keepRegionsOnAddAnother = false
    ) =>
        StellarAdminTestHost.CreateAsync(
            configure: null,
            configureAdmin: admin =>
                admin.AddResource<ConversionRecord>(resource =>
                {
                    resource.UseDataSource<ConversionRecordDataSource>();
                    resource.UseKey(record => record.Id);
                    resource.Index(index =>
                        index.AddTable(
                            "table",
                            table =>
                            {
                                table.Columns(columns =>
                                {
                                    columns.Add(record => record.Regions);
                                    columns.Add(record => record.ActiveFlag);
                                });
                                if (enableInlineEdit)
                                {
                                    table.EnableInlineEditing();
                                }
                            }
                        )
                    );

                    resource.AllowCreate(create =>
                    {
                        create.Fields(configureFields);
                        if (keepRegionsOnAddAnother)
                        {
                            create.EnableAddAnother(another =>
                                another.KeepForNext(record => record.Regions)
                            );
                        }
                    });

                    resource.AllowEdit(edit => edit.Fields(configureFields));
                }),
            configureServices: services => services.AddSingleton(state)
        );

    public sealed class ConversionRecord
    {
        public ConversionRecord() { }

        public ConversionRecord(
            int id,
            string regions,
            string activeFlag,
            string tags,
            string requiredCode
        )
        {
            Id = id;
            Regions = regions;
            ActiveFlag = activeFlag;
            Tags = tags;
            RequiredCode = requiredCode;
        }

        public string ActiveFlag { get; set; } = "N";

        public int Id { get; set; }

        public string Regions { get; set; } = "";

        [Required]
        [MaxLength(5)]
        public string RequiredCode { get; set; } = "";

        public string Tags { get; set; } = "";
    }

    private sealed class RecordState(IEnumerable<ConversionRecord> seed)
    {
        public List<ConversionRecord> Records { get; } = [.. seed];
    }

    private sealed class ConversionRecordDataSource(RecordState state)
        : IResourceCrudDataSource<ConversionRecord>
    {
        public Task<ResourceOperationResult> CreateAsync(
            ConversionRecord resource,
            CancellationToken cancellationToken
        )
        {
            resource.Id = state.Records.Count == 0 ? 1 : state.Records.Max(r => r.Id) + 1;
            state.Records.Add(resource);

            return Task.FromResult(ResourceOperationResult.Success());
        }

        public Task<ResourceOperationResult> DeleteAsync(
            string id,
            CancellationToken cancellationToken
        ) => Task.FromResult(ResourceOperationResult.Success());

        public Task<ConversionRecord?> FindAsync(string id, CancellationToken cancellationToken)
        {
            var found = state.Records.FirstOrDefault(r => r.Id.ToString() == id);
            return Task.FromResult(
                found is null
                    ? null
                    : new ConversionRecord(
                        found.Id,
                        found.Regions,
                        found.ActiveFlag,
                        found.Tags,
                        found.RequiredCode
                    )
            );
        }

        public Task<ResourceListResult<ConversionRecord>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new ResourceListResult<ConversionRecord>(state.Records, state.Records.Count)
            );

        public Task<ResourceOperationResult> UpdateAsync(
            string id,
            ConversionRecord resource,
            CancellationToken cancellationToken
        )
        {
            var index = state.Records.FindIndex(r => r.Id.ToString() == id);
            if (index >= 0)
            {
                resource.Id = state.Records[index].Id;
                state.Records[index] = resource;
            }

            return Task.FromResult(ResourceOperationResult.Success());
        }
    }
}
