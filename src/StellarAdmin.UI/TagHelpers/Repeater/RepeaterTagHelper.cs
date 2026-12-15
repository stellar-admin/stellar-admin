using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a composable editor for a repeating list of structured items.
/// </summary>
[HtmlTargetElement("sa-repeater")]
public sealed partial class RepeaterTagHelper : FieldInputBaseTagHelper<RepeaterClassNames>
{
    private readonly IOptions<IconOptions> _icons;
    private readonly ICompositeViewEngine _viewEngine;

    /// <summary>
    ///     Gets or sets the text of the button that adds an item.
    /// </summary>
    /// <value>
    ///     The default is "Add item".
    /// </value>
    [HtmlAttributeName("add-text")]
    public string? AddText { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the repeater is disabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the repeater is disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether each item shows a duplicate action.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to allow duplicating items; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("duplicatable")]
    public bool? Duplicatable { get; set; }

    /// <summary>
    ///     Gets or sets the text shown when the repeater has no items.
    /// </summary>
    /// <value>
    ///     The default is "No items yet".
    /// </value>
    [HtmlAttributeName("empty-text")]
    public string? EmptyText { get; set; }

    /// <summary>
    ///     Gets or sets the label shown in each item's header in <see cref="RepeaterLayout.Cards" />
    ///     and <see cref="RepeaterLayout.Stacked" /> layouts.
    /// </summary>
    [HtmlAttributeName("item-label")]
    public string? ItemLabel { get; set; }

    /// <summary>
    ///     Gets or sets the name of a partial view used to render each item instead of inline child
    ///     content.
    /// </summary>
    [HtmlAttributeName("item-partial")]
    public string? ItemPartial { get; set; }

    /// <summary>
    ///     Gets or sets how the repeater arranges its items.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the layout. When omitted, the layout is
    ///     <see cref="RepeaterLayout.Table" /> if <c>&lt;sa-repeater-column&gt;</c> children are
    ///     present and <see cref="RepeaterLayout.Cards" /> otherwise.
    /// </value>
    [HtmlAttributeName("layout")]
    public RepeaterLayout? Layout { get; set; }

    /// <summary>
    ///     Gets or sets the largest number of items.
    /// </summary>
    /// <value>
    ///     The default is the length from a <see cref="MaxLengthAttribute" /> or
    ///     <see cref="LengthAttribute" /> on the bound property, or no limit.
    /// </value>
    [HtmlAttributeName("max-items")]
    public int? MaxItems { get; set; }

    /// <summary>
    ///     Gets or sets the smallest number of items.
    /// </summary>
    /// <value>
    ///     The default is the length from a <see cref="MinLengthAttribute" /> or
    ///     <see cref="LengthAttribute" /> on the bound property, or none.
    /// </value>
    [HtmlAttributeName("min-items")]
    public int? MinItems { get; set; }

