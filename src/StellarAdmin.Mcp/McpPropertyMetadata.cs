using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Text;
using StellarAdmin.Resources.Displays;

namespace StellarAdmin.Mcp;

internal static class McpPropertyMetadata
{
    public static string GetLabel(PropertyInfo property)
    {
        var display = property.GetCustomAttribute<DisplayAttribute>();
        if (display?.GetName() is { Length: > 0 } displayName)
        {
            return displayName;
        }

        var displayNameAttr = property.GetCustomAttribute<DisplayNameAttribute>();
        if (displayNameAttr?.DisplayName is { Length: > 0 } name)
        {
            return name;
        }

        return SplitPropertyName(property.Name);
    }

    public static string? GetDescription(PropertyInfo property)
    {
        var display = property.GetCustomAttribute<DisplayAttribute>();
        if (display?.GetDescription() is { Length: > 0 } displayDescription)
        {
            return displayDescription;
        }

        var descriptionAttr = property.GetCustomAttribute<DescriptionAttribute>();
        if (descriptionAttr?.Description is { Length: > 0 } description)
        {
            return description;
        }

        return null;
    }

    public static string? GetFormat(PropertyInfo property)
    {
        var dataType = property.GetCustomAttribute<DataTypeAttribute>();
        if (dataType is null)
        {
            return null;
        }

        return dataType.DataType switch
        {
            DataType.EmailAddress => "email",
            DataType.Url => "uri",
            DataType.ImageUrl => "image-url",
            DataType.PhoneNumber => "phone",
            DataType.Currency => "currency",
            DataType.Date => "date",
            DataType.Time => "time",
            DataType.DateTime => "date-time",
            DataType.Duration => "duration",
            DataType.MultilineText => "multiline",
            DataType.Html => "html",
            DataType.Password => "password",
            DataType.CreditCard => "credit-card",
            DataType.PostalCode => "postal-code",
            DataType.Custom when !string.IsNullOrWhiteSpace(dataType.CustomDataType) =>
                dataType.CustomDataType,
            _ => null,
        };
    }

    public static McpFieldConstraints? GetConstraints(PropertyInfo property)
    {
        int? minLength = null;
        int? maxLength = null;
        object? minimum = null;
        object? maximum = null;
        string? pattern = null;

        foreach (var attribute in property.GetCustomAttributes<ValidationAttribute>(inherit: true))
        {
            switch (attribute)
            {
                case StringLengthAttribute stringLength:
                    if (stringLength.MinimumLength > 0)
                    {
                        minLength = minLength.HasValue
                            ? Math.Max(minLength.Value, stringLength.MinimumLength)
                            : stringLength.MinimumLength;
                    }

                    if (stringLength.MaximumLength >= 0)
                    {
                        maxLength = maxLength.HasValue
                            ? Math.Min(maxLength.Value, stringLength.MaximumLength)
                            : stringLength.MaximumLength;
                    }

                    break;

                case MinLengthAttribute minAttr when minAttr.Length > 0:
                    minLength = minLength.HasValue
                        ? Math.Max(minLength.Value, minAttr.Length)
                        : minAttr.Length;
                    break;

                case MaxLengthAttribute maxAttr when maxAttr.Length > 0:
                    maxLength = maxLength.HasValue
                        ? Math.Min(maxLength.Value, maxAttr.Length)
                        : maxAttr.Length;
                    break;

                case LengthAttribute lengthAttr:
                    if (lengthAttr.MinimumLength > 0)
                    {
                        minLength = minLength.HasValue
                            ? Math.Max(minLength.Value, lengthAttr.MinimumLength)
                            : lengthAttr.MinimumLength;
                    }

                    if (lengthAttr.MaximumLength >= 0)
                    {
                        maxLength = maxLength.HasValue
                            ? Math.Min(maxLength.Value, lengthAttr.MaximumLength)
                            : lengthAttr.MaximumLength;
                    }

                    break;

                case RangeAttribute range:
                    minimum ??= NormalizeRangeBound(range.Minimum, range.OperandType);
                    maximum ??= NormalizeRangeBound(range.Maximum, range.OperandType);
                    break;

                case RegularExpressionAttribute regex when !string.IsNullOrEmpty(regex.Pattern):
                    pattern ??= regex.Pattern;
                    break;
            }
        }

        if (
            minLength is null
            && maxLength is null
            && minimum is null
            && maximum is null
            && pattern is null
        )
        {
            return null;
        }

        return new(minLength, maxLength, minimum, maximum, pattern);
    }

    public static string? FormatDisplayValue(object? value, PropertyInfo property)
    {
        var displayFormat = property.GetCustomAttribute<DisplayFormatAttribute>();
        if (value is null)
        {
            return displayFormat?.NullDisplayText;
        }

        if (displayFormat?.DataFormatString is { Length: > 0 } formatString)
        {
            return string.Format(CultureInfo.CurrentCulture, formatString, value);
        }

        if (value is Enum member)
        {
            return FormatEnumMember(member);
        }

        return FormatCanonicalScalar(value);
    }

    public static string? FormatCanonicalScalar(object? value) =>
        value switch
        {
            null => null,
            string s => s,
            bool b => b ? "true" : "false",
            DateTime dt => dt.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString("O", CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("O", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString("O", CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };

    private static string FormatEnumMember(Enum member)
    {
        var memberName = member.ToString();
        var field = member.GetType().GetField(memberName);
        if (field is null)
        {
            return memberName;
        }

        var displayName = field.GetCustomAttribute<DisplayAttribute>()?.GetName();
        return EnumMemberLabel.Get(memberName, displayName ?? memberName);
    }

    private static object? NormalizeRangeBound(object? bound, Type operandType)
    {
        if (bound is null)
        {
            return null;
        }

        if (bound is string s)
        {
            if (
                operandType == typeof(decimal)
                && decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var dec)
            )
            {
                return dec;
            }

            if (
                operandType == typeof(double)
                && double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var dbl)
            )
            {
                return dbl;
            }

            if (
                operandType == typeof(int)
                && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)
            )
            {
                return i;
            }

            if (
                operandType == typeof(long)
                && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l)
            )
            {
                return l;
            }
        }

        return bound;
    }

    private static string SplitPropertyName(string name)
    {
        var builder = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (
                i > 0
                && char.IsUpper(name[i])
                && (char.IsLower(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1])))
            )
            {
                builder.Append(' ');
            }

            builder.Append(name[i]);
        }

        return builder.ToString();
    }
}
