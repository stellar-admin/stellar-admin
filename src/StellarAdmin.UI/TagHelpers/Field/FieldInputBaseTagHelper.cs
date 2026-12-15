using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Provides the base class for form controls that render their own label, description and
///     error, and bind to the model with <c>asp-for</c>.
/// </summary>
/// <remarks>
///     A derived class renders the control in <see cref="RenderInput" />. This class wraps it in
///     a field and places it in the enclosing <c>&lt;sa-grid&gt;</c>, if there is one.
/// </remarks>
public abstract class FieldInputBaseTagHelper : StellarAdminTagHelperBase, IGridPlacement
{
    private readonly IHtmlGenerator _htmlGenerator;
    private string? _descriptionId;
    private string? _errorId;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FieldInputBaseTagHelper" /> class.
    /// </summary>
    /// <param name="htmlGenerator">The generator that renders a bound label and error.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="htmlGenerator" /> is <see langword="null" />.
    /// </exception>
    protected FieldInputBaseTagHelper(IHtmlGenerator htmlGenerator)
    {
        _htmlGenerator = htmlGenerator ?? throw new ArgumentNullException(nameof(htmlGenerator));
    }

    private const string ForAttributeName = "asp-for";

    /// <summary>
    ///     Gets or sets the number of columns the field spans in an <c>&lt;sa-grid&gt;</c>.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>full</c> for every column. The default is <c>1</c>.
    /// </value>
    /// <remarks>
    ///     The span is limited to the grid's column count at each width.
    /// </remarks>
    [HtmlAttributeName("column-span")]
    public string? ColumnSpan { get; set; }

    /// <summary>
    ///     Gets or sets the number of columns the field spans when the grid is at least 56rem wide.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>full</c> for every column. The default is the span at
    ///     40rem.
    /// </value>
    [HtmlAttributeName("column-span-lg")]
    public string? ColumnSpanLarge { get; set; }

    /// <summary>
    ///     Gets or sets the number of columns the field spans when the grid is at least 40rem wide.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>full</c> for every column. The default is the span at
    ///     30rem.
    /// </value>
    [HtmlAttributeName("column-span-md")]
    public string? ColumnSpanMedium { get; set; }

    /// <summary>
    ///     Gets or sets the number of columns the field spans when the grid is at least 30rem wide.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>full</c> for every column. The default is the span at the
    ///     smallest width.
    /// </value>
    [HtmlAttributeName("column-span-sm")]
    public string? ColumnSpanSmall { get; set; }

    /// <summary>
    ///     Gets or sets the column the field starts at in an <c>&lt;sa-grid&gt;</c>.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>auto</c> to follow the previous item. The default is
    ///     <c>auto</c>.
    /// </value>
    /// <remarks>
    ///     Ignored at a width where the grid has one column or the field would extend past the last
    ///     column.
    /// </remarks>
    [HtmlAttributeName("column-start")]
    public string? ColumnStart { get; set; }

    /// <summary>
    ///     Gets or sets the column the field starts at when the grid is at least 56rem wide.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>auto</c> to follow the previous item. The default is the
    ///     start at 40rem.
    /// </value>
    /// <remarks>
    ///     Ignored at a width where the grid has one column or the field would extend past the last
    ///     column.
    /// </remarks>
    [HtmlAttributeName("column-start-lg")]
    public string? ColumnStartLarge { get; set; }

    /// <summary>
    ///     Gets or sets the column the field starts at when the grid is at least 40rem wide.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>auto</c> to follow the previous item. The default is the
    ///     start at 30rem.
    /// </value>
    /// <remarks>
    ///     Ignored at a width where the grid has one column or the field would extend past the last
    ///     column.
    /// </remarks>
    [HtmlAttributeName("column-start-md")]
    public string? ColumnStartMedium { get; set; }

    /// <summary>
    ///     Gets or sets the column the field starts at when the grid is at least 30rem wide.
    /// </summary>
    /// <value>
    ///     A number from 1 to 12, or <c>auto</c> to follow the previous item. The default is the
    ///     start at the smallest width.
    /// </value>
    /// <remarks>
    ///     Ignored at a width where the grid has one column or the field would extend past the last
    ///     column.
    /// </remarks>
    [HtmlAttributeName("column-start-sm")]
    public string? ColumnStartSmall { get; set; }

    /// <summary>
    ///     Gets or sets the field's description.
    /// </summary>
    /// <value>
    ///     The default is the description from the bound property's metadata.
    /// </value>
    [HtmlAttributeName("description")]
    public string? Description { get; set; }