    /// <summary>
    ///     Gets or sets the default item instance used to render the template for newly added rows.
    /// </summary>
    [HtmlAttributeName("new-item")]
    public object? NewItem { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether each item shows its 1-based number.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to number the items; otherwise, <see langword="false" />. The
    ///     default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("numbered")]
    public bool? Numbered { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the repeater is read-only.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to hide add, duplicate, remove, and reorder controls; otherwise,
    ///     <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("readonly")]
    public bool? ReadOnly { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether items can be reordered.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to reorder items by dragging their handle or with Alt+Up and
    ///     Alt+Down; otherwise, <see langword="false" />. The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("sortable")]
    public bool? Sortable { get; set; }

    /// <summary>
    ///     Gets or sets the texts the repeater shows as its items change.
    /// </summary>
    /// <value>
    ///     The texts, or <see langword="null" /> for the default texts.
    /// </value>
    [HtmlAttributeName("texts")]
    public RepeaterTexts? Texts { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="RepeaterTagHelper" /> class.
    /// </summary>
    /// <param name="generator">The generator that renders the field wrapper.</param>
    /// <param name="icons">The icon options that supply the add, duplicate, remove, and drag icons.</param>
    /// <param name="viewEngine">The view engine used when <see cref="ItemPartial" /> is specified.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="generator" />, <paramref name="icons" />, or <paramref name="viewEngine" />
    ///     is <see langword="null" />.
    /// </exception>
    public RepeaterTagHelper(
        IHtmlGenerator generator,
        IOptions<IconOptions> icons,
        ICompositeViewEngine viewEngine
    )
        : base(generator)
    {
        ArgumentNullException.ThrowIfNull(icons);
        _icons = icons ?? throw new ArgumentNullException(nameof(icons));
        _viewEngine = viewEngine ?? throw new ArgumentNullException(nameof(viewEngine));
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    ///     The repeater has no <c>asp-for</c>, is not bound to an array or list, has an invalid
    ///     combination of layout and <c>&lt;sa-repeater-column&gt;</c> children, or specifies a
    ///     missing <c>item-partial</c>.
    /// </exception>
    protected override async Task<FieldLayout> RenderInput(
        TagHelperContext context,
        TagHelperOutput output,
        IDictionary<string, object?>? htmlAttributes
    )
    {
        var elementType =
            For == null ? null : ChoiceGroupValue.ElementType(For.ModelExplorer.ModelType);
        if (elementType == null)
        {
            throw new InvalidOperationException(
                "A repeater requires asp-for bound to an array or list."
            );
        }

        var effectiveDisabled = Disabled ?? false;
        var effectiveReadOnly = !effectiveDisabled && (ReadOnly ?? false);
        var effectiveNumbered = Numbered ?? false;
        var effectiveSortable = !effectiveReadOnly && (Sortable ?? false);
        var effectiveDuplicatable = !effectiveReadOnly && (Duplicatable ?? false);
        var name = Name ?? ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For!.Name);
        var id = output.Attributes["id"]?.Value?.ToString() ?? $"sa-{GetUniqueId(context)}";
        var sanitizedPrefix = SanitizeIdPrefix(name);

        var validators = For!.Metadata.ValidatorMetadata;
        var minItems =
            MinItems
            ?? validators.OfType<MinLengthAttribute>().FirstOrDefault()?.Length
            ?? validators.OfType<LengthAttribute>().FirstOrDefault()?.MinimumLength;
        var maxItems =
            MaxItems
            ?? validators.OfType<MaxLengthAttribute>().FirstOrDefault()?.Length
            ?? validators.OfType<LengthAttribute>().FirstOrDefault()?.MaximumLength;
        if (maxItems < 0)
        {
            maxItems = null;
        }

        var items = For.Model is IEnumerable enumerable and not string
            ? enumerable.Cast<object?>().ToList()
            : [];
        var templateItem = NewItem ?? CreateDefaultItem(elementType);
        var texts = BuildTexts(minItems, maxItems, Texts);

        var repeaterContext = new RepeaterContext();
        var idDiscriminator = new UniqueIdDiscriminator();
        var priorRepeaterContext = GetContext<RepeaterContext>(context);
        var priorDiscriminator = GetContext<UniqueIdDiscriminator>(context);
        var priorItem = ViewContext.ViewData[RepeaterConsts.ItemKey];
        var priorPrefix = ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix;

        SetContext(context, repeaterContext);
        SetContext(context, idDiscriminator);

        IView? partialView = null;
        RepeaterLayout effectiveLayout;

        try
        {
            if (!string.IsNullOrWhiteSpace(ItemPartial))
            {
                partialView = ResolveView(ItemPartial);
                effectiveLayout = Layout ?? RepeaterLayout.Cards;
                if (effectiveLayout == RepeaterLayout.Table)
                {
                    throw new InvalidOperationException(
                        "A repeater with item-partial cannot use Table layout; use Cards or Stacked layout."
                    );
                }
            }
            else
            {
                repeaterContext.Collecting = true;
                ViewContext.ViewData[RepeaterConsts.ItemKey] = templateItem;
                ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix = $"{name}[__index__]";
                idDiscriminator.Value = $"{sanitizedPrefix}___index___";

                var collectContent = await output.GetChildContentAsync(useCachedResult: false);
                repeaterContext.Collecting = false;

                var hasColumns = repeaterContext.Columns.Count > 0;
                effectiveLayout =
                    Layout ?? (hasColumns ? RepeaterLayout.Table : RepeaterLayout.Cards);

                if (effectiveLayout == RepeaterLayout.Table)
                {
                    if (!hasColumns)
                    {
                        throw new InvalidOperationException(
                            "A repeater with Table layout requires at least one <sa-repeater-column> child."
                        );
                    }

                    if (!string.IsNullOrWhiteSpace(collectContent.GetContent()))
                    {
                        throw new InvalidOperationException(
                            "A repeater with Table layout only allows <sa-repeater-column> children."
                        );
                    }
                }
                else if (hasColumns)
                {
                    throw new InvalidOperationException(
                        $"<sa-repeater-column> can only be used when <sa-repeater> uses Table layout (current layout is {effectiveLayout})."
                    );
                }
            }

            var layoutText = effectiveLayout.GetDataAttributeText();
            var empty = items.Count == 0;
            var full = maxItems is { } max && items.Count >= max;
            var atMin = minItems is { } min && min > 0 && items.Count <= min;

            output.TagName = "ui-sa-repeater";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.RemoveAll("name");
            output.Attributes.SetAttribute("id", id);
            output.Attributes.SetAttribute("data-slot", "repeater");
            output.Attributes.SetAttribute(
                "class",
                JoinCssClasses("sa-repeater", ClassNames?.Control, output.GetUserSuppliedClass())
            );
            output.Attributes.SetAttribute("role", "group");
            output.Attributes.SetAttribute("name", name);
            output.Attributes.SetAttribute("layout", layoutText);
            output.Attributes.SetAttribute("data-layout", layoutText);
            SetFlag(output, "numbered", effectiveNumbered);
            SetFlag(output, "data-numbered", effectiveNumbered);
            SetFlag(output, "sortable", effectiveSortable);
            SetFlag(output, "data-sortable", effectiveSortable);
            SetFlag(output, "duplicatable", effectiveDuplicatable);
            SetFlag(output, "data-duplicatable", effectiveDuplicatable);
            SetFlag(output, "read-only", effectiveReadOnly);
            SetFlag(output, "data-readonly", effectiveReadOnly);
            SetFlag(output, "disabled", effectiveDisabled);

            if (minItems is { } minValue)
            {
                output.Attributes.SetAttribute("min-items", Number(minValue));
            }

            if (maxItems is { } maxValue)
            {
                output.Attributes.SetAttribute("max-items", Number(maxValue));
            }

            if (!effectiveReadOnly)
            {
                output.Attributes.SetAttribute("texts", JsonSerializer.Serialize(texts));
            }

            var content = output.Content.Clear();

            if (effectiveLayout == RepeaterLayout.Table)
            {
                var scroll = new TagBuilder("ui-sa-repeater-items");
                scroll.Attributes["class"] = "sa-repeater-table-scroll";
                scroll.Attributes["data-slot"] = "repeater-items";
                if (empty)
                {
                    scroll.Attributes["hidden"] = "hidden";
                }

                var table = new TagBuilder("table");
                table.Attributes["class"] = "sa-repeater-table";
                table.InnerHtml.AppendHtml(
                    RenderTableHead(
                        repeaterContext.Columns,
                        effectiveNumbered,
                        effectiveSortable,
                        effectiveReadOnly
                    )
                );

                var tbody = new TagBuilder("tbody");
                tbody.Attributes["class"] = "sa-repeater-table-body";
                for (var index = 0; index < items.Count; index++)
                {
                    var item = items[index] ?? CreateDefaultItem(elementType);
                    tbody.InnerHtml.AppendHtml(
                        await RenderTableRowAsync(
                            output,
                            repeaterContext,
                            idDiscriminator,
                            name,
                            sanitizedPrefix,
                            item,
                            index,
                            effectiveNumbered,
                            effectiveSortable,
                            effectiveDuplicatable,
                            effectiveDisabled,
                            effectiveReadOnly,
                            full,
                            atMin,
                            texts
                        )
                    );
                }

                table.InnerHtml.AppendHtml(tbody);
                scroll.InnerHtml.AppendHtml(table);
                content.AppendHtml(scroll);
            }
            else
            {
                var itemsContainer = new TagBuilder("ui-sa-repeater-items");
                itemsContainer.Attributes["class"] = "sa-repeater-items";
                itemsContainer.Attributes["role"] = "list";
                itemsContainer.Attributes["data-slot"] = "repeater-items";
                if (empty)
                {
                    itemsContainer.Attributes["hidden"] = "hidden";
                }

                for (var index = 0; index < items.Count; index++)
                {
                    var item = items[index] ?? CreateDefaultItem(elementType);
                    itemsContainer.InnerHtml.AppendHtml(
                        await RenderCardItemAsync(
                            output,
                            partialView,
                            idDiscriminator,
                            name,
                            sanitizedPrefix,
                            item,
                            index,
                            effectiveNumbered,
                            effectiveSortable,
                            effectiveDuplicatable,
                            effectiveDisabled,
                            effectiveReadOnly,
                            full,
                            atMin,
                            texts
                        )
                    );
                }

                content.AppendHtml(itemsContainer);
            }

            var emptyMessage = new TagBuilder("ui-sa-repeater-empty");
            emptyMessage.Attributes["class"] = "sa-repeater-empty";
            emptyMessage.Attributes["data-slot"] = "repeater-empty";
            if (!empty)
            {
                emptyMessage.Attributes["hidden"] = "hidden";
            }

            emptyMessage.InnerHtml.Append(
                effectiveReadOnly ? texts["none"] : (EmptyText ?? "No items yet")
            );
            content.AppendHtml(emptyMessage);

            if (!effectiveReadOnly)
            {
                content.AppendHtml(
                    RenderAddControl(
                        effectiveLayout,
                        items.Count,
                        maxItems,
                        full,
                        effectiveDisabled,
                        texts
                    )
                );

                var template = new TagBuilder("template");
                if (effectiveLayout == RepeaterLayout.Table)
                {
                    template.InnerHtml.AppendHtml(
                        await RenderTableRowAsync(
                            output,
                            repeaterContext,
                            idDiscriminator,
                            name,
                            sanitizedPrefix,
                            templateItem,
                            null,
                            effectiveNumbered,
                            effectiveSortable,
                            effectiveDuplicatable,
                            effectiveDisabled,
                            readOnly: false,
                            full: false,
                            atMin: false,
                            texts
                        )
                    );
                }
                else
                {
                    template.InnerHtml.AppendHtml(
                        await RenderCardItemAsync(
                            output,
                            partialView,
                            idDiscriminator,
                            name,
                            sanitizedPrefix,
                            templateItem,
                            null,
                            effectiveNumbered,
                            effectiveSortable,
                            effectiveDuplicatable,
                            effectiveDisabled,
                            readOnly: false,
                            full: false,
                            atMin: false,
                            texts
                        )
                    );
                }

                content.AppendHtml(template);
            }

            var marker = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
            marker.Attributes["type"] = "hidden";
            marker.Attributes["name"] = EmptyCollectionModelBinderProvider.MarkerPrefix + name;
            marker.Attributes["value"] = "true";
            if (effectiveDisabled)
            {
                marker.Attributes["disabled"] = "disabled";
            }

            content.AppendHtml(marker);
        }
        finally
        {
            ViewContext.ViewData[RepeaterConsts.ItemKey] = priorItem;
            ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix = priorPrefix;
            if (priorRepeaterContext != null)
            {
                SetContext(context, priorRepeaterContext);
            }
            else
            {
                context.Items.Remove(typeof(RepeaterContext));
            }

            if (priorDiscriminator != null)
            {
                SetContext(context, priorDiscriminator);
            }
            else
            {
                context.Items.Remove(typeof(UniqueIdDiscriminator));
            }
        }

        ApplyFieldAttributes(context, output.Attributes, FieldLayout.Stacked);
        LabelGroup(output.Attributes, id);
        ModuleScript.AppendOnce(output, ViewContext, "repeater.js");

        return FieldLayout.Stacked;
    }

    private static Dictionary<string, string> BuildTexts(
        int? minItems,
        int? maxItems,
        RepeaterTexts? custom
    )
    {
        var texts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["move"] = custom?.Move ?? "Move item {n}",
            ["moved"] = custom?.Moved ?? "Moved item to position {position} of {total}.",
            ["duplicate"] = custom?.Duplicate ?? "Duplicate item {n}",
            ["remove"] = custom?.Remove ?? "Remove item {n}",
            ["none"] = custom?.None ?? "None",
        };

        if (minItems is { } min and > 0)
        {
            texts["minItems"] =
                custom?.TooFew ?? $"Add at least {Number(min)} {(min == 1 ? "item" : "items")}.";
        }

        if (maxItems is { } max)
        {
            texts["count"] = custom?.Count ?? $"{{count}} / {Number(max)}";
            texts["full"] =
                custom?.Full ?? $"You can add up to {Number(max)} {(max == 1 ? "item" : "items")}.";
        }

        return texts;
    }

    private static object CreateDefaultItem(Type elementType)
    {
        try
        {
            var created = Activator.CreateInstance(elementType);
            if (created != null)
            {
                return created;
            }
        }
        catch (MissingMethodException)
        {
            // Fall through to uninitialized object for records or types without a parameterless ctor.
        }

        return RuntimeHelpers.GetUninitializedObject(elementType);
    }

    private static string Format(string template, int number) =>
        template.Replace("{n}", Number(number), StringComparison.Ordinal);

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static string SanitizeIdPrefix(string name) => InvalidIdCharsRegex().Replace(name, "_");

    private static void SetFlag(TagHelperOutput output, string name, bool value)
    {
        if (value)
        {
            output.Attributes.SetAttribute(name, "");
        }
    }

    [GeneratedRegex("[^A-Za-z0-9\\-_]")]
    private static partial Regex InvalidIdCharsRegex();

    private IHtmlContent RenderActionButton(
        string wrapperTag,
        string slot,
        SemanticIconRole iconRole,
        string label,
        bool disabled
    )
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.Attributes["class"] = "sa-repeater-action";
        button.Attributes["data-slot"] = slot;
        button.Attributes["aria-label"] = label;
        if (disabled)
        {
            button.Attributes["disabled"] = "disabled";
        }

        button.InnerHtml.AppendHtml(_icons.Value.RenderIcon(iconRole, ("aria-hidden", "true")));

        var wrapper = new TagBuilder(wrapperTag);
        wrapper.InnerHtml.AppendHtml(button);
        return wrapper;
    }

    private IHtmlContent RenderAddControl(
        RepeaterLayout layout,
        int count,
        int? maxItems,
        bool full,
        bool disabled,
        Dictionary<string, string> texts
    )
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "repeater-add";
        button.Attributes["class"] =
            layout == RepeaterLayout.Cards
                ? "sa-button sa-button-outline sa-button-sm"
                : "sa-repeater-footer-add";

        if (full)
        {
            button.Attributes["disabled"] = "disabled";
            if (texts.TryGetValue("full", out var fullTitle))
            {
                button.Attributes["title"] = fullTitle;
            }
        }
        else if (disabled)
        {
            button.Attributes["disabled"] = "disabled";
        }

        button.InnerHtml.AppendHtml(
            _icons.Value.RenderIcon(SemanticIconRole.CollectionEditorAdd, ("aria-hidden", "true"))
        );

        var label = new TagBuilder("span");
        label.InnerHtml.Append(AddText ?? "Add item");
        button.InnerHtml.AppendHtml(label);

        TagBuilder? countElement = null;
        if (maxItems != null && texts.TryGetValue("count", out var countTemplate))
        {
            countElement = new TagBuilder("ui-sa-repeater-count");
            countElement.Attributes["class"] = "sa-repeater-count";
            countElement.Attributes["data-slot"] = "repeater-count";
            if (count == 0)
            {
                countElement.Attributes["hidden"] = "hidden";
            }

            countElement.InnerHtml.Append(
                countTemplate.Replace("{count}", Number(count), StringComparison.Ordinal)
            );
        }

        if (layout == RepeaterLayout.Cards)
        {
            var wrapper = new TagBuilder("ui-sa-repeater-add");
            wrapper.InnerHtml.AppendHtml(button);

            var footer = new TagBuilder("div");
            footer.Attributes["class"] = "sa-repeater-card-footer";
            footer.InnerHtml.AppendHtml(wrapper);
            if (countElement != null)
            {
                footer.InnerHtml.AppendHtml(countElement);
            }

            return footer;
        }

        if (countElement != null)
        {
            button.InnerHtml.AppendHtml(countElement);
        }

        var addWrapper = new TagBuilder("ui-sa-repeater-add");
        addWrapper.InnerHtml.AppendHtml(button);
        return addWrapper;
    }

