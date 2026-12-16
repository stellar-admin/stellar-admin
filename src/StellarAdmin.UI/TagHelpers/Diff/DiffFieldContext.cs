using Microsoft.AspNetCore.Html;

namespace StellarAdmin.UI;

internal sealed class DiffFieldContext
{
    public IHtmlContent? BeforeContent { get; set; }

    public IHtmlContent? AfterContent { get; set; }
}
