using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a progress bar that shows how far a task has progressed, or an indeterminate bar
///     while progress is unknown.
/// </summary>
/// <remarks>
///     Add a <c>&lt;sa-progress-label&gt;</c> and a <c>&lt;sa-progress-value&gt;</c> inside to
///     show a label and the value. Omit <c>value</c> to render an indeterminate bar.
/// </remarks>
[HtmlTargetElement("sa-progress")]
public sealed class ProgressTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the locale that the value is formatted in.
    /// </summary>
    /// <value>
    ///     A BCP 47 locale tag, such as <c>de-DE</c>. The default is the page's language or browser
    ///     locale.
    /// </value>
    [HtmlAttributeName("locale")]
    public string? Locale { get; set; }

    /// <summary>
    ///     Gets or sets the value at which the task is complete.
    /// </summary>
    /// <value>
    ///     A value greater than <see cref="Min" />. The default is <c>100</c>.
    /// </value>
    [HtmlAttributeName("max")]
    public double? Max { get; set; }

    /// <summary>
    ///     Gets or sets the value at which the task has not started.
    /// </summary>
    /// <value>
    ///     A value less than <see cref="Max" />. The default is <c>0</c>.
    /// </value>
    [HtmlAttributeName("min")]
    public double? Min { get; set; }

    /// <summary>
    ///     Gets or sets the current progress.
    /// </summary>
    /// <value>
    ///     A value from <see cref="Min" /> to <see cref="Max" />, or <see langword="null" /> for an
    ///     indeterminate progress bar. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("value")]
    public double? Value { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <see cref="Min" /> isn't less than <see cref="Max" />, or <see cref="Value" /> is outside
    ///     that range.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveMin = Min ?? 0;
        var effectiveMax = Max ?? 100;

        if (effectiveMin >= effectiveMax)
        {
            throw new ArgumentOutOfRangeException(nameof(Min), "Min must be less than Max");
        }

        if (Value is { } value && (value < effectiveMin || value > effectiveMax))
        {
            throw new ArgumentOutOfRangeException(nameof(Value), "Must be between Min and Max");
        }

        var progressContext = new ProgressContext
        {
            Culture = ProgressContext.ResolveCulture(Locale),
            Max = effectiveMax,
            Min = effectiveMin,
            Value = Value,
        };

        output.TagName = "ui-progress";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "progress");
        output.Attributes.SetAttribute("role", "progressbar");
        output.Attributes.SetAttribute(
            "aria-valuemin",
            effectiveMin.ToString(CultureInfo.InvariantCulture)
        );
        output.Attributes.SetAttribute(
            "aria-valuemax",
            effectiveMax.ToString(CultureInfo.InvariantCulture)
        );

        if (Min.HasValue)
        {
            output.Attributes.SetAttribute(
                "min",
                effectiveMin.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (Max.HasValue)
        {
            output.Attributes.SetAttribute(
                "max",
                effectiveMax.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (!string.IsNullOrWhiteSpace(Locale))
        {
            output.Attributes.SetAttribute("locale", Locale);
        }

        if (Value is { } currentValue && progressContext.Percent is { } percent)
        {
            var valueText = currentValue.ToString(CultureInfo.InvariantCulture);
            var percentText = ProgressContext.FormatPercentNumber(percent);

            output.Attributes.SetAttribute("value", valueText);
            output.Attributes.SetAttribute("aria-valuenow", valueText);
            AppendInlineStyle(output, $"--progress-value: {percentText}%;");
        }

        output.Attributes.SetAttribute(progressContext.StateAttribute, "");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-progress-root", output.GetUserSuppliedClass())
        );

        var previousContext = GetContext<ProgressContext>(context);
        SetContext(context, progressContext);
        var childContent = await output.GetChildContentAsync();
        if (previousContext is null)
        {
            context.Items.Remove(typeof(ProgressContext));
        }
        else
        {
            SetContext(context, previousContext);
        }

        output.Content.SetHtmlContent(childContent);

        var trackTagBuilder = new TagBuilder("ui-progress-track");
        trackTagBuilder.Attributes.Add("data-slot", "progress-track");
        trackTagBuilder.Attributes.Add("class", JoinCssClasses("sa-progress-track"));
        trackTagBuilder.Attributes.Add(progressContext.StateAttribute, "");

        var indicatorTagBuilder = new TagBuilder("ui-progress-indicator");
        indicatorTagBuilder.Attributes.Add("data-slot", "progress-indicator");
        indicatorTagBuilder.Attributes.Add("class", JoinCssClasses("sa-progress-indicator"));
        indicatorTagBuilder.Attributes.Add(progressContext.StateAttribute, "");

        if (progressContext.Percent is { } indicatorPercent)
        {
            indicatorTagBuilder.Attributes.Add(
                "style",
                $"inset-inline-start: 0px; width: {ProgressContext.FormatPercentNumber(indicatorPercent)}%;"
            );
        }

        trackTagBuilder.InnerHtml.AppendHtml(indicatorTagBuilder);
        output.Content.AppendHtml(trackTagBuilder);

        ModuleScript.AppendOnce(output, ViewContext, "progress.js");
    }

    private static void AppendInlineStyle(TagHelperOutput output, string declaration)
    {
        if (output.Attributes["style"]?.Value?.ToString() is { Length: > 0 } existing)
        {
            var trimmed = existing.TrimEnd();
            var separator = trimmed.EndsWith(';') ? " " : "; ";
            output.Attributes.SetAttribute("style", $"{trimmed}{separator}{declaration}");
        }
        else
        {
            output.Attributes.SetAttribute("style", declaration);
        }
    }
}