    private async Task<IHtmlContent> RenderCardItemAsync(
        TagHelperOutput output,
        IView? partialView,
        UniqueIdDiscriminator idDiscriminator,
        string name,
        string sanitizedPrefix,
        object item,
        int? index,
        bool numbered,
        bool sortable,
        bool duplicatable,
        bool disabled,
        bool readOnly,
        bool full,
        bool atMin,
        Dictionary<string, string> texts
    )
    {
        var token = index is { } i ? Number(i) : "__index__";
        var displayNumber = index is { } n ? n + 1 : 1;
        var rowPrefix = $"{name}[{token}]";

        ViewContext.ViewData[RepeaterConsts.ItemKey] = item;
        ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix = rowPrefix;
        idDiscriminator.Value = $"{sanitizedPrefix}_{token}_";

        IHtmlContent bodyContent;
        if (partialView != null)
        {
            bodyContent = await RenderPartialAsync(partialView, item, rowPrefix);
        }
        else
        {
            bodyContent = await output.GetChildContentAsync(useCachedResult: false);
        }

        var itemEl = new TagBuilder("ui-sa-repeater-item");
        itemEl.Attributes["class"] = "sa-repeater-item";
        itemEl.Attributes["role"] = "listitem";
        itemEl.Attributes["data-slot"] = "repeater-item";

        var showHeader = sortable || numbered || !string.IsNullOrWhiteSpace(ItemLabel) || !readOnly;
        if (showHeader)
        {
            var header = new TagBuilder("div");
            header.Attributes["class"] = "sa-repeater-item-header";

            if (sortable)
            {
                header.InnerHtml.AppendHtml(
                    RenderHandle(Format(texts["move"], displayNumber), disabled, numberText: null)
                );
            }

            var title = new TagBuilder("span");
            title.Attributes["class"] = "sa-repeater-item-title";
            if (!string.IsNullOrWhiteSpace(ItemLabel))
            {
                var labelSpan = new TagBuilder("span");
                labelSpan.Attributes["class"] = "sa-repeater-item-label";
                labelSpan.InnerHtml.Append(ItemLabel);
                title.InnerHtml.AppendHtml(labelSpan);
            }

            if (numbered)
            {
                var numberSpan = new TagBuilder("span");
                numberSpan.Attributes["class"] = "sa-repeater-number";
                numberSpan.InnerHtml.Append(Number(displayNumber));
                title.InnerHtml.AppendHtml(numberSpan);
            }

            header.InnerHtml.AppendHtml(title);

            if (!readOnly)
            {
                var actions = new TagBuilder("div");
                actions.Attributes["class"] = "sa-repeater-item-actions";
                if (duplicatable)
                {
                    actions.InnerHtml.AppendHtml(
                        RenderActionButton(
                            "ui-sa-repeater-duplicate",
                            "repeater-duplicate",
                            SemanticIconRole.CollectionEditorDuplicate,
                            Format(texts["duplicate"], displayNumber),
                            disabled || full
                        )
                    );
                }

                actions.InnerHtml.AppendHtml(
                    RenderActionButton(
                        "ui-sa-repeater-remove",
                        "repeater-remove",
                        SemanticIconRole.CollectionEditorRemove,
                        Format(texts["remove"], displayNumber),
                        disabled || atMin
                    )
                );

                header.InnerHtml.AppendHtml(actions);
            }

            itemEl.InnerHtml.AppendHtml(header);
        }

        var body = new TagBuilder("div");
        body.Attributes["class"] = "sa-repeater-item-body";
        body.InnerHtml.AppendHtml(bodyContent);
        itemEl.InnerHtml.AppendHtml(body);

        return itemEl;
    }

