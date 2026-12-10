using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Tests.Resources.Options;

public class FieldConversionCheckTests
{
    [Test]
    public async Task Run_StringConvertedToBoolWithToggleEditor_ReportsNoProblems()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(item => item.Flag)
                .HasConversion(
                    convert: value => value == "Y",
                    convertBack: value => value ? "Y" : "N"
                )
                .UseToggleEditor()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        await Assert.That(options.Problems).IsEmpty();
        await Assert.That(options.Create!.Fields.Single().Editor).IsTypeOf<ToggleEditor>();
    }

    [Test]
    public async Task Run_StringConvertedToStringArrayWithListEditor_ReportsNoProblems()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(item => item.Tags)
                .UseListEditor()
                .HasConversion(
                    convert: value => value.Split(',', StringSplitOptions.RemoveEmptyEntries),
                    convertBack: values => string.Join(',', values)
                )
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        await Assert.That(options.Problems).IsEmpty();
        await Assert.That(options.Create!.Fields.Single().Editor).IsTypeOf<ListEditor>();
    }

    [Test]
    public async Task Run_StringConvertedToStringArrayWithoutEditor_AssignsDefaultListEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields.Add(
                item => item.Tags,
                field =>
                    field.HasConversion(
                        convert: value => value.Split(',', StringSplitOptions.RemoveEmptyEntries),
                        convertBack: values => string.Join(',', values)
                    )
            )
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        await Assert.That(options.Problems).IsEmpty();
        await Assert.That(options.Create!.Fields.Single().Editor).IsTypeOf<ListEditor>();
    }

    [Test]
    public async Task Run_StringConvertedToStringArrayWithMismatchedChoiceItemType_ReportsUnsuitableEditor()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(item => item.Tags)
                .HasConversion(
                    convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                    convertBack: values => string.Join(' ', values)
                )
                .UseSelectEditor(select => select.UseItems(new NumberItems()))
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.UnsuitableEditor);
        await Assert.That(problem.Message).Contains("`Int32`");
        await Assert.That(problem.Message).Contains("`String`");
    }

    [Test]
    public async Task Run_StringConvertedToStringArrayWithCheckboxEditor_ReportsUnsuitableEditorAndFallsBack()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(item => item.Tags)
                .HasConversion(
                    convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                    convertBack: values => string.Join(' ', values)
                )
                .UseCheckboxEditor()
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.UnsuitableEditor);
        await Assert.That(options.Create!.Fields.Single().Editor).IsTypeOf<ListEditor>();
    }

    [Test]
    public async Task Run_PropertyWithoutPublicSetterWithConversion_ReportsFieldWithoutSetter()
    {
        // Arrange
        using var provider = CreateProvider(fields =>
            fields
                .Add(item => item.ReadOnlyCode)
                .HasConversion(
                    convert: value => value.Split(' ', StringSplitOptions.RemoveEmptyEntries),
                    convertBack: values => string.Join(' ', values)
                )
        );

        // Act
        var options = GetOptions(provider);

        // Assert
        var problem = options.Problems.Single();
        await Assert.That(problem.Kind).IsEqualTo(ConfigurationProblemKind.FieldWithoutSetter);
        await Assert.That(options.Create!.Fields).IsEmpty();
    }

    private static ServiceProvider CreateProvider(
        Action<ResourceFieldsBuilder<ConversionItem>> configureFields
    )
    {
        var services = new ServiceCollection();
        var resource = services.AddStellarAdmin().AddResource<ConversionItem>();
        resource.UseDataSource<ConversionDataSource>();
        resource.AllowCreate(create => create.Fields(configureFields));

        return services.BuildServiceProvider();
    }

    private static ResourceOptions<ConversionItem> GetOptions(IServiceProvider provider) =>
        provider.GetRequiredService<IOptions<ResourceOptions<ConversionItem>>>().Value;

    private sealed class ConversionItem
    {
        public string Flag { get; set; } = "N";

        public int Id { get; set; }

        public string ReadOnlyCode { get; } = "A B";

        public string Tags { get; set; } = "";
    }

    private sealed class ConversionDataSource
        : IResourceDataSource<ConversionItem>,
            IResourceCreateHandler<ConversionItem>
    {
        public Task<ResourceOperationResult> CreateAsync(
            ConversionItem model,
            CancellationToken cancellationToken
        ) => Task.FromResult(ResourceOperationResult.Success());

        public Task<ResourceListResult<ConversionItem>> ListAsync(
            ResourceListRequest request,
            CancellationToken cancellationToken
        ) => Task.FromResult(new ResourceListResult<ConversionItem>([], 0));
    }

    private sealed class NumberItems : ChoiceItems
    {
        public override Type ValueType => typeof(int);

        public override Task<IReadOnlyList<ChoiceItem>> LoadAsync(
            object model,
            IServiceProvider services,
            CancellationToken cancellationToken
        ) => Task.FromResult<IReadOnlyList<ChoiceItem>>([new("1", "One")]);
    }
}