    /// <summary>
    ///     Gets or sets an error message to show for the field.
    /// </summary>
    /// <remarks>
    ///     Setting it also marks the control as invalid.
    /// </remarks>
    [HtmlAttributeName("error")]
    public string? Error { get; set; }

    /// <summary>
    ///     Gets or sets the model property that the control is bound to.
    /// </summary>
    [HtmlAttributeName(ForAttributeName)]
    public ModelExpression? For { get; set; }

    /// <summary>
    ///     Gets or sets the text of the field's label.
    /// </summary>
    /// <value>
    ///     The default is the display name of the bound property.
    /// </value>
    [HtmlAttributeName("label")]
    public string? Label { get; set; }

    /// <summary>
    ///     Gets the CSS classes added to the field's label, description, error and wrapper.
    /// </summary>
    /// <value>
    ///     The classes, or <see langword="null" /> to add none. The default is
    ///     <see langword="null" />.
    /// </value>
    protected virtual FieldClassNames? FieldClasses => null;

    /// <summary>
    ///     Gets the <c>id</c> of the element that the field's label targets.
    /// </summary>
    protected string? LabelForId { get; private protected set; }

    // When set, the automatically rendered label gets this id and no for attribute, so a
    // non-labelable control (such as a choice group) can reference it with aria-labelledby.
    private protected string? LabelId { get; set; }

    /// <summary>
    ///     Gets or sets the name that the control's value is posted under.
    /// </summary>
    /// <value>
    ///     The default is the name of the bound property.
    /// </value>
    [HtmlAttributeName("name")]
    public string? Name { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the control is wrapped in a field with its
    ///     label, description and error.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the control is wrapped in a field; otherwise,
    ///     <see langword="false" />. The default is to wrap it when it has a label, description,
    ///     error or bound property and isn't already inside a field.
    /// </value>
    [HtmlAttributeName("wrap-in-field")]
    public bool? WrapInField { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public required ViewContext ViewContext { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     A column span or start isn't valid.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var fieldLayout = await InternalRenderInput(context, output);

        if (ShouldRenderFieldWrapper())
        {
            await RenderFieldWrapper(context, output, fieldLayout);
        }

        // Directly in a grid, the field (or the bare input) sits in a grid item that carries its
        // placement, since the input may render inside its own wrapper
        var grid = GetEnclosingGrid(context);
        var placementStyle = GridLayout.PlacementStyle(grid, context.TagName, this);
        if (grid is not null)
        {
            GridLayout.WrapInItem(output, placementStyle);
        }
    }

    /// <summary>
    ///     Renders the control into the output.
    /// </summary>
    /// <param name="context">The context of the executing tag helper.</param>
    /// <param name="output">The output to render the control into.</param>
    /// <param name="htmlAttributes">
    ///     The attributes to pass to the framework's HTML generator, or <see langword="null" /> when
    ///     there are none.
    /// </param>
    /// <returns>
    ///     A task whose result is the layout of the field's parts around the control.
    /// </returns>
    protected abstract Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    );

    private protected string? ResolveName()
    {
        if (!string.IsNullOrEmpty(Name))
        {
            return Name;
        }

        // An editor template binds asp-for="@Model", whose name is empty and lives in the prefix
        if (For is not null)
        {
            var fullName = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);

            return string.IsNullOrEmpty(fullName) ? null : fullName;
        }

        return null;
    }

    private async Task<FieldLayout> InternalRenderInput(
        TagHelperContext context,
        TagHelperOutput output
    )
    {
        if (Name != null)
        {
            output.CopyHtmlAttribute(nameof(Name), context);
        }

        // Without asp-for the framework generates no id, so an implicit label would have nothing
        // to point at: mint one from the tag's unique id (unless the author supplied one) and
        // target it from the label. Model-bound inputs get their id and label from the framework.
        if (For == null)
        {
            if (
                Label != null
                && !output.Attributes.ContainsName("id")
                && ShouldRenderFieldWrapper()
            )
            {
                output.Attributes.SetAttribute("id", $"sa-{GetUniqueId(context)}");
            }

            LabelForId = output.Attributes["id"]?.Value?.ToString();
        }

        IDictionary<string, object?>? htmlAttributes = null;
        if (
            string.IsNullOrEmpty(For?.Name)
            && string.IsNullOrEmpty(ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix)
            && !string.IsNullOrEmpty(Name)
        )
        {
            htmlAttributes = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                { "name", Name },
            };
        }