    private IHtmlContent RenderHandle(string label, bool disabled, string? numberText)
    {
        var button = new TagBuilder("button");
        button.Attributes["type"] = "button";
        button.Attributes["class"] = "sa-repeater-handle";
        button.Attributes["data-slot"] = "repeater-handle";
        button.Attributes["aria-label"] = label;
        if (disabled)
        {
            button.Attributes["disabled"] = "disabled";
        }

        if (numberText != null)
        {
            var numberSpan = new TagBuilder("span");
            numberSpan.Attributes["class"] = "sa-repeater-number";
            numberSpan.Attributes["aria-hidden"] = "true";
            numberSpan.InnerHtml.Append(numberText);
            button.InnerHtml.AppendHtml(numberSpan);
        }

        button.InnerHtml.AppendHtml(
            _icons.Value.RenderIcon(
                SemanticIconRole.CollectionEditorHandle,
                ("aria-hidden", "true")
            )
        );

        var wrapper = new TagBuilder("ui-sa-repeater-handle");
        wrapper.InnerHtml.AppendHtml(button);
        return wrapper;
    }

    private async Task<IHtmlContent> RenderPartialAsync(
        IView partialView,
        object item,
        string rowPrefix
    )
    {
        var viewData = new ViewDataDictionary<object?>(ViewContext.ViewData, item) { Model = item };
        viewData.TemplateInfo.HtmlFieldPrefix = rowPrefix;

        using var writer = new StringWriter();
        await partialView.RenderAsync(new ViewContext(ViewContext, partialView, viewData, writer));
        return new HtmlString(writer.ToString());
    }

