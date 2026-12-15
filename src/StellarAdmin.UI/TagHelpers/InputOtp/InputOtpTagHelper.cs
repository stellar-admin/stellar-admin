using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;
using FrameworkInputTagHelper = Microsoft.AspNetCore.Mvc.TagHelpers.InputTagHelper;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a one-time code input with a slot for each character.
/// </summary>
/// <remarks>
///     <para>
///         The whole code posts as one form value. Slots are generated from <c>maxlength</c> and
///         <c>groups</c>, or written by hand with <c>&lt;sa-input-otp-group&gt;</c>,
///         <c>&lt;sa-input-otp-slot&gt;</c> and <c>&lt;sa-input-otp-separator&gt;</c>.
///     </para>
/// </remarks>
[HtmlTargetElement("sa-input-otp")]
public sealed class InputOtpTagHelper : FieldInputBaseTagHelper<InputOtpClassNames>
{
    private readonly IHtmlGenerator _htmlGenerator;
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="InputOtpTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator that renders a bound input, label and error.</param>
    /// <param name="iconOptions">The icon options that supply the separator icon.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> is <see langword="null" />.
    /// </exception>
    public InputOtpTagHelper(IHtmlGenerator htmlGenerator, IOptions<IconOptions> iconOptions)
        : base(htmlGenerator)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _htmlGenerator = htmlGenerator ?? throw new ArgumentNullException(nameof(htmlGenerator));
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets the number of characters in the code.
    /// </summary>
    /// <value>
    ///     The default is the sum of the group sizes, or 6 when no groups are set.
    /// </value>
    [HtmlAttributeName("maxlength")]
    public int? MaxLength { get; set; }

    /// <summary>
    ///     Gets or sets the characters that the code accepts.
    /// </summary>
    /// <value>
    ///     <c>digits</c>, <c>letters</c>, <c>alphanumeric</c>, or a regular expression that each
    ///     character must match, such as <c>[0-9A-Fa-f]</c>. The default is <c>digits</c>.
    /// </value>
    /// <remarks>
    ///     Characters that don't match are ignored when they're typed or pasted.
    /// </remarks>
    [HtmlAttributeName("pattern")]
    public string? Pattern { get; set; }

    /// <summary>
    ///     Gets or sets the sizes of the groups that the slots are split into.
    /// </summary>
    /// <value>
    ///     A comma-separated list of positive numbers, such as <c>3,3</c>. The default is one group.
    /// </value>
    /// <remarks>
    ///     When <see cref="MaxLength" /> is also set, the sizes must add up to it.
    /// </remarks>
    [HtmlAttributeName("groups")]
    public string? Groups { get; set; }

