using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders tabs that switch between panels on the page.
/// </summary>
/// <remarks>
///     Place a <c>&lt;sa-tab-list&gt;</c> of <c>&lt;sa-tab&gt;</c> elements inside it, and a
///     <c>&lt;sa-tab-panel&gt;</c> for each tab. To load a panel's content when its tab is first
///     selected, listen for the <c>valuechange</c> event, which doesn't bubble: add htmx
///     attributes with <c>hx-trigger='valuechange[detail.value=="panel-id"] from:#tabs-id once'</c>
///     to the <c>&lt;sa-tab-panel&gt;</c>, where <c>tabs-id</c> is the <c>id</c> of the
///     <c>&lt;sa-tabs&gt;</c>.
/// </remarks>
[HtmlTargetElement("sa-tabs")]
public sealed class TabsTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets when moving between tabs with the arrow keys selects a tab.
    /// </summary>
    /// <value>
    ///     The default is <see cref="TabsActivation.Automatic" />. Use
    ///     <see cref="TabsActivation.Manual" /> when showing a panel loads its content.
    /// </value>
    [HtmlAttributeName("activation")]
    public TabsActivation? Activation { get; set; }

    /// <summary>
    ///     Gets or sets the <c>id</c> of the panel that is shown first.
    /// </summary>
    /// <value>
    ///     The <c>id</c> of a <c>&lt;sa-tab-panel&gt;</c>. The default is the first tab's panel.
    /// </value>
    [HtmlAttributeName("value")]
    public string? Value { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var tabsId = output.Attributes["id"]?.Value?.ToString() is { Length: > 0 } id
            ? id
            : $"--sa-tabs-{GetUniqueId(context)}";
        SetContext(
            context,
            new TabsContext
            {
                TabsId = tabsId,
                SelectedPanelId = string.IsNullOrWhiteSpace(Value) ? null : Value,
            }
        );

        output.TagName = "ui-tabs";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("id", tabsId);
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-tabs-container", output.GetUserSuppliedClass())
        );

        output.Content.SetHtmlContent(await output.GetChildContentAsync());

        // The first tab or panel picks the selection when no value does
        var tabs = GetContext<TabsContext>(context);
        if (tabs?.SelectedPanelId != null)
        {
            output.Attributes.SetAttribute("default-value", tabs.SelectedPanelId);
        }

        if (Activation is { } activation and not TabsActivation.Automatic)
        {
            output.Attributes.SetAttribute("activation", activation.GetDataAttributeText());
        }

        if (tabs?.IsVertical == true)
        {
            output.Attributes.SetAttribute("orientation", "vertical");
        }

        ModuleScript.AppendOnce(output, ViewContext, "tabs.js");
    }
}