    private static IHtmlContent RenderTableHead(
        List<RepeaterColumnDefinition> columns,
        bool numbered,
        bool sortable,
        bool readOnly
    )
    {
        var thead = new TagBuilder("thead");
        thead.Attributes["class"] = "sa-repeater-table-head";
        var tr = new TagBuilder("tr");

        if (numbered || sortable)
        {
            var gutterTh = new TagBuilder("th");
            gutterTh.Attributes["class"] = "sa-repeater-col-gutter";
            gutterTh.Attributes["scope"] = "col";
            if (numbered)
            {
                gutterTh.InnerHtml.Append("#");
            }

            tr.InnerHtml.AppendHtml(gutterTh);
        }

        foreach (var column in columns)
        {
            var th = new TagBuilder("th");
            th.Attributes["scope"] = "col";
            if (!string.IsNullOrWhiteSpace(column.CssClass))
            {
                th.Attributes["class"] = column.CssClass;
            }

            if (column.Align == RepeaterColumnAlign.End)
            {
                th.Attributes["data-align"] = "end";
            }

            if (!string.IsNullOrWhiteSpace(column.Title))
            {
                th.InnerHtml.Append(column.Title);
            }

            tr.InnerHtml.AppendHtml(th);
        }

        if (!readOnly)
        {
            var actionsTh = new TagBuilder("th");
            actionsTh.Attributes["class"] = "sa-repeater-col-actions";
            actionsTh.Attributes["scope"] = "col";
            tr.InnerHtml.AppendHtml(actionsTh);
        }

        thead.InnerHtml.AppendHtml(tr);
        return thead;
    }

