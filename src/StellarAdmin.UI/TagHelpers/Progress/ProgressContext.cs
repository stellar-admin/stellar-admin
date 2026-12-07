using System.Globalization;

namespace StellarAdmin.UI;

internal sealed class ProgressContext
{
    private static readonly CultureInfo DefaultPercentCulture = CultureInfo.GetCultureInfo("en-US");

    public required CultureInfo Culture { get; init; }

    public bool IsComplete => Value is { } value && value >= Max;

    public bool IsIndeterminate => Value is null;

    public required double Max { get; init; }

    public required double Min { get; init; }

    public double? Percent => Value is { } value ? (value - Min) / (Max - Min) * 100d : null;

    public string StateAttribute =>
        IsIndeterminate ? "data-indeterminate"
        : IsComplete ? "data-complete"
        : "data-progressing";

    public required double? Value { get; init; }

    public static string FormatPercentNumber(double percent)
    {
        return percent.ToString("0.####", CultureInfo.InvariantCulture);
    }

    public static CultureInfo ResolveCulture(string? locale)
    {
        if (!string.IsNullOrWhiteSpace(locale))
        {
            return CultureInfo.GetCultureInfo(locale);
        }

        // InvariantCulture formats percentages with a space ("56 %"), which flashes against
        // ui-sdk's English first-paint formatting ("56%").
        return CultureInfo.CurrentCulture.Name.Length > 0
            ? CultureInfo.CurrentCulture
            : DefaultPercentCulture;
    }

    public string? FormatPercentValue()
    {
        if (Value is not { } value)
        {
            return null;
        }

        return ((value - Min) / (Max - Min)).ToString("P0", Culture);
    }
}
