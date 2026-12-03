using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a message that describes loading and failed results in a command menu, such as
///     "Searching…".
/// </summary>
/// <remarks>
///     Screen readers announce its content as it changes. Place it outside the
///     <c>&lt;sa-command-list&gt;</c>, and set the command element's <c>status</c> attribute to
///     <c>loading</c>, <c>error</c> or <c>idle</c>.
/// </remarks>
[HtmlTargetElement("sa-command-status")]
public sealed class CommandStatusTagHelper : StellarAdminTagHelperBase
{
    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-command-status";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-command-status", output.GetUserSuppliedClass())
        );

        return Task.CompletedTask;
    }
}