        return await RenderInput(context, output, htmlAttributes);
    }

    private async Task RenderDescriptionControl(
        TagHelperContext context,
        TagHelperContent targetContent
    )
    {
        if (For != null || Description != null)
        {
            var descriptionTagHelperOutput = new TagHelperOutput(
                string.Empty,
                _descriptionId == null
                    ? [new TagHelperAttribute("class", FieldClasses?.Description ?? string.Empty)]
                    :
                    [
                        new TagHelperAttribute("id", _descriptionId),
                        new TagHelperAttribute("class", FieldClasses?.Description ?? string.Empty),
                    ],
                (_, _) =>
                    Description == null
                        ? Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
                        : Task.FromResult(new DefaultTagHelperContent().Append(Description))
            );
            var fieldDescriptionTagHelper = new FieldDescriptionTagHelper()
            {
                For = For,
                ViewContext = ViewContext,
            };
            await fieldDescriptionTagHelper.ProcessAsync(context, descriptionTagHelperOutput);

            targetContent.AppendHtml(descriptionTagHelperOutput);
        }
    }

    private async Task RenderFieldPart(
        TagHelperContext context,
        TagHelperContent targetContent,
        FieldPart part
    )
    {
        switch (part)
        {
            case FieldPart.Label:
                await RenderLabelControl(context, targetContent);
                break;
            case FieldPart.Description:
                await RenderDescriptionControl(context, targetContent);
                break;
            case FieldPart.Error:
                await RenderErrorControl(context, targetContent);
                break;
        }
    }

    private async Task RenderFieldParts(
        TagHelperContext context,
        TagHelperContent targetContent,
        IReadOnlyList<FieldPart> parts,
        FieldOrientation orientation
    )
    {
        if (parts.Count == 0)
        {
            return;
        }

        if (orientation == FieldOrientation.Vertical)
        {
            foreach (var part in parts)
            {
                await RenderFieldPart(context, targetContent, part);
            }

            return;
        }

        // Beside the control, the parts are kept stacked together in a field content container
        var fieldContentOutput = new TagHelperOutput(
            string.Empty,
            [new TagHelperAttribute("class", FieldClasses?.Content ?? string.Empty)],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
        );
        var fieldContentTagHelper = new FieldContentTagHelper();
        await fieldContentTagHelper.ProcessAsync(context, fieldContentOutput);

        foreach (var part in parts)
        {
            await RenderFieldPart(context, fieldContentOutput.Content, part);
        }

        targetContent.AppendHtml(fieldContentOutput);
    }

    private async Task RenderFieldWrapper(
        TagHelperContext context,
        TagHelperOutput output,
        FieldLayout fieldLayout
    )
    {
        var fieldTagBuilder = new FieldTagBuilder(fieldLayout.Orientation, FieldClasses?.Root);

        output.PreElement.AppendHtml(fieldTagBuilder.RenderStartTag());
        await RenderFieldParts(
            context,
            output.PreElement,
            fieldLayout.BeforeControl,
            fieldLayout.Orientation
        );
        await RenderFieldParts(
            context,
            output.PostElement,
            fieldLayout.AfterControl,
            fieldLayout.Orientation
        );
        output.PostElement.AppendHtml(fieldTagBuilder.RenderEndTag());
    }

    private async Task RenderErrorControl(TagHelperContext context, TagHelperContent targetContent)
    {
        if (For != null || Error != null)
        {
            var errorTagHelperOutput = new TagHelperOutput(
                string.Empty,
                _errorId == null
                    ? [new TagHelperAttribute("class", FieldClasses?.Error ?? string.Empty)]
                    :
                    [
                        new TagHelperAttribute("id", _errorId),
                        new TagHelperAttribute("class", FieldClasses?.Error ?? string.Empty),
                    ],
                (_, _) =>
                    Error == null
                        ? Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
                        : Task.FromResult(new DefaultTagHelperContent().Append(Error))
            );
            var fieldErrorTagHelper = new FieldErrorTagHelper(_htmlGenerator)
            {
                For = For,
                ViewContext = ViewContext,
            };
            await fieldErrorTagHelper.ProcessAsync(context, errorTagHelperOutput);

            targetContent.AppendHtml(errorTagHelperOutput);
        }
    }

    private async Task RenderLabelControl(TagHelperContext context, TagHelperContent targetContent)
    {
        if (For != null || Label != null)
        {
            var labelTagHelperOutput = new TagHelperOutput(
                string.Empty,
                LabelId != null
                        ?
                        [
                            new TagHelperAttribute("id", LabelId),
                            new TagHelperAttribute("class", FieldClasses?.Label ?? string.Empty),
                        ]
                    : LabelForId == null
                        ? [new TagHelperAttribute("class", FieldClasses?.Label ?? string.Empty)]
                    :
                    [
                        new TagHelperAttribute("for", LabelForId),
                        new TagHelperAttribute("class", FieldClasses?.Label ?? string.Empty),
                    ],
                (_, _) =>
                    Label == null
                        ? Task.FromResult<TagHelperContent>(new DefaultTagHelperContent())
                        : Task.FromResult(new DefaultTagHelperContent().Append(Label))
            );
            var fieldLabelTagHelper = new FieldLabelTagHelper(_htmlGenerator)
            {
                For = For,
                ViewContext = ViewContext,
            };
            await fieldLabelTagHelper.ProcessAsync(context, labelTagHelperOutput);
            if (LabelId != null)
            {
                // The framework label adds a for attribute from asp-for
                labelTagHelperOutput.Attributes.RemoveAll("for");
            }

            targetContent.AppendHtml(labelTagHelperOutput);
        }
    }

    /// <summary>
    ///     Adds the accessibility attributes that connect the control to its field.
    /// </summary>
    /// <param name="context">The context of the executing tag helper.</param>
    /// <param name="attributes">The attributes of the control.</param>
    /// <param name="layout">The layout that <see cref="RenderInput" /> returns.</param>
    /// <remarks>
    ///     Adds <c>aria-describedby</c> for the field's description and error, after any ids
    ///     already there, and adds <c>aria-invalid</c> when the field has an error, unless the
    ///     control already has it. Call it from <see cref="RenderInput" />.
    /// </remarks>
    protected void ApplyFieldAttributes(
        TagHelperContext context,
        TagHelperAttributeList attributes,
        FieldLayout layout
    )
    {
        if (!attributes.ContainsName("aria-invalid") && IsInvalid())
        {
            attributes.SetAttribute("aria-invalid", "true");
        }

        if (!ShouldRenderFieldWrapper())
        {
            return;
        }

        var describedBy = attributes["aria-describedby"]?.Value?.ToString();
        if (
            HasFieldPart(layout, FieldPart.Description)
            && (
                !string.IsNullOrWhiteSpace(Description)
                || For?.Metadata.Description is { Length: > 0 }
            )
        )
        {
            _descriptionId = $"sa-{GetUniqueId(context)}-description";
            describedBy = JoinCssClasses(describedBy, _descriptionId);
        }

        if (HasFieldPart(layout, FieldPart.Error) && (For != null || Error != null))
        {
            _errorId = $"sa-{GetUniqueId(context)}-error";
            describedBy = JoinCssClasses(describedBy, _errorId);
        }

        if (!string.IsNullOrEmpty(describedBy))
        {
            attributes.SetAttribute("aria-describedby", describedBy);
        }
    }

    // A label can't target a group such as a list editor, so a rendered field label is referenced
    // by id instead
    private protected void LabelGroup(TagHelperAttributeList attributes, string id)
    {
        var labelled =
            attributes.ContainsName("aria-label") || attributes.ContainsName("aria-labelledby");
        if (WillRenderFieldLabel())
        {
            LabelId = $"{id}-label";
            if (!labelled)
            {
                attributes.SetAttribute("aria-labelledby", LabelId);
            }
        }
        else if (!labelled && (Label ?? For?.Metadata.DisplayName ?? For?.Name) is { } groupLabel)
        {
            attributes.SetAttribute("aria-label", groupLabel);
        }
    }

    private protected bool IsInvalid() =>
        !string.IsNullOrEmpty(Error)
        || For != null
            && ViewContext.ViewData.ModelState.TryGetValue(
                ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name),
                out var entry
            )
            && entry.Errors.Count > 0;

    private static bool HasFieldPart(FieldLayout layout, FieldPart part) =>
        layout.BeforeControl.Contains(part) || layout.AfterControl.Contains(part);

    private protected bool WillRenderFieldLabel() =>
        ShouldRenderFieldWrapper() && (For != null || Label != null);

    private bool ShouldRenderFieldWrapper()
    {
        // It the user explicitly indicated whether we should render a field, then we honor that
        if (WrapInField.HasValue)
        {
            return WrapInField.Value;
        }

        // If we're rendering inside a field tag helper, we don't render another one
        if (GetParentTagHelper<FieldTagHelper>() != null)
        {
            return false;
        }

        // If any of the explicit field attributes or the asp-for attribute is set, we will render a field
        if (For != null || Label != null || Description != null || Error != null)
        {
            return true;
        }

        // If none of the above conditions are true, do not render a field
        return false;
    }
}