    /// <summary>
    ///     Gets or sets the kind of on-screen keyboard to show.
    /// </summary>
    /// <value>
    ///     <c>decimal</c>, <c>none</c>, <c>numeric</c>, <c>tel</c> or <c>text</c>. The default
    ///     suits <see cref="Pattern" />: <c>numeric</c> for digits, otherwise <c>text</c>.
    /// </value>
    [HtmlAttributeName("inputmode")]
    public string? InputMode { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the input is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the input is disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the code can't be changed.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the code can't be changed; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    /// <remarks>
    ///     A read-only input looks like an editable one and can still be focused, and its code is
    ///     posted.
    /// </remarks>
    [HtmlAttributeName("readonly")]
    public bool? ReadOnly { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the input is shown as invalid.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the input is shown as invalid; otherwise,
    ///     <see langword="false" />. The default is based on whether the field has an error.
    /// </value>
    [HtmlAttributeName("aria-invalid")]
    public bool? AriaInvalid { get; set; }

    /// <summary>
    ///     Gets or sets the code.
    /// </summary>
    /// <remarks>
    ///     Used when the input isn't bound with <c>asp-for</c>.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the form that the input belongs to.
    /// </summary>
    [HtmlAttributeName("form")]
    public string? FormName { get; set; }

    /// <inheritdoc />
    /// <exception cref="ArgumentException">
    ///     <see cref="Groups" /> has no sizes or a size that isn't positive, or its sizes don't add
    ///     up to <see cref="MaxLength" />.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <see cref="MaxLength" /> isn't positive.
    /// </exception>
    protected override async Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        var groupSizes = ResolveGroupSizes(out var maxLength);

        var code = For?.Model?.ToString() ?? Value ?? string.Empty;
        var fieldName = ResolveName();
        var hasError = AriaInvalid ?? (!string.IsNullOrEmpty(Error) || HasModelError(fieldName));
        var userClass = output.GetUserSuppliedClass();

        // ui-sdk takes the input inside <ui-otp-input-control> as its own, so the input keeps the
        // name, id, bound value and validation attributes rendered here.
        var inputOutput = RenderUnderlyingInput(context, fieldName, maxLength, hasError);

        // The value posts through the input, not the host. The id moves there too, so a label
        // targeting it reaches the focusable control.
        output.Attributes.RemoveAll("name");
        if (For == null && output.Attributes["id"]?.Value is { } hostId)
        {
            inputOutput.Attributes.SetAttribute("id", hostId);
            output.Attributes.RemoveAll("id");
        }

        // The input is the control a screen reader reaches, so it carries the descriptions.
        if (output.Attributes["aria-describedby"] is { } describedBy)
        {
            inputOutput.Attributes.SetAttribute(describedBy);
            output.Attributes.Remove(describedBy);
        }

        if (AriaInvalid == false)
        {
            inputOutput.Attributes.SetAttribute("aria-invalid", "false");
        }

        ApplyFieldAttributes(context, inputOutput.Attributes, FieldLayout.Stacked);
        output.TagName = "ui-otp-input";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "otp-input");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-input-otp", ClassNames?.Control, userClass)
        );
        output.Attributes.SetAttribute(
            "max-length",
            maxLength.ToString(CultureInfo.InvariantCulture)
        );
        // ui-sdk starts from default-value, not from the input's value
        if (code.Length > 0)
        {
            output.Attributes.SetAttribute("default-value", code);
        }
        if (!string.IsNullOrEmpty(Pattern))
        {
            output.Attributes.SetAttribute("pattern", Pattern);
        }
        if (!string.IsNullOrEmpty(InputMode))
        {
            output.Attributes.SetAttribute("input-mode", InputMode);
        }
        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }
        else if (ReadOnly == true)
        {
            output.Attributes.SetAttribute("read-only", "");
        }

        // Publish the shared state before rendering children so authored slots can read it.
        SetContext(context, new InputOtpContext { ClassNames = ClassNames, Code = code });

        var childContent = await output.GetChildContentAsync();
        if (!childContent.IsEmptyOrWhiteSpace)
        {
            // Author composed groups/slots/separators by hand.
            output.Content.AppendHtml(childContent);
        }
        else
        {
            AppendAutoGeneratedGroups(output, groupSizes, code);
        }

        var control = new TagBuilder("ui-otp-input-control");
        control.InnerHtml.AppendHtml(inputOutput);
        output.Content.AppendHtml(control);
        ModuleScript.AppendOnce(output, ViewContext, "otp-input.js");

        return FieldLayout.Stacked;
    }

    private TagHelperOutput RenderUnderlyingInput(
        TagHelperContext context,
        string? fieldName,
        int maxLength,
        bool hasError
    )
    {
        var inputOutput = new TagHelperOutput(
            "input",
            [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
        )
        {
            TagMode = TagMode.StartTagOnly,
        };

        if (For == null)
        {
            inputOutput.Attributes.SetAttribute("type", "text");
            if (Value != null)
            {
                inputOutput.Attributes.SetAttribute("value", Value);
            }
            if (fieldName != null)
            {
                inputOutput.Attributes.SetAttribute("name", fieldName);
            }
            if (FormName != null)
            {
                inputOutput.Attributes.SetAttribute("form", FormName);
            }
        }
        else
        {
            // Defer to the framework input helper for the name, the bound value, and the
            // unobtrusive-validation attributes (incl. the .input-validation-error class on error).
            // Leave InputTypeName unset: the framework infers "text" from the string model.
            // Setting it would make the helper copy a non-existent "type" attribute off the host.
            var frameworkInput = new FrameworkInputTagHelper(_htmlGenerator)
            {
                For = For,
                FormName = FormName,
                Value = Value,
                Name = Name,
                ViewContext = ViewContext,
            };
            frameworkInput.Process(context, inputOutput);
            inputOutput.Attributes.SetAttribute("type", "text");
        }

        // ui-sdk writes its own input attributes when it upgrades; these cover the first paint.
        inputOutput.Attributes.SetAttribute("data-slot", "otp-input-control");
        inputOutput.Attributes.SetAttribute(
            "maxlength",
            maxLength.ToString(CultureInfo.InvariantCulture)
        );
        inputOutput.Attributes.SetAttribute("autocomplete", "one-time-code");
        inputOutput.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-input-otp-input", inputOutput.Attributes["class"]?.Value?.ToString())
        );
        if (hasError)
        {
            inputOutput.Attributes.SetAttribute("aria-invalid", "true");
        }
        if (Disabled == true)
        {
            inputOutput.Attributes.SetAttribute("disabled", "disabled");
        }
        else if (ReadOnly == true)
        {
            inputOutput.Attributes.SetAttribute("readonly", "readonly");
        }

        return inputOutput;
    }

    private void AppendAutoGeneratedGroups(
        TagHelperOutput output,
        IReadOnlyList<int> groupSizes,
        string code
    )
    {
        var index = 0;
        for (var groupIndex = 0; groupIndex < groupSizes.Count; groupIndex++)
        {
            var group = InputOtpRenderer.BuildGroup(ClassNames?.Group);

            for (var slot = 0; slot < groupSizes[groupIndex]; slot++)
            {
                var character = index < code.Length ? code[index].ToString() : null;
                group.InnerHtml.AppendHtml(InputOtpRenderer.BuildSlot(character, ClassNames?.Slot));
                index++;
            }

            output.Content.AppendHtml(group);

            if (groupIndex < groupSizes.Count - 1)
            {
                var separator = new TagHelperOutput(
                    "ui-otp-input-separator",
                    [],
                    (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
                )
                {
                    TagMode = TagMode.StartTagAndEndTag,
                };
                separator.Attributes.SetAttribute("data-slot", "otp-input-separator");
                separator.Attributes.SetAttribute(
                    "class",
                    InputOtpRenderer.SeparatorClass(ClassNames?.Separator)
                );
                InputOtpRenderer.RenderDefaultSeparatorContent(separator.Content, _iconOptions);
                output.Content.AppendHtml(separator);
            }
        }
    }

    /// <summary>
    ///     Resolves the per-group slot counts and the total <paramref name="maxLength" />: from
    ///     <see cref="Groups" /> when set, otherwise a single group of <see cref="MaxLength" />
    ///     (defaulting to 6).
    /// </summary>
    private IReadOnlyList<int> ResolveGroupSizes(out int maxLength)
    {
        if (!string.IsNullOrWhiteSpace(Groups))
        {
            var sizes = Groups
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(size => int.Parse(size, CultureInfo.InvariantCulture))
                .ToList();

            if (sizes.Count == 0 || sizes.Any(size => size <= 0))
            {
                throw new ArgumentException(
                    "The 'groups' attribute must be a comma-separated list of positive integers.",
                    nameof(Groups)
                );
            }

            var sum = sizes.Sum();
            if (MaxLength.HasValue && MaxLength.Value != sum)
            {
                throw new ArgumentException(
                    "The 'groups' sizes must sum to 'maxlength'.",
                    nameof(Groups)
                );
            }

            maxLength = sum;
            return sizes;
        }

        maxLength = MaxLength ?? 6;
        if (maxLength <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaxLength),
                "Max length must be positive."
            );
        }

        return [maxLength];
    }

    /// <summary>
    ///     Resolves the <c>name</c> applied to the posted input: the explicit
    ///     <see cref="FieldInputBaseTagHelper.Name" /> when supplied, otherwise the fully qualified
    ///     field name from the bound expression (respecting any <c>HtmlFieldPrefix</c>).
    /// </summary>
    private string? ResolveName()
    {
        if (!string.IsNullOrEmpty(Name))
        {
            return Name;
        }

        if (For is not null)
        {
            var fullName = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);

            return string.IsNullOrEmpty(fullName) ? null : fullName;
        }

        return null;
    }

    private bool HasModelError(string? fieldName)
    {
        var modelState = ViewContext.ViewData.ModelState;

        if (
            !string.IsNullOrEmpty(For?.Name)
            && modelState.TryGetValue(For.Name, out var forEntry)
            && forEntry.Errors.Count > 0
        )
        {
            return true;
        }

        return !string.IsNullOrEmpty(fieldName)
            && modelState.TryGetValue(fieldName, out var nameEntry)
            && nameEntry.Errors.Count > 0;
    }
}
