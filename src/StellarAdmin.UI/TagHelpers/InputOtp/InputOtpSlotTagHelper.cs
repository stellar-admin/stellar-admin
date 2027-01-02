using System.Globalization;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StellarAdmin.UI;

/// <summary>
///     Renders a slot that shows one character of the code in an <c>&lt;sa-input-otp&gt;</c>.
/// </summary>
[HtmlTargetElement("sa-input-otp-slot")]
public sealed class InputOtpSlotTagHelper : StellarAdminTagHelperBase
{
    /// <summary>
    ///     Gets or sets the position of the character that the slot shows.
    /// </summary>
    /// <value>
    ///     A zero-based position. The default is the next position in document order.
    /// </value>
    [HtmlAttributeName("index")]
    public int? Index { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var inputOtpContext = GetContext<InputOtpContext>(context);

        int index;
        if (Index.HasValue)
        {
            index = Index.Value;
        }
        else if (inputOtpContext != null)
        {
            index = inputOtpContext.NextIndex;
            inputOtpContext.NextIndex++;
        }
        else
        {
            index = 0;
        }

        output.TagName = "ui-otp-input-slot";
        output.TagMode = TagMode.StartTagAndEndTag;

        output.Attributes.SetAttribute("data-slot", "otp-input-slot");
        // data-text marks the server-rendered character as auto-generated so ui-sdk keeps
        // updating the slot when the code changes client-side.
        output.Attributes.SetAttribute("data-text", "");
        if (Index.HasValue)
        {
            output.Attributes.SetAttribute(
                "index",
                Index.Value.ToString(CultureInfo.InvariantCulture)
            );
        }
        output.Attributes.SetAttribute(
            "class",
            InputOtpRenderer.SlotClass(
                JoinCssClasses(inputOtpContext?.ClassNames?.Slot, output.GetUserSuppliedClass())
            )
        );

        // Render the character at the index for the first paint
        var character = inputOtpContext?.CharAt(index);
        if (!string.IsNullOrEmpty(character))
        {
            output.Attributes.SetAttribute("data-filled", "");
            output.Content.SetContent(character);
        }
        else
        {
            output.Content.SetContent(string.Empty);
        }
    }
}
