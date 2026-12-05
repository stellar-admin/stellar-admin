namespace StellarAdmin.UI;

internal sealed class AccordionItemContext
{
    public bool Disabled { get; init; }

    public int HeadingLevel { get; init; } = 3;

    public bool HiddenUntilFound { get; init; }

    public bool KeepMounted { get; init; }

    public bool NonCollapsibleOpen { get; init; }

    public bool Open { get; init; }
}
