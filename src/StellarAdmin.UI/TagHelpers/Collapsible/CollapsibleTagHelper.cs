using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a container whose panel can be expanded or collapsed.
/// </summary>
/// <remarks>
///     Put an <c>&lt;sa-collapsible-trigger&gt;</c> with a button inside it to open and close the
///     panel, and an <c>&lt;sa-collapsible-panel&gt;</c> with the content. Script can open and
///     close it with the element's <c>open</c> property or <c>api.toggle()</c>.
/// </remarks>
[HtmlTargetElement("sa-collapsible")]
public sealed class CollapsibleTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets a value that indicates whether the panel is open at first.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the panel starts open; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    [HtmlAttributeName("open")]
    public bool? Open { get; set; }

    /// <summary>
    ///     Gets or sets a value that indicates whether the trigger can open and close the panel.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the trigger can't open or close the panel; otherwise,
    ///     <see langword="false" />. The trigger stays focusable. The default is
    ///     <see langword="false" />.
    /// </value>
    [HtmlAttributeName("disabled")]
    public bool? Disabled { get; set; }

    /// <inheritdoc />
    protected override void OnInit(TagHelperContext context)
    {
        SetContext(
            context,
            new CollapsibleContext { Open = Open == true, Disabled = Disabled == true }
        );
    }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-collapsible";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "collapsible");
        if (Open == true)
        {
            output.Attributes.SetAttribute("open", "");
        }

        if (Disabled == true)
        {
            output.Attributes.SetAttribute("disabled", "");
        }

        CollapsibleContext.RenderState(output, Open == true, Disabled == true);

        ModuleScript.AppendOnce(output, ViewContext, "collapsible.js");

        return Task.CompletedTask;
    }
}
