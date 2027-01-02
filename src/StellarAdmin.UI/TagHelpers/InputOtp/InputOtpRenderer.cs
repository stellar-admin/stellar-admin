using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using StellarAdmin.UI.Icons;

namespace StellarAdmin.UI;

/// <summary>
///     Shared rendering for the Input OTP parts so the host's auto-generated markup is identical
///     to the markup produced when the author composes <c>sa-input-otp-group</c> /
///     <c>sa-input-otp-slot</c> / <c>sa-input-otp-separator</c> by hand.
/// </summary>
internal static class InputOtpRenderer
{
    internal static string GroupClass(string? userClass) =>
        StellarAdminTagHelperBase.JoinCssClasses("sa-input-otp-group", userClass) ?? string.Empty;

    internal static string SlotClass(string? userClass) =>
        StellarAdminTagHelperBase.JoinCssClasses("sa-input-otp-slot", userClass) ?? string.Empty;

    internal static string SeparatorClass(string? userClass) =>
        StellarAdminTagHelperBase.JoinCssClasses("sa-input-otp-separator", userClass)
        ?? string.Empty;

    internal static TagBuilder BuildGroup(string? className)
    {
        var group = new TagBuilder("ui-otp-input-group");
        group.Attributes.Add("data-slot", "otp-input-group");
        group.Attributes.Add("class", GroupClass(className));
        return group;
    }

    /// <summary>
    ///     Builds a slot. The character (if any) seeds the first paint; ui-sdk shows the live code
    ///     once it upgrades the element.
    /// </summary>
    internal static TagBuilder BuildSlot(string? character, string? className)
    {
        var slot = new TagBuilder("ui-otp-input-slot");
        slot.Attributes.Add("data-slot", "otp-input-slot");
        // data-text marks the server-rendered character as auto-generated so ui-sdk keeps
        // updating the slot when the code changes client-side.
        slot.Attributes.Add("data-text", "");
        slot.Attributes.Add("class", SlotClass(className));
        if (!string.IsNullOrEmpty(character))
        {
            slot.Attributes.Add("data-filled", "");
            slot.InnerHtml.Append(character);
        }
        return slot;
    }

    /// <summary>
    ///     Renders the default separator glyph (a Lucide <c>minus</c> icon) into the given content.
    /// </summary>
    internal static void RenderDefaultSeparatorContent(
        TagHelperContent target,
        IconOptions iconOptions
    )
    {
        var iconOutput = iconOptions.RenderIcon(SemanticIconRole.OtpSeparator, ("class", "size-4"));
        target.AppendHtml(iconOutput);
    }
}
