using System.Collections;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders an input that selects a number, or a range of numbers, by dragging thumbs along a
///     track.
/// </summary>
/// <remarks>
///     The slider posts one value under its name, and a range as <c>start/end</c>, which model
///     binding splits into one value per thumb.
/// </remarks>
[HtmlTargetElement("sa-slider")]
public sealed class SliderTagHelper : FieldInputBaseTagHelper<SliderClassNames>
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SliderTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator that renders the field's label and messages.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> is <see langword="null" />.
    /// </exception>
    public SliderTagHelper(IHtmlGenerator htmlGenerator)
        : base(htmlGenerator) { }

    /// <summary>
    ///     Gets or sets the lowest value that the slider can take.
    /// </summary>
    /// <value>
    ///     The lowest value, which must be less than the maximum. The default is <c>0</c>.
    /// </value>
    [HtmlAttributeName("min")]
    public double? Min { get; set; }

    /// <summary>
    ///     Gets or sets the highest value that the slider can take.
    /// </summary>
    /// <value>
    ///     The highest value, which must be greater than the minimum. The default is <c>100</c>.
    /// </value>
    [HtmlAttributeName("max")]
    public double? Max { get; set; }

    /// <summary>
    ///     Gets or sets the distance between the values that the slider can take.
    /// </summary>
    /// <value>
    ///     The distance, which must be positive. The default is <c>1</c>.
    /// </value>
    [HtmlAttributeName("step")]
    public double? Step { get; set; }

    /// <summary>
    ///     Gets or sets how far Page Up, Page Down and Shift with an arrow key move a thumb.
    /// </summary>
    /// <value>
    ///     The distance, which must be positive. The default is ten steps.
    /// </value>
    [HtmlAttributeName("large-step")]
    public double? LargeStep { get; set; }

    /// <summary>
    ///     Gets or sets how many steps apart neighboring thumbs of a range slider stay.
    /// </summary>
    /// <value>
    ///     The number of steps. The default is <c>0</c>.
    /// </value>
    [HtmlAttributeName("min-steps-between-thumbs")]
    public int? MinStepsBetweenThumbs { get; set; }

    /// <summary>
    ///     Gets or sets the direction of the slider's track.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the direction. The default is
    ///     <see cref="SliderOrientation.Horizontal" />.
    /// </value>
    [HtmlAttributeName("orientation")]
    public SliderOrientation? Orientation { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the slider is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the slider is disabled and can't be moved; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A disabled slider's value isn't posted.
    /// </remarks>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the value can't be changed.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the value can't be changed; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A read-only slider looks like an editable one and its thumbs can still be focused, and
    ///     its value is posted.
    /// </remarks>
    [HtmlAttributeName("readonly")]
    public bool? ReadOnly { get; set; }

    /// <summary>
    ///     Gets or sets the value of each thumb.
    /// </summary>
    /// <value>
    ///     A number, or numbers separated by slashes such as <c>20/80</c> for a range slider.
    ///     Each number must be between the minimum and maximum. The default is a single thumb at
    ///     the minimum.
    /// </value>
    /// <remarks>
    ///     The slider shows one thumb for each value. Ignored when bound with <c>asp-for</c> to a
    ///     model value that isn't <see langword="null" /> or empty.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Gets or sets the locale that values are formatted in.
    /// </summary>
    /// <value>
    ///     A locale name, such as <c>de-DE</c>. The default is the current culture.
    /// </value>
    /// <remarks>
    ///     The locale applies to <c>&lt;sa-slider-value&gt;</c>, generated mark labels and the
    ///     value that screen readers announce for each thumb.
    /// </remarks>
    [HtmlAttributeName("locale")]
    public string? Locale { get; set; }

    /// <summary>
    ///     Gets or sets the accessible names of the thumbs of a range slider.
    /// </summary>
    /// <value>
    ///     A comma-separated list of names in thumb order, such as
    ///     <c>Minimum price,Maximum price</c>. A name can't contain a comma. The default names
    ///     every thumb after the field label.
    /// </value>
    [HtmlAttributeName("thumb-labels")]
    public string? ThumbLabels { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the form that the slider's values post with.
    /// </summary>
    /// <remarks>
    ///     Use it when the slider isn't inside the form.
    /// </remarks>
    [HtmlAttributeName("form")]
    public string? FormName { get; set; }

    /// <inheritdoc />
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <see cref="Min" /> isn't less than <see cref="Max" />, <see cref="Step" /> isn't
    ///     positive, <see cref="LargeStep" /> isn't positive, or a value isn't between the minimum
    ///     and maximum.
    /// </exception>
    protected override async Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        var effectiveMin = Min ?? 0;
        var effectiveMax = Max ?? 100;
        var effectiveStep = Step ?? 1;
        var effectiveOrientation = Orientation ?? SliderOrientation.Horizontal;
        var effectiveDisabled = Disabled ?? false;
        var effectiveReadOnly = !effectiveDisabled && (ReadOnly ?? false);

        if (effectiveMin >= effectiveMax)
        {
            throw new ArgumentOutOfRangeException(nameof(Min), "Min must be less than Max");
        }

        if (effectiveStep <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Step), "Step must be positive");
        }

        if (LargeStep <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(LargeStep), "LargeStep must be positive");
        }

        var decimals = Math.Max(
            SliderContext.CountDecimals(effectiveMin),
            SliderContext.CountDecimals(effectiveStep)
        );

        var values = ResolveValues(effectiveMin, effectiveMax);
        foreach (var value in values)
        {
            if (value < effectiveMin || value > effectiveMax)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(Value),
                    "Each slider value must be between Min and Max"
                );
            }
        }

        // Razor binds an empty attribute, including one set from null, as an empty string
        var culture = string.IsNullOrEmpty(Locale)
            ? CultureInfo.CurrentCulture
            : CultureInfo.GetCultureInfo(Locale);
        var thumbLabels = ThumbLabels?.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );

        var orientationText = effectiveOrientation.GetDataAttributeText();
        var inputName = ResolveName();
        var userClass = output.GetUserSuppliedClass();

        // The host is ui-sdk's ui-slider, which is form-associated: it posts one value under the
        // name, a range as "start/end", so the base's name stays on it and no hidden inputs render.
        output.Attributes.RemoveAll("name");
        output.TagName = "ui-slider";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (inputName != null)
        {
            output.Attributes.SetAttribute("name", inputName);
        }

        output.Attributes.SetAttribute(
            "default-value",
            string.Join('/', values.Select(v => v.ToString(CultureInfo.InvariantCulture)))
        );
        output.Attributes.SetAttribute("min", effectiveMin.ToString(CultureInfo.InvariantCulture));
        output.Attributes.SetAttribute("max", effectiveMax.ToString(CultureInfo.InvariantCulture));
        output.Attributes.SetAttribute(
            "step",
            effectiveStep.ToString(CultureInfo.InvariantCulture)
        );
        if (LargeStep != null)
        {
            output.Attributes.SetAttribute(
                "large-step",
                LargeStep.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        if (MinStepsBetweenThumbs > 0)
        {
            output.Attributes.SetAttribute(
                "min-steps-between-thumbs",
                MinStepsBetweenThumbs.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        output.Attributes.SetAttribute("orientation", orientationText);
        output.Attributes.SetAttribute("data-orientation", orientationText);

        // ui-sdk formats the shown and announced values in the same locale as the marks
        if (culture.Name.Length > 0)
        {
            output.Attributes.SetAttribute("locale", culture.Name);
        }

        if (FormName != null)
        {
            output.Attributes.SetAttribute("form", FormName);
        }

        if (effectiveDisabled)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        if (effectiveReadOnly)
        {
            output.Attributes.SetAttribute("read-only", "");
            output.Attributes.SetAttribute("data-readonly", "true");
        }

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-slider", ClassNames?.Control, userClass)
        );

        // The server places the indicator and thumbs for the first paint; ui-sdk takes over
        var lowPercent = values.Count > 1 ? Percent(values.Min(), effectiveMin, effectiveMax) : 0d;
        var highPercent = Percent(values.Max(), effectiveMin, effectiveMax);

        var control = new TagBuilder("ui-slider-control");
        control.Attributes.Add("class", "sa-slider-control");

        var track = new TagBuilder("ui-slider-track");
        track.Attributes.Add("data-orientation", orientationText);
        track.Attributes.Add("class", JoinCssClasses("sa-slider-track", ClassNames?.Track));

        var range = new TagBuilder("ui-slider-indicator");
        range.Attributes.Add("data-orientation", orientationText);
        range.Attributes.Add("class", JoinCssClasses("sa-slider-range", ClassNames?.Range));
        range.Attributes.Add("style", RangeStyle(effectiveOrientation, lowPercent, highPercent));
        track.InnerHtml.AppendHtml(range);

        // Publish the resolved state before rendering children so marks can position themselves.
        var sliderContext = new SliderContext
        {
            ClassNames = ClassNames,
            Min = effectiveMin,
            Max = effectiveMax,
            Step = effectiveStep,
            Decimals = decimals,
            Orientation = effectiveOrientation,
            Culture = culture,
        };
        SetContext(context, sliderContext);
        var childContent = await output.GetChildContentAsync();

        // The thumbs are what a screen reader reaches, so they carry the field's descriptions and
        // invalid state rather than the host.
        var thumbAttributes = new TagHelperAttributeList();
        foreach (var name in new[] { "aria-describedby", "aria-invalid", "aria-labelledby" })
        {
            if (output.Attributes[name] is { } attribute)
            {
                thumbAttributes.Add(attribute);
                output.Attributes.Remove(attribute);
            }
        }

        ApplyFieldAttributes(context, thumbAttributes, FieldLayout.Stacked);

        // A label cannot target the host or a thumb, so a rendered field label is referenced by id
        if (WillRenderFieldLabel())
        {
            LabelId = $"sa-{GetUniqueId(context)}-label";
            if (!thumbAttributes.ContainsName("aria-labelledby"))
            {
                thumbAttributes.SetAttribute("aria-labelledby", LabelId);
            }
        }

        for (var index = 0; index < values.Count; index++)
        {
            var thumb = new TagBuilder("ui-slider-thumb");
            thumb.Attributes.Add("index", index.ToString(CultureInfo.InvariantCulture));
            thumb.Attributes.Add("data-orientation", orientationText);
            foreach (var attribute in thumbAttributes)
            {
                thumb.Attributes.Add(attribute.Name, attribute.Value?.ToString());
            }

            if (thumbLabels != null && index < thumbLabels.Length)
            {
                // Its own name tells a range thumb apart from the others
                thumb.Attributes.Remove("aria-labelledby");
                thumb.Attributes.Add("aria-label", thumbLabels[index]);
            }

            thumb.Attributes.Add("class", JoinCssClasses("sa-slider-thumb", ClassNames?.Thumb));
            thumb.Attributes.Add(
                "style",
                ThumbStyle(effectiveOrientation, Percent(values[index], effectiveMin, effectiveMax))
            );
            track.InnerHtml.AppendHtml(thumb);
        }

        // The marks precede the track, so the thumbs paint over them
        if (sliderContext.Marks != null)
        {
            control.InnerHtml.AppendHtml(sliderContext.Marks);
        }

        control.InnerHtml.AppendHtml(track);

        // Other content, such as a label and <sa-slider-value>, sits above the control, as in ui-sdk
        output.Content.SetHtmlContent(childContent);
        output.Content.AppendHtml(control);

        // A range posts "start/end"; the marker tells model binding to split it into values
        if (inputName != null && values.Count > 1)
        {
            var marker = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
            marker.Attributes.Add("type", "hidden");
            marker.Attributes.Add("name", SliderRangeValueProviderFactory.MarkerPrefix + inputName);
            marker.Attributes.Add("value", "true");
            if (FormName != null)
            {
                marker.Attributes.Add("form", FormName);
            }

            if (effectiveDisabled)
            {
                marker.Attributes.Add("disabled", "disabled");
            }

            output.PostElement.AppendHtml(marker);
        }

        ModuleScript.AppendOnce(output, ViewContext, "slider.js");

        return FieldLayout.Stacked;
    }

    /// <summary>
    ///     Resolves the current thumb values: from the bound model when <c>asp-for</c> is set
    ///     (scalar or collection), otherwise from the slash-separated <see cref="Value" />,
    ///     otherwise a single thumb at <paramref name="min" />. Bound values are clamped to the
    ///     bounds, because a model can hold any number, such as 0 before a range applies.
    /// </summary>
    private IReadOnlyList<double> ResolveValues(double min, double max)
    {
        if (For?.Model is { } model and not string)
        {
            if (model is IEnumerable enumerable)
            {
                var fromModel = new List<double>();
                foreach (var item in enumerable)
                {
                    if (item != null)
                    {
                        fromModel.Add(
                            Math.Clamp(
                                Convert.ToDouble(item, CultureInfo.InvariantCulture),
                                min,
                                max
                            )
                        );
                    }
                }

                if (fromModel.Count > 0)
                {
                    return fromModel;
                }
            }
            else
            {
                return
                [
                    Math.Clamp(Convert.ToDouble(model, CultureInfo.InvariantCulture), min, max),
                ];
            }
        }

        if (!string.IsNullOrWhiteSpace(Value))
        {
            return Value
                .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(v => double.Parse(v, CultureInfo.InvariantCulture))
                .ToList();
        }

        return [min];
    }

    /// <summary>
    ///     Resolves the <c>name</c> applied to the posted hidden input(s): the explicit
    ///     <see cref="FieldInputBaseTagHelper.Name" /> when supplied, otherwise the fully
    ///     qualified field name from the bound expression (respecting any <c>HtmlFieldPrefix</c>).
    /// </summary>
    private string? ResolveName()
    {
        if (!string.IsNullOrEmpty(Name))
        {
            return Name;
        }

        // An editor template binds asp-for="@Model", whose name is empty and lives in the prefix
        if (For != null)
        {
            var fullName = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);

            return string.IsNullOrEmpty(fullName) ? null : fullName;
        }

        return null;
    }

    private static double Percent(double value, double min, double max) =>
        (value - min) / (max - min) * 100d;

    private static string FormatPercent(double percent) =>
        percent.ToString("0.####", CultureInfo.InvariantCulture);

    // The first paint matches the inline styles ui-sdk writes once it upgrades, so nothing moves
    private static string RangeStyle(SliderOrientation orientation, double low, double high) =>
        orientation == SliderOrientation.Vertical
            ? $"position: absolute; inset-inline: 0; bottom: {FormatPercent(low)}%; height: {FormatPercent(high - low)}%;"
            : $"position: absolute; inset-block: 0; inset-inline-start: {FormatPercent(low)}%; width: {FormatPercent(high - low)}%;";

    private static string ThumbStyle(SliderOrientation orientation, double percent)
    {
        var position = FormatPercent(percent);
        return orientation == SliderOrientation.Vertical
            ? $"position: absolute; bottom: {position}%; left: 50%; translate: -50% 50%; --slider-thumb-position: {position}%;"
            : $"position: absolute; inset-inline: {FormatPercent(percent - 50)}% {FormatPercent(50 - percent)}%; margin-inline: auto; justify-self: center; top: 50%; translate: 0 -50%; --slider-thumb-position: {position}%;";
    }
}
