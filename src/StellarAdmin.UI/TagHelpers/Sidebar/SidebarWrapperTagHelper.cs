using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders the container that lays out a sidebar beside its main content.
/// </summary>
/// <remarks>
///     Place the sidebar, its triggers and the <c>&lt;sa-sidebar-inset&gt;</c> inside the wrapper.
/// </remarks>
[HtmlTargetElement("sa-sidebar-wrapper")]
public sealed class SidebarWrapperTagHelper : StellarAdminTagHelperBase
{
    private const string SidebarWidth = "16rem";
    private const string SidebarWidthIcon = "3rem";
    private const string SidebarWidthMobile = "18rem";

    /// <summary>
    ///     Gets or sets a value that indicates whether the sidebar starts expanded on desktop.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> if the sidebar starts expanded; otherwise, <see langword="false" />.
    ///     The default is <see langword="true" />.
    /// </value>
    [HtmlAttributeName("open")]
    public bool? Open { get; set; }

    /// <summary>
    ///     Gets or sets the cookie name used to remember the sidebar's desktop open state across
    ///     requests.
    /// </summary>
    /// <value>
    ///     A cookie name, or <see langword="null" /> to disable state persistence. The default is
    ///     <see langword="null" />.
    /// </value>
    [HtmlAttributeName("cookie")]
    public string? Cookie { get; set; }

    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    internal string? SidebarId { get; private set; }

    internal bool InitialOpen { get; private set; } = true;

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-sa-sidebar";
        output.TagMode = TagMode.StartTagAndEndTag;

        // Resolve the id before child content is processed. Honor a user-supplied id;
        // otherwise generate a stable one.
        SidebarId = output.Attributes.TryGetAttribute("id", out var idAttribute)
            ? idAttribute.Value.ToString()
            : null;
        if (SidebarId == null)
        {
            SidebarId = $"--sa-sidebar-{GetUniqueId(context)}";
            output.Attributes.SetAttribute("id", SidebarId);
        }

        InitialOpen = ResolveInitialOpen();

        output.Attributes.SetAttribute("data-slot", "sidebar");
        output.Attributes.SetAttribute("data-state", InitialOpen ? "expanded" : "collapsed");
        output.Attributes.SetAttribute("data-mobile", "closed");

        if (!InitialOpen)
        {
            output.Attributes.SetAttribute("default-open", "false");
        }

        if (!string.IsNullOrWhiteSpace(Cookie))
        {
            output.Attributes.SetAttribute("cookie", Cookie);
        }

        output.Attributes.SetAttribute(
            "style",
            $"--sidebar-width: {SidebarWidth}; --sidebar-width-icon: {SidebarWidthIcon}; --sidebar-width-mobile: {SidebarWidthMobile}"
        );
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-sidebar-wrapper", output.GetUserSuppliedClass())
        );

        ModuleScript.AppendOnce(output, ViewContext, "sidebar.js");

        return Task.CompletedTask;
    }

    private bool ResolveInitialOpen()
    {
        var initialOpen = Open ?? true;
        if (
            !string.IsNullOrWhiteSpace(Cookie)
            && ViewContext?.HttpContext?.Request.Cookies.TryGetValue(Cookie, out var saved) == true
        )
        {
            if (string.Equals(saved, "collapsed", StringComparison.Ordinal))
            {
                return false;
            }

            if (string.Equals(saved, "expanded", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return initialOpen;
    }
}
