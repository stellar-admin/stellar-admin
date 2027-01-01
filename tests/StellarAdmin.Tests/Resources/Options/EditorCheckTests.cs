using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Tests.Resources.Options;

public class EditorCheckTests
{
    [Test]
    public async Task Run_WithBooleanEditorOnNullableBoolean_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields.Add(tour => tour.Guided).UseToggleEditor()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.UnsuitableEditor);
        await Assert.That(problem.Fix).Contains("`SelectEditor`");
    }

    [Test]
    [Arguments(0)]
    [Arguments(-2)]
    public async Task Run_WithSelectEditorInvalidMaxLabels_ReportsInvalidNumberAndKeepsValue(
        int maxLabels
    )
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.StopIds)
                .UseSelectEditor(select =>
                {
                    select.UseItems(new NumberItems());
                    select.MaxLabels = 3;
                    select.MaxLabels = maxLabels;
                })
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        var editor = (SelectEditor)options.Create!.Fields.Single().Editor!;
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.InvalidValue);
        await Assert.That(problem.Message).Contains("MaxLabels");
        await Assert.That(editor.MaxLabels).IsEqualTo(3);
    }

    [Test]
    public async Task Run_WithSelectEditorOnSingleAndCollectionProperties_ReportsNothing()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
        {
            fields.Add(tour => tour.Level).UseSelectEditor();
            fields.Add(tour => tour.Guided).UseSelectEditor();
            fields
                .Add(tour => tour.GuideId)
                .UseSelectEditor(select => select.UseItems(new NumberItems()));
            fields
                .Add(tour => tour.StopIds)
                .UseSelectEditor(select =>
                {
                    select.UseItems(new NumberItems());
                    select.MaxLabels = 2;
                });
        });

        // Act
        var options = GetOptions(provider);

        // Assert
        await Assert.That(options.Problems).IsEmpty();
    }

    [Test]
    [Arguments(0)]
    [Arguments(-2)]
    public async Task Run_WithLookupSelectEditorInvalidMaxLabels_ReportsInvalidNumberAndKeepsValue(
        int maxLabels
    )
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup =>
                {
                    lookup.UseSource<AirportSource>();
                    lookup.MaxLabels = 3;
                    lookup.MaxLabels = maxLabels;
                })
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        var editor = (LookupSelectEditor)options.Create!.Fields.Single().Editor!;
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.InvalidValue);
        await Assert.That(problem.Message).Contains("MaxLabels");
        await Assert.That(editor.MaxLabels).IsEqualTo(3);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-5)]
    public async Task Run_WithLookupSelectEditorInvalidPageSize_ReportsInvalidNumberAndKeepsValue(
        int pageSize
    )
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup =>
                {
                    lookup.UseSource<AirportSource>();
                    lookup.PageSize = 15;
                    lookup.PageSize = pageSize;
                })
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        var editor = (LookupSelectEditor)options.Create!.Fields.Single().Editor!;
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.InvalidValue);
        await Assert.That(problem.Message).Contains("PageSize");
        await Assert.That(editor.PageSize).IsEqualTo(15);
    }

    [Test]
    public async Task Run_WithLookupSelectEditorNegativeMinimumSearchLength_ReportsInvalidNumberAndKeepsValue()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup =>
                {
                    lookup.UseSource<AirportSource>();
                    lookup.MinimumSearchLength = 2;
                    lookup.MinimumSearchLength = -1;
                })
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        var editor = (LookupSelectEditor)options.Create!.Fields.Single().Editor!;
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.InvalidValue);
        await Assert.That(problem.Message).Contains("MinimumSearchLength");
        await Assert.That(editor.MinimumSearchLength).IsEqualTo(2);
    }

    [Test]
    public async Task Run_WithSelectEditorItemsOfAnotherValueType_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.GuideCode)
                .UseSelectEditor(select => select.UseItems(new NumberItems()))
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.UnsuitableEditor);
        await Assert.That(problem.Message).Contains("its items' values are `Int32`");
    }

    [Test]
    public async Task Run_WithItemsOfAnotherValueType_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.GuideCode)
                .UseNativeSelectEditor(select => select.UseItems(new NumberItems()))
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.UnsuitableEditor);
        await Assert.That(problem.Message).Contains("its items' values are `Int32`");
    }

    [Test]
    public async Task Run_WithItemsOfPropertyValueType_ReportsNothing()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
        {
            fields
                .Add(tour => tour.GuideId)
                .UseNativeSelectEditor(select => select.UseItems(new NumberItems()));
            fields
                .Add(tour => tour.StopIds)
                .UseCheckboxGroupEditor(group => group.UseItems(new NumberItems()));
        });

        // Act
        var options = GetOptions(provider);

        // Assert
        await Assert.That(options.Problems).IsEmpty();
    }

    [Test]
    public async Task Run_WithRadioClassNamesForMissingElements_ClearsThem()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Level)
                .UseRadioGroupEditor(radio =>
                {
                    radio.ClassNames.Content = "gap-4";
                    radio.ClassNames.Option.Error = "text-red-600";
                })
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var radio = (RadioGroupEditor)options.Create!.Fields.Single().Editor!;
        await Assert.That(radio.ClassNames.Content).IsNull();
        await Assert.That(radio.ClassNames.Option.Error).IsNull();
    }

    [Test]
    public async Task Run_WithSourceArgumentOfAnotherType_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup =>
                    lookup.UseSource<CountryAirportSource>(tour => tour.GuideCode)
                )
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert
            .That(problem.Message)
            .Contains("searches with a `Int32` from the form, and the field passes it a `String`");
    }

    [Test]
    public async Task Run_WithSourceArgumentMissing_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup => lookup.UseSource<CountryAirportSource>())
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Message).Contains("the field passes it none");
    }

    [Test]
    public async Task Run_WithSourceArgumentNotTaken_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup =>
                    lookup.UseSource<AirportSource>(tour => tour.GuideId)
                )
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Message).Contains("doesn't search with a value from the form");
    }

    [Test]
    public async Task Run_WithSourceOfAnotherValueType_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.GuideId)
                .UseLookupSelectEditor(lookup => lookup.UseSource<AirportSource>())
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Message).Contains("its items' values are `String`");
    }

    [Test]
    public async Task Run_WithSourceOverridingTwoMediaMethods_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup => lookup.UseSource<IconAndCodeAirportSource>())
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Message).Contains("overrides more than one media method");
    }

    [Test]
    public async Task Run_WithSuitableEditors_ReportsNothing()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
        {
            fields.Add(tour => tour.Featured).UseToggleEditor();
            fields.Add(tour => tour.Level).UseNativeSelectEditor();
            fields
                .Add(tour => tour.Airport)
                .UseLookupSelectEditor(lookup =>
                    lookup.UseSource<CountryAirportSource>(tour => tour.GuideId)
                );
        });

        // Act
        var options = GetOptions(provider);

        // Assert
        await Assert.That(options.Problems).IsEmpty();
    }

    [Test]
    public async Task Run_WithListEditorOnTextProperty_UsesDefaultEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields.Add(tour => tour.Airport).UseListEditor()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsNull();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.UnsuitableEditor);
        await Assert.That(problem.Message).Contains("needs an array or list of strings or numbers");
    }

    [Test]
    public async Task Run_WithDictionaryEditorOnListProperty_UsesListEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields.Add(tour => tour.StopIds).UseDictionaryEditor()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().Editor).IsTypeOf<ListEditor>();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.UnsuitableEditor);
    }

    [Test]
    public async Task Run_WithDictionaryKeyItemsOfAnotherValueType_UsesDefaultDictionaryEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(tour => tour.LevelNotes)
                .UseDictionaryEditor(dictionary =>
                    dictionary.Key(key => key.UseItems(new NumberItems()))
                )
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        var editor = options.Create!.Fields.Single().Editor;
        await Assert.That(editor).IsTypeOf<DictionaryEditor>();
        await Assert.That(((DictionaryEditor)editor!).KeyPart.Source.ItemsLoader).IsNull();
        await Assert.That(problem.Message).Contains("its key items' values are `Int32`");
    }

    [Test]
    public async Task Run_WithHideLabelOnCheckboxEditor_ClearsHideLabelAndReportsProblem()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields.Add(tour => tour.Featured).UseCheckboxEditor().HideLabel()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().IsLabelHidden).IsFalse();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.LabelCannotBeHidden);
        await Assert.That(problem.Message).Contains("`CheckboxEditor`");
    }

    [Test]
    public async Task Run_WithHideLabelOnToggleEditor_ClearsHideLabelAndReportsProblem()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields.Add(tour => tour.Featured).UseToggleEditor().HideLabel()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().IsLabelHidden).IsFalse();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.LabelCannotBeHidden);
        await Assert.That(problem.Message).Contains("`ToggleEditor`");
    }

    [Test]
    public async Task Run_WithHideLabelOnDefaultBooleanField_ClearsHideLabelAndReportsProblem()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields.Add(tour => tour.Featured).HideLabel()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(options.Create!.Fields.Single().IsLabelHidden).IsFalse();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.LabelCannotBeHidden);
        await Assert.That(problem.Message).Contains("`CheckboxEditor`");
    }

    [Test]
    public async Task Run_WithHideLabelOnOtherEditors_KeepsHideLabelAndReportsNothing()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
        {
            fields.Add(tour => tour.Airport).HideLabel();
            fields.Add(tour => tour.Guided).HideLabel();
            fields.Add(tour => tour.Featured).UseSelectEditor().HideLabel();
        });

        // Act
        var options = GetOptions(provider);

        // Assert
        await Assert.That(options.Problems).IsEmpty();
        await Assert.That(options.Create!.Fields.All(field => field.IsLabelHidden)).IsTrue();
    }

    private static ServiceProvider CreateProvider(Action<ResourceFieldsBuilder<Tour>> fields)
    {
        var services = new ServiceCollection();
        var resource = services.AddStellarAdmin().AddResource<Tour>();
        resource.UseDataSource<TourDataSource>();
        resource.AllowCreate(create => create.Fields(fields));

        return services.BuildServiceProvider();
    }

    private static ResourceOptions<Tour> GetOptions(ServiceProvider provider) =>
        provider.GetRequiredService<IOptions<ResourceOptions<Tour>>>().Value;

    public enum TourLevel
    {
        Easy,
        Hard,
    }

    public sealed record Airport(string Code, string Name);

    public class AirportSource : LookupSource<Airport, string>
    {
        public override Task<IReadOnlyCollection<Airport>> FindAsync(
            IReadOnlyCollection<string> values,
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyCollection<Airport>>([]);

        public override string GetTitle(Airport item) => item.Name;

        public override string GetValue(Airport item) => item.Code;

        public override Task<LookupPage<Airport>> SearchAsync(
            LookupQuery query,
            CancellationToken cancellationToken
        ) => Task.FromResult(new LookupPage<Airport>([], false));
    }

    public sealed class CountryAirportSource : LookupSource<Airport, string, int>
    {
        public override Task<IReadOnlyCollection<Airport>> FindAsync(
            IReadOnlyCollection<string> values,
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyCollection<Airport>>([]);

        public override string GetTitle(Airport item) => item.Name;

        public override string GetValue(Airport item) => item.Code;

        public override Task<LookupPage<Airport>> SearchAsync(
            int argument,
            LookupQuery query,
            CancellationToken cancellationToken
        ) => Task.FromResult(new LookupPage<Airport>([], false));
    }

    public sealed class IconAndCodeAirportSource : AirportSource
    {
        public override string? GetCode(Airport item) => item.Code;

        public override string? GetIcon(Airport item) => "plane";
    }

    // Integration items whose values are numbers
    public sealed class NumberItems : ChoiceItems
    {
        public override Type ValueType => typeof(int);

        public override Task<IReadOnlyList<ChoiceItem>> LoadAsync(
            object model,
            IServiceProvider services,
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyList<ChoiceItem>>([new("1", "One")]);
    }

    public sealed class Tour
    {
        public string? Airport { get; set; }

        public bool Featured { get; set; }

        public string? GuideCode { get; set; }

        public int? GuideId { get; set; }

        public bool? Guided { get; set; }

        public TourLevel Level { get; set; }

        public Dictionary<TourLevel, string> LevelNotes { get; set; } = [];

        public List<int> StopIds { get; set; } = [];
    }

    public sealed class TourDataSource : IResourceDataSource<Tour>, IResourceCreateHandler<Tour>
    {
        public Task<ResourceOperationResult> CreateAsync(
            Tour model,
            CancellationToken cancellationToken
        ) => Task.FromResult(ResourceOperationResult.Success());

        public Task<ResourceListResult<Tour>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new ResourceListResult<Tour>([], 0));
    }
}
