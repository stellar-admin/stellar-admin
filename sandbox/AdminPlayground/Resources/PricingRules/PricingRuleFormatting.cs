using System.Text.Json;
using AdminPlayground.Data;

namespace AdminPlayground.Resources.PricingRules;

internal static class PricingRuleFormatting
{
    private static readonly char[] CodeSeparators = [' ', ',', ';', '\r', '\n', '\t'];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    internal static List<PricingOption> DeserializeOptions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<PricingOption>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    internal static string FormatOptionsSummary(string? json)
    {
        var options = DeserializeOptions(json);
        if (options.Count == 0)
        {
            return "None";
        }

        return string.Join(
            ", ",
            options.Select(option =>
                $"{option.Pieces} pc / {option.Weight} kg — {option.Amount:0.00} {option.Currency}"
            )
        );
    }

    internal static string NormalizeCodes(IEnumerable<string>? values)
    {
        if (values is null)
        {
            return "";
        }

        var normalized = values
            .SelectMany(value =>
                string.IsNullOrWhiteSpace(value)
                    ? []
                    : value.Split(CodeSeparators, StringSplitOptions.RemoveEmptyEntries)
            )
            .Select(code => code.Trim().ToUpperInvariant())
            .Where(code => code.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal);

        return string.Join(' ', normalized);
    }

    internal static string NormalizeCodes(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? ""
            : NormalizeCodes(value.Split(CodeSeparators, StringSplitOptions.RemoveEmptyEntries));

    internal static string[] ParseCodes(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    internal static string SerializeOptions(List<PricingOption>? options)
    {
        if (options is null || options.Count == 0)
        {
            return "[]";
        }

        var cleaned = options
            .Select(option => new PricingOption
            {
                Pieces = option.Pieces,
                Weight = option.Weight,
                Amount = option.Amount,
                Currency = (option.Currency ?? "").Trim().ToUpperInvariant(),
                Name = string.IsNullOrWhiteSpace(option.Name) ? null : option.Name.Trim(),
            })
            .ToList();

        return JsonSerializer.Serialize(cleaned, JsonOptions);
    }
}
