using StellarAdmin.Resources.Editors;

namespace StellarAdmin.Areas.StellarAdmin;

// Groups choices by ChoiceGroup at the position of each group's first choice, preserving media,
// descriptions, and disabled state. Ungrouped choices stay in place as standalone sections.
internal static class ChoiceGrouping
{
    public static List<ChoiceSection> Create(IReadOnlyList<ChoiceItem> choices)
    {
        var sections = new List<ChoiceSection>();
        var groups = new Dictionary<ChoiceGroup, List<ChoiceItem>>();

        foreach (var choice in choices)
        {
            if (choice.Group is { } group)
            {
                if (!groups.TryGetValue(group, out var items))
                {
                    items = [];
                    groups.Add(group, items);
                    sections.Add(new ChoiceSection(group, items));
                }

                items.Add(choice);
            }
            else
            {
                sections.Add(new ChoiceSection(null, [choice]));
            }
        }

        return sections;
    }
}

internal sealed record ChoiceSection(ChoiceGroup? Group, IReadOnlyList<ChoiceItem> Choices);
