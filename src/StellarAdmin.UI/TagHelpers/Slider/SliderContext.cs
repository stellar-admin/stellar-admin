using System.Globalization;
using Microsoft.AspNetCore.Html;

namespace StellarAdmin.UI;

/// <summary>
///     The shared state a <c>sa-slider</c> publishes for its children: the resolved bounds and
///     layout, so every mark positions and labels itself like the thumbs, and the rendered marks,
///     which the slider places in its control.
/// </summary>
internal sealed class SliderContext
{
    public SliderClassNames? ClassNames { get; init; }

    public required double Min { get; init; }

    public required double Max { get; init; }

    public required double Step { get; init; }

    // The decimal places of the minimum and step, which every stepped value shares
    public required int Decimals { get; init; }

    public required SliderOrientation Orientation { get; init; }

    public required CultureInfo Culture { get; init; }

    public IHtmlContent? Marks { get; set; }

    public string FormatValue(double value) => FormatValue(value, Culture, Decimals);

    // Matches ui-sdk, which formats with Intl.NumberFormat in the slider's locale
    public static string FormatValue(double value, CultureInfo culture, int decimals) =>
        value.ToString("#,0." + new string('#', decimals), culture);

    public static int CountDecimals(double value)
    {
        // Dividing by a one with trailing zeros normalises the decimal's scale
        var normalized = (decimal)value / 1.000000000000000000000000000000000m;

        return normalized.Scale;
    }

    // Rounds away the floating-point noise that stepping by a fraction accumulates
    public static double Round(double value, int decimals) => Math.Round(value, decimals);
}
