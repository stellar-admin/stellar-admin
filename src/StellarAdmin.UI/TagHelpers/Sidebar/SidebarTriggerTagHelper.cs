using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a button that expands and collapses the sidebar.
/// </summary>
/// <remarks>
///     Place the button in the same <c>&lt;sa-sidebar-wrapper&gt;</c> as the sidebar, or set
///     <c>for</c> to the wrapper's <c>id</c> when placing it outside. The button shows a toggle icon
///     unless you give it content.
/// </remarks>
[HtmlTargetElement("sa-sidebar-trigger")]
public sealed class SidebarTriggerTagHelper : StellarAdminTagHelperBase
{
    private readonly IconOptions _iconOptions;

    /// <summary>
    ///     Gets or sets the <c>id</c> of the sidebar wrapper this trigger toggles when it isn't
    ///     inside one.
    /// </summary>
    /// <value>
    ///     The <c>id</c> of an <c>&lt;sa-sidebar-wrapper&gt;</c>, or <see langword="null" /> to
    ///     toggle the sidebar wrapper the trigger is in. The default is <see langword="null" />.
    /// </value>
    [HtmlAttributeName("for")]
    public string? For { get; set; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SidebarTriggerTagHelper" /> class.
    /// </summary>
    /// <param name="iconOptions">The icon options that supply the toggle icon.</param>
    public SidebarTriggerTagHelper(IOptions<IconOptions> iconOptions)
    {
        ArgumentNullException.ThrowIfNull(iconOptions);
        _iconOptions = iconOptions.Value;
    }

    /// <inheritdoc />
    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var userClass = output.GetUserSuppliedClass();
        var button = new TagBuilder("button");

        foreach (var attribute in output.Attributes)
        {
            if (string.Equals(attribute.Name, "class", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            button.Attributes[attribute.Name] = attribute.Value?.ToString() ?? string.Empty;
        }

        output.Attributes.Clear();

        output.TagName = "ui-sa-sidebar-trigger";
        output.TagMode = TagMode.StartTagAndEndTag;

        if (!string.IsNullOrWhiteSpace(For))
        {
            output.Attributes.SetAttribute("for", For);
        }

        var initialOpen = GetParentTagHelper<SidebarWrapperTagHelper>()?.InitialOpen ?? true;

        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "sidebar-trigger";
        if (!button.Attributes.ContainsKey("aria-label"))
        {
            button.Attributes["aria-label"] = "Toggle Sidebar";
        }

        button.Attributes["aria-expanded"] = initialOpen ? "true" : "false";
        button.Attributes["data-state"] = initialOpen ? "open" : "closed";
        button.Attributes["class"] = JoinCssClasses(
            ButtonRenderingHelper.GetCssClasses(ButtonVariant.Ghost, ButtonSize.IconSmall),
            userClass
        );

        // Default icon, unless the user supplied their own content.
        var childContent = await output.GetChildContentAsync();
        if (!childContent.IsEmptyOrWhiteSpace)
        {
            button.InnerHtml.AppendHtml(childContent);
        }
        else
        {
            button.InnerHtml.AppendHtml(
                _iconOptions.RenderIcon(SemanticIconRole.ToggleSidebar, ("class", "size-4"))
            );
        }

        output.Content.SetHtmlContent(button);
    }
}
