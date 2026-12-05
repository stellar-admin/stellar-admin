using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a container for one or more questionnaire items.
/// </summary>
/// <remarks>
///     Place it inside your own <c>&lt;form&gt;</c>. The container handles the shortcut keys, the
///     arrow keys that move between a question's answers, and a free-text answer that replaces
///     the choices.
/// </remarks>
[HtmlTargetElement("sa-questionnaire")]
public sealed class QuestionnaireTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the context of the executing view.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext? ViewContext { get; set; }

    /// <inheritdoc />
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "ui-sa-questionnaire";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "questionnaire");
        output.Attributes.SetAttribute(
            "class",
            JoinCssClasses("sa-questionnaire", output.GetUserSuppliedClass())
        );

        ModuleScript.AppendOnce(output, ViewContext, "questionnaire.js");

        return Task.CompletedTask;
    }
}
