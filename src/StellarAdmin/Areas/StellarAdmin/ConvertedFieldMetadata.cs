using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Areas.StellarAdmin;

// Projects a converted field's editor type onto its property metadata so editors, tag helpers,
// default template lookup, and MVC model binders see the converted type (such as string[] or bool)
// while keeping the property's name, label, description, placeholder, required flag, and read-only
// state. Cached per FormFieldOptions so ModelBinderFactory reuses one binder per field.
internal sealed class ConvertedFieldMetadata : DefaultModelMetadata
{
    private static readonly ConditionalWeakTable<FormFieldOptions, ModelMetadata> Fields = new();

    private readonly string? _displayName;
    private readonly ModelMetadata _property;

    private ConvertedFieldMetadata(
        IModelMetadataProvider provider,
        ICompositeMetadataDetailsProvider detailsProvider,
        DefaultModelMetadata typeMetadata,
        ModelMetadata property,
        PropertyInfo propertyInfo,
        string? displayName
    )
        : base(
            provider,
            detailsProvider,
            CopyDetails(typeMetadata, property, propertyInfo),
            typeMetadata.ModelBindingMessageProvider as DefaultModelBindingMessageProvider ?? new()
        )
    {
        _property = property;
        _displayName = displayName;
    }

    public override string? Description => _property.Description;

    public override string? DisplayName => _displayName ?? _property.DisplayName;

    public override bool IsReadOnly => _property.IsReadOnly;

    public override bool IsRequired => _property.IsRequired;

    public override string? Placeholder => _property.Placeholder;

    public override string? TemplateHint => _property.TemplateHint ?? base.TemplateHint;

    public static ModelMetadata ForField(
        FormFieldOptions field,
        IModelMetadataProvider provider,
        IServiceProvider services
    )
    {
        var property = field.PropertyPath[^1];
        var propertyMetadata = provider.GetMetadataForProperty(
            property.DeclaringType!,
            property.Name
        );
        if (field.Binder?.ValueType is not { } valueType || valueType == propertyMetadata.ModelType)
        {
            return propertyMetadata;
        }

        return Fields.GetValue(
            field,
            _ =>
                Create(
                    provider,
                    services.GetRequiredService<ICompositeMetadataDetailsProvider>(),
                    valueType,
                    propertyMetadata,
                    property,
                    FieldLabels.Get(field, services, provider)
                )
        );
    }

    internal static ModelMetadata Create(
        IModelMetadataProvider provider,
        ICompositeMetadataDetailsProvider detailsProvider,
        Type valueType,
        ModelMetadata propertyMetadata,
        PropertyInfo propertyInfo,
        string? displayName = null
    )
    {
        var typeMetadata = provider.GetMetadataForType(valueType);
        return typeMetadata is DefaultModelMetadata defaultMetadata
            ? new ConvertedFieldMetadata(
                provider,
                detailsProvider,
                defaultMetadata,
                propertyMetadata,
                propertyInfo,
                displayName
            )
            : typeMetadata;
    }

    private static DefaultMetadataDetails CopyDetails(
        DefaultModelMetadata typeMetadata,
        ModelMetadata property,
        PropertyInfo propertyInfo
    )
    {
        var identity = ModelMetadataIdentity.ForProperty(
            propertyInfo,
            typeMetadata.ModelType,
            property.ContainerType ?? propertyInfo.DeclaringType!
        );

        return new(identity, typeMetadata.Attributes)
        {
            BindingMetadata = typeMetadata.BindingMetadata,
            BoundConstructorInvoker = typeMetadata.BoundConstructorInvoker,
            BoundConstructorParameters = typeMetadata.BoundConstructorParameters?.ToArray(),
            ContainerMetadata = property.ContainerMetadata as DefaultModelMetadata,
            DisplayMetadata = typeMetadata.DisplayMetadata,
            ValidationMetadata = typeMetadata.ValidationMetadata,
        };
    }
}
