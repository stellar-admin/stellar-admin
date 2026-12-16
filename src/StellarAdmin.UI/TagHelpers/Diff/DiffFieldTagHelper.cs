using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a single field row inside an <c>&lt;sa-diff&gt;</c>.
/// </summary>
[HtmlTargetElement("sa-diff-field")]
public sealed class DiffFieldTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the plain-text value after the change.
    /// </summary>
    /// <remarks>
    ///     Use an <c>&lt;sa-diff-after&gt;</c> child instead for values with markup. The field
    ///     cannot set both.
    /// </remarks>
    [HtmlAttributeName("after")]
    public string? After { get; set; }

    /// <summary>
    ///     Gets or sets the plain-text value before the change.
    /// </summary>
    /// <remarks>
    ///     Use an <c>&lt;sa-diff-before&gt;</c> child instead for values with markup. The field
    ///     cannot set both.
    /// </remarks>
    [HtmlAttributeName("before")]
    public string? Before { get; set; }

    /// <summary>
    ///     Gets or sets how the field changed.
    /// </summary>
    /// <value>
    ///     One of the enumeration values, or <see langword="null" /> to infer the change from the
    ///     parent diff operation and the supplied before/after values.
    /// </value>
    [HtmlAttributeName("change")]
    public DiffChange? Change { get; set; }

    /// <summary>
    ///     Gets or sets the placeholder text shown when a before or after value is absent.
    /// </summary>
    /// <value>The placeholder text. The default is <c>"Empty"</c>.</value>
    [HtmlAttributeName("empty-text")]
    public string? EmptyText { get; set; }

    /// <summary>
    ///     Gets or sets the human-readable field label.
    /// </summary>
    [HtmlAttributeName("label")]
    public string? Label { get; set; }

    /// <summary>
    ///     Gets or sets optional secondary metadata displayed under the label, such as the
    ///     property name or path.
    /// </summary>
    [HtmlAttributeName("meta")]
    public string? Meta { get; set; }

    /// <summary>
    ///     Gets or sets a single plain-text value for unchanged, create, or delete fields.
    /// </summary>
    /// <remarks>
    ///     Cannot be combined with <see cref="Before" />, <see cref="After" />,
    ///     <c>&lt;sa-diff-before&gt;</c>, or <c>&lt;sa-diff-after&gt;</c>.
    /// </remarks>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     The field combines shorthand attributes with matching child tags or combines
    ///     <see cref="Value" /> with before/after values.
    /// </exception>
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var diffContext = GetContext<DiffContext>(context);
        var operation = diffContext?.Operation ?? DiffOperation.Update;

        var fieldContext = new DiffFieldContext();
        SetContext(context, fieldContext);

        var childContent = await output.GetChildContentAsync();

        var hasBeforeAttr = Before is not null;
        var hasAfterAttr = After is not null;
        var hasValueAttr = Value is not null;
        var hasBeforeChild = fieldContext.BeforeContent is not null;
        var hasAfterChild = fieldContext.AfterContent is not null;

        if (hasBeforeAttr && hasBeforeChild)
        {
            throw new InvalidOperationException(
                "<sa-diff-field> cannot set both the 'before' attribute and an <sa-diff-before> child."
            );
        }

        if (hasAfterAttr && hasAfterChild)
        {
            throw new InvalidOperationException(
                "<sa-diff-field> cannot set both the 'after' attribute and an <sa-diff-after> child."
            );
        }

        if (hasValueAttr && (hasBeforeAttr || hasAfterAttr || hasBeforeChild || hasAfterChild))
        {
            throw new InvalidOperationException(
                "<sa-diff-field> cannot combine the 'value' attribute with before/after attributes or child elements."
            );
        }

        IHtmlContent? beforeContent = hasBeforeChild
            ? fieldContext.BeforeContent
            : hasBeforeAttr
                ? new HtmlContentBuilder().Append(Before!)
                : null;

        IHtmlContent? afterContent = hasAfterChild
            ? fieldContext.AfterContent
            : hasAfterAttr
                ? new HtmlContentBuilder().Append(After!)
                : null;

        IHtmlContent? sameContent = hasValueAttr
            ? new HtmlContentBuilder().Append(Value!)
            : !childContent.IsEmptyOrWhiteSpace
                ? childContent
                : null;

        if (operation == DiffOperation.Create && afterContent is null && sameContent is not null)
        {
            afterContent = sameContent;
            sameContent = null;
        }
        else if (
            operation == DiffOperation.Delete
            && beforeContent is null
            && sameContent is not null
        )
        {
            beforeContent = sameContent;
            sameContent = null;
        }

        var effectiveChange =
            Change
            ?? InferChange(
                operation,
                beforeContent is not null,
                afterContent is not null,
                sameContent is not null
            );

        diffContext?.Record(effectiveChange);

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "diff-field");
        output.Attributes.SetAttribute("data-change", effectiveChange.GetDataAttributeText());
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-diff-field", output.GetUserSuppliedClass())
        );

        var content = new HtmlContentBuilder();
        content.AppendHtml(BuildLabel());
        content.AppendHtml(
            BuildValues(effectiveChange, beforeContent, afterContent, sameContent)
        );

        output.Content.SetHtmlContent(content);
    }

    private static DiffChange InferChange(
        DiffOperation operation,
        bool hasBefore,
        bool hasAfter,
        bool hasSame
    )
    {
        if (operation == DiffOperation.Create)
        {
            return DiffChange.Added;
        }

        if (operation == DiffOperation.Delete)
        {
            return DiffChange.Removed;
        }

        if (hasSame)
        {
            return DiffChange.Unchanged;
        }

        return (hasBefore, hasAfter) switch
        {
            (true, true) => DiffChange.Modified,
            (false, true) => DiffChange.Added,
            (true, false) => DiffChange.Removed,
            (false, false) => DiffChange.Unchanged,
        };
    }

    private TagBuilder BuildLabel()
    {
        var label = new TagBuilder("div");
        label.AddCssClass("sa-diff-label");
        label.Attributes["data-slot"] = "diff-label";

        var row = new TagBuilder("div");
        row.AddCssClass("sa-diff-label-row");

        var dot = new TagBuilder("span");
        dot.AddCssClass("sa-diff-change-dot");
        dot.Attributes["aria-hidden"] = "true";
        row.InnerHtml.AppendHtml(dot);

        var name = new TagBuilder("span");
        name.AddCssClass("sa-diff-label-name");
        name.InnerHtml.Append(Label ?? string.Empty);
        row.InnerHtml.AppendHtml(name);

        label.InnerHtml.AppendHtml(row);

        if (!string.IsNullOrWhiteSpace(Meta))
        {
            var meta = new TagBuilder("span");
            meta.AddCssClass("sa-diff-label-meta");
            meta.InnerHtml.Append(Meta);
            label.InnerHtml.AppendHtml(meta);
        }

        return label;
    }

    private TagBuilder BuildValues(
        DiffChange change,
        IHtmlContent? beforeContent,
        IHtmlContent? afterContent,
        IHtmlContent? sameContent
    )
    {
        var values = new TagBuilder("div");
        values.AddCssClass("sa-diff-values");
        values.Attributes["data-slot"] = "diff-values";

        var emptyLabel = EmptyText ?? "Empty";

        if (change == DiffChange.Unchanged)
        {
            var same = new TagBuilder("div");
            same.AddCssClass("sa-diff-same");
            same.Attributes["data-slot"] = "diff-same";
            same.InnerHtml.AppendHtml(
                sameContent ?? beforeContent ?? afterContent ?? BuildEmpty(emptyLabel)
            );
            values.InnerHtml.AppendHtml(same);
            return values;
        }

        var before = new TagBuilder("div");
        before.AddCssClass("sa-diff-before");
        before.Attributes["data-slot"] = "diff-before";
        before.InnerHtml.AppendHtml(beforeContent ?? BuildEmpty(emptyLabel));
        values.InnerHtml.AppendHtml(before);

        var arrow = new TagBuilder("span");
        arrow.AddCssClass("sa-diff-arrow");
        arrow.Attributes["data-slot"] = "diff-arrow";
        arrow.Attributes["aria-hidden"] = "true";
        arrow.InnerHtml.Append("→");
        values.InnerHtml.AppendHtml(arrow);

        var after = new TagBuilder("div");
        after.AddCssClass("sa-diff-after");
        after.Attributes["data-slot"] = "diff-after";
        after.InnerHtml.AppendHtml(afterContent ?? BuildEmpty(emptyLabel));
        values.InnerHtml.AppendHtml(after);

        return values;
    }

    private static TagBuilder BuildEmpty(string emptyLabel)
    {
        var empty = new TagBuilder("span");
        empty.AddCssClass("sa-diff-empty");
        empty.InnerHtml.Append(emptyLabel);
        return empty;
    }
}
