using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using StellarAdmin.Resources.Editors;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Displays;

// The display a field uses when it configures none, chosen from the property's data type before its
// CLR type. A list or dictionary the list and dictionary editors edit shows badges; other collections
// and types have none, so the display field renders them itself.
internal static class FieldDisplayDefaults
{
    private static readonly BadgeDisplay DefaultBadge = new();
    private static readonly BooleanDisplay DefaultBoolean = new();
    private static readonly DateDisplay DefaultDate = new();
    private static readonly EmailDisplay DefaultEmail = new();
    private static readonly EnumDisplay DefaultEnum = new();
    private static readonly HtmlDisplay DefaultHtml = new();
    private static readonly LinkDisplay DefaultLink = new();
    private static readonly NumberDisplay DefaultNumber = new();
    private static readonly PhoneDisplay DefaultPhone = new();
    private static readonly TextDisplay DefaultText = new();

    // The display a column's cells render, or null to let the grid render a [UIHint] template or
    // the value itself. Its metadata resolves as the grid resolves it, property by property.
    public static FieldDisplay? Resolve(
        DataGridColumnOptions column,
        IModelMetadataProvider metadataProvider
    )
    {
        if (column.Display is not null || column.UsesBuiltInRendering)
        {
            return column.Display;
        }

        var expression = column.FieldExpression;
        if (ResourcePropertyPath.GetProperties(expression) is not { } properties)
        {
            return null;
        }

        var containerType = expression.Parameters[0].Type;
        ModelMetadata? metadata = null;
        foreach (var property in properties)
        {
            metadata = metadataProvider.GetMetadataForProperty(containerType, property.Name);
            containerType = metadata.ModelType;
        }

        return metadata!.TemplateHint is null ? Resolve(metadata) : null;
    }

    public static FieldDisplay? Resolve(ModelMetadata metadata)
    {
        switch (metadata.DataTypeName)
        {
            case nameof(DataType.EmailAddress):
                return DefaultEmail;
            case nameof(DataType.Url):
                return DefaultLink;
            case nameof(DataType.PhoneNumber):
                return DefaultPhone;
            case nameof(DataType.Html):
                return DefaultHtml;
        }

        if (
            CollectionEditorTypes.ListElementType(metadata.ModelType) is not null
            || CollectionEditorTypes.DictionaryTypes(metadata.ModelType) is not null
        )
        {
            return DefaultBadge;
        }

        var type = metadata.UnderlyingOrModelType;
        if (
            type == typeof(DateTime)
            || type == typeof(DateTimeOffset)
            || type == typeof(DateOnly)
            || type == typeof(TimeOnly)
        )
        {
            return DefaultDate;
        }

        if (type == typeof(bool))
        {
            return DefaultBoolean;
        }

        if (metadata.IsEnum)
        {
            return metadata.IsFlagsEnum ? null : DefaultEnum;
        }

        if (IsNumber(type))
        {
            return DefaultNumber;
        }

        return type == typeof(string) || IsRecord(type) ? DefaultText : null;
    }

    // A related record, such as a product's category: a class without text of its own, which shows its resource's title
    private static bool IsRecord(Type type) =>
        type.IsClass
        && type != typeof(object)
        && !typeof(IEnumerable).IsAssignableFrom(type)
        && type.GetMethod(
            nameof(ToString),
            BindingFlags.Public | BindingFlags.Instance,
            []
        )?.DeclaringType == typeof(object);

    private static bool IsNumber(Type type) =>
        Type.GetTypeCode(type)
            is TypeCode.Byte
                or TypeCode.SByte
                or TypeCode.Int16
                or TypeCode.UInt16
                or TypeCode.Int32
                or TypeCode.UInt32
                or TypeCode.Int64
                or TypeCode.UInt64
                or TypeCode.Single
                or TypeCode.Double
                or TypeCode.Decimal;
}
