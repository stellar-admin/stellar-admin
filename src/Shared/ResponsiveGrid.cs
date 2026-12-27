using System.Globalization;
using System.Text;

namespace StellarAdmin.UI;

internal static class ResponsiveGrid
{
    public const int AutoStart = 0;
    public const int FullSpan = int.MaxValue;
    public const int MaxColumns = 12;

    public static string? ColumnsStyle(GridTiers columns) => Format("--sa-cols", columns);

    public static GridTiers ResolveColumns(
        int? @base = null,
        int? small = null,
        int? medium = null,
        int? large = null
    )
    {
        var baseCount = ValidateColumns(@base, nameof(@base)) ?? 1;
        var smallCount = ValidateColumns(small, nameof(small)) ?? baseCount;
        var mediumCount = ValidateColumns(medium, nameof(medium)) ?? smallCount;
        var largeCount = ValidateColumns(large, nameof(large)) ?? mediumCount;

        return new(baseCount, smallCount, mediumCount, largeCount);
    }

    public static GridTiers ResolveRows(GridTiers columns, int itemCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(itemCount);

        return new(
            Rows(itemCount, columns.Base),
            Rows(itemCount, columns.Small),
            Rows(itemCount, columns.Medium),
            Rows(itemCount, columns.Large)
        );
    }

    public static GridTiers ResolveSpan(
        GridTiers columns,
        int? @base = null,
        int? small = null,
        int? medium = null,
        int? large = null
    )
    {
        var baseSpan = ValidateSpan(@base, nameof(@base)) ?? 1;
        var smallSpan = ValidateSpan(small, nameof(small)) ?? baseSpan;
        var mediumSpan = ValidateSpan(medium, nameof(medium)) ?? smallSpan;
        var largeSpan = ValidateSpan(large, nameof(large)) ?? mediumSpan;

        return new(
            Math.Min(baseSpan, columns.Base),
            Math.Min(smallSpan, columns.Small),
            Math.Min(mediumSpan, columns.Medium),
            Math.Min(largeSpan, columns.Large)
        );
    }

    public static GridTiers ResolveStart(
        GridTiers columns,
        GridTiers span,
        int? @base = null,
        int? small = null,
        int? medium = null,
        int? large = null
    )
    {
        var baseStart = ValidateStart(@base, nameof(@base)) ?? AutoStart;
        var smallStart = ValidateStart(small, nameof(small)) ?? baseStart;
        var mediumStart = ValidateStart(medium, nameof(medium)) ?? smallStart;
        var largeStart = ValidateStart(large, nameof(large)) ?? mediumStart;

        return new(
            FitStart(baseStart, columns.Base, span.Base),
            FitStart(smallStart, columns.Small, span.Small),
            FitStart(mediumStart, columns.Medium, span.Medium),
            FitStart(largeStart, columns.Large, span.Large)
        );
    }

    public static string? RowsStyle(GridTiers rows) => Format("--sa-rows", rows);

    public static string? SpanStyle(GridTiers span) => Format("--sa-span", span);

    public static string? StartStyle(GridTiers start) =>
        Format("--sa-start", start, omitted: AutoStart);

    public static int ValidateColumns(int value, string paramName)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value, 1, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MaxColumns, paramName);

        return value;
    }

    private static int FitStart(int start, int columns, int span) =>
        columns == 1 || start + span - 1 > columns ? AutoStart : start;

    // A tier at the variable's initial value is left out, since the variables are registered with
    // it and don't inherit: 1 for counts and spans, auto for starts.
    private static string? Format(string variable, GridTiers tiers, int omitted = 1)
    {
        var style = new StringBuilder();
        Append(style, variable, tiers.Base, omitted);
        Append(style, $"{variable}-sm", tiers.Small, omitted);
        Append(style, $"{variable}-md", tiers.Medium, omitted);
        Append(style, $"{variable}-lg", tiers.Large, omitted);

        return style.Length > 0 ? style.ToString() : null;
    }

    private static void Append(StringBuilder style, string variable, int value, int omitted)
    {
        if (value == omitted)
        {
            return;
        }

        if (style.Length > 0)
        {
            style.Append(';');
        }

        style.Append(variable).Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
    }

    private static int Rows(int itemCount, int columns) =>
        Math.Max(1, (itemCount + columns - 1) / columns);

    private static int? ValidateColumns(int? value, string paramName) =>
        value is { } count ? ValidateColumns(count, paramName) : null;

    private static int? ValidateStart(int? value, string paramName)
    {
        if (value is { } start)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(start, AutoStart, paramName);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(start, MaxColumns, paramName);
        }

        return value;
    }

    private static int? ValidateSpan(int? value, string paramName)
    {
        if (value is { } span)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(span, 1, paramName);
        }

        return value;
    }
}
