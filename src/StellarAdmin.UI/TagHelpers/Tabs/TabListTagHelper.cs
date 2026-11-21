using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a list of tabs.
/// </summary>
/// <remarks>
///     The list holds <c>&lt;sa-tab-link&gt;</c> elements that link to other pages. Inside a
///     <c>&lt;sa-tabs&gt;</c>, it holds <c>&lt;sa-tab&gt;</c> elements that switch between
///     panels. A horizontal list moves the tabs that don't fit into a More menu at its end,
///     unless <see cref="Overflow" /> is <see cref="TabListOverflow.None" />.
/// </remarks>
[HtmlTargetElement("sa-tab-list")]
public sealed class TabListTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TabListTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the More menu's icon.</param>
    public TabListTagHelper(IOptions<IconOptions> iconOptions)
    {
        _iconOptions = iconOptions.Value;
    }

    /// <summary>
    ///     Gets or sets the text of the button that opens the menu of the tabs that don't fit.
    /// </summary>
    /// <value>
    ///     The button's text. The default is "More".
    /// </value>
    [HtmlAttributeName("more-label")]
    public string? MoreLabel { get; set; }

    /// <summary>
    ///     Gets or sets the direction in which the tabs are arranged.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the direction. The default is
    ///     <see cref="TabListOrientation.Horizontal" />.
    /// </value>
    [HtmlAttributeName("orientation")]
    public TabListOrientation? Orientation { get; set; }

    /// <summary>
    ///     Gets or sets what the list does with the tabs that don't fit on one line.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the behavior. The default is
    ///     <see cref="TabListOverflow.Menu" />. A vertical list ignores it.
    /// </value>
    [HtmlAttributeName("overflow")]
    public TabListOverflow? Overflow { get; set; }

    /// <summary>
    ///     Gets or sets the visual style of the tab list.
    /// </summary>
    /// <value>
    ///     One of the enumeration values that specifies the style. The default is
    ///     <see cref="TabListVariant.Default" />.
    /// </value>
    [HtmlAttributeName("variant")]
    public TabListVariant? Variant { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var effectiveOrientation = Orientation ?? TabListOrientation.Horizontal;
        var effectiveVariant = Variant ?? TabListVariant.Default;
        var hasMenu =
            effectiveOrientation == TabListOrientation.Horizontal
            && (Overflow ?? TabListOverflow.Menu) == TabListOverflow.Menu;

        // sel-tab-list fits the tabs to the list's width
        output.TagName = hasMenu ? "sel-tab-list" : "div";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "tabs");
        output.Attributes.SetAttribute(
            "data-orientation",
            effectiveOrientation.GetDataAttributeText()
        );

        // The author's class belongs to the host only; the inner list carries its own classes.
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-tabs", output.GetUserSuppliedClass())
        );

        var tabs = GetContext<TabsContext>(context);
        var inTabs = tabs is not null;
        if (tabs is not null)
        {
            tabs.IsVertical = effectiveOrientation == TabListOrientation.Vertical;
        }

        // Only tabs that switch panels form ui-sdk's tab list; link tabs keep link semantics.
        var tabListTagBuilder = new TagBuilder(inTabs ? "ui-tabs-list" : "div");
        if (!inTabs)
        {
            tabListTagBuilder.Attributes.Add("data-slot", "tabs-list");
        }

        tabListTagBuilder.Attributes.Add("data-variant", effectiveVariant.GetDataAttributeText());
        tabListTagBuilder.Attributes.Add(
            "class",
            JoinCssClasses(
                "sa-tabs-list",
                effectiveVariant == TabListVariant.Default
                    ? "sa-tabs-list-variant-default"
                    : "sa-tabs-list-variant-line"
            )
        );

        tabListTagBuilder.InnerHtml.AppendHtml(await output.GetChildContentAsync());

        // sel-tab-list fills the More menu with the tabs it hides
        if (hasMenu)
        {
            tabListTagBuilder.InnerHtml.AppendHtml(RenderMoreMenu());
        }

        output.Content.AppendHtml(tabListTagBuilder);
    }

    // The trigger is hidden until sel-tab-list hides a tab
    private IHtmlContent RenderMoreMenu()
    {
        var triggerTagBuilder = new TagBuilder("button");
        triggerTagBuilder.Attributes.Add("type", "button");
        triggerTagBuilder.Attributes.Add("data-tabs-more", "");
        triggerTagBuilder.Attributes.Add("class", "sa-tabs-trigger sa-tabs-more");
        triggerTagBuilder.Attributes.Add("hidden", "");
        triggerTagBuilder.InnerHtml.Append(MoreLabel ?? "More");
        triggerTagBuilder.InnerHtml.AppendHtml(
            _iconOptions.RenderIcon(SemanticIconRole.DropdownIndicator, ("data-icon", "inline-end"))
        );

        var trigger = new TagBuilder("ui-menu-trigger");
        trigger.InnerHtml.AppendHtml(triggerTagBuilder);

        var content = new TagBuilder("ui-menu-content");
        content.Attributes.Add("hidden", "");
        content.Attributes.Add("side", "bottom");
        content.Attributes.Add("align", "start");
        content.Attributes.Add("side-offset", "8");
        content.Attributes.Add("class", "sa-dropdown-menu-content");

        var menu = new TagBuilder("ui-menu");
        menu.InnerHtml.AppendHtml(trigger);
        menu.InnerHtml.AppendHtml(content);

        return menu;
    }
}