    private async Task<IHtmlContent> RenderTableRowAsync(
        TagHelperOutput output,
        RepeaterContext repeaterContext,
        UniqueIdDiscriminator idDiscriminator,
        string name,
        string sanitizedPrefix,
        object item,
        int? index,
        bool numbered,
        bool sortable,
        bool duplicatable,
        bool disabled,
        bool readOnly,
        bool full,
        bool atMin,
        Dictionary<string, string> texts
    )
    {
        var token = index is { } i ? Number(i) : "__index__";
        var displayNumber = index is { } n ? n + 1 : 1;

        repeaterContext.CurrentRowCells.Clear();
        ViewContext.ViewData[RepeaterConsts.ItemKey] = item;
        ViewContext.ViewData.TemplateInfo.HtmlFieldPrefix = $"{name}[{token}]";
        idDiscriminator.Value = $"{sanitizedPrefix}_{token}_";

        await output.GetChildContentAsync(useCachedResult: false);

        var tr = new TagBuilder("tr");
        tr.Attributes["class"] = "sa-repeater-item sa-repeater-table-row";
        tr.Attributes["data-slot"] = "repeater-item";

        if (numbered || sortable)
        {
            var gutterTd = new TagBuilder("td");
            gutterTd.Attributes["class"] = "sa-repeater-cell-gutter";
            var inner = new TagBuilder("div");
            inner.Attributes["class"] = "sa-repeater-gutter-inner";

            if (sortable)
            {
                inner.InnerHtml.AppendHtml(
                    RenderHandle(
                        Format(texts["move"], displayNumber),
                        disabled,
                        numbered ? Number(displayNumber) : null
                    )
                );
            }
            else if (numbered)
            {
                var numberSpan = new TagBuilder("span");
                numberSpan.Attributes["class"] = "sa-repeater-number";
                numberSpan.InnerHtml.Append(Number(displayNumber));
                inner.InnerHtml.AppendHtml(numberSpan);
            }

            gutterTd.InnerHtml.AppendHtml(inner);
            tr.InnerHtml.AppendHtml(gutterTd);
        }

        foreach (var (column, cellContent) in repeaterContext.CurrentRowCells)
        {
            var td = new TagBuilder("td");
            td.Attributes["class"] = JoinCssClasses("sa-repeater-cell", column.CssClass);
            if (column.Align == RepeaterColumnAlign.End)
            {
                td.Attributes["data-align"] = "end";
            }

            td.InnerHtml.AppendHtml(cellContent);
            tr.InnerHtml.AppendHtml(td);
        }

        if (!readOnly)
        {
            var actionsTd = new TagBuilder("td");
            actionsTd.Attributes["class"] = "sa-repeater-cell-actions";
            var actionsInner = new TagBuilder("div");
            actionsInner.Attributes["class"] = "sa-repeater-actions-inner";

            if (duplicatable)
            {
                actionsInner.InnerHtml.AppendHtml(
                    RenderActionButton(
                        "ui-sa-repeater-duplicate",
                        "repeater-duplicate",
                        SemanticIconRole.CollectionEditorDuplicate,
                        Format(texts["duplicate"], displayNumber),
                        disabled || full
                    )
                );
            }

            actionsInner.InnerHtml.AppendHtml(
                RenderActionButton(
                    "ui-sa-repeater-remove",
                    "repeater-remove",
                    SemanticIconRole.CollectionEditorRemove,
                    Format(texts["remove"], displayNumber),
                    disabled || atMin
                )
            );

            actionsTd.InnerHtml.AppendHtml(actionsInner);
            tr.InnerHtml.AppendHtml(actionsTd);
        }

        return tr;
    }

    private IView ResolveView(string viewName)
    {
        var getViewResult = _viewEngine.GetView(
            ViewContext.ExecutingFilePath,
            viewName,
            isMainPage: false
        );
        var result = getViewResult.Success
            ? getViewResult
            : _viewEngine.FindView(ViewContext, viewName, isMainPage: false);
        if (!result.Success)
        {
            var searchedLocations = getViewResult
                .SearchedLocations.Concat(result.SearchedLocations)
                .Distinct();
            throw new InvalidOperationException(
                $"The partial view '{viewName}' was not found. The following locations were "
                    + $"searched: {string.Join(", ", searchedLocations)}."
            );
        }

        return result.View;
    }
}
