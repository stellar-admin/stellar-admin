using System.Text;

namespace StellarAdmin.Cli.Skills;

/// <summary>
/// Renders <see cref="ComponentInfo"/> models into the per-component reference markdown and the
/// component index. Output is deterministic and byte-stable across runs.
/// </summary>
internal sealed class Renderer(Dictionary<string, EnumInfo> enums)
{
    private const string StructureBegin = "<!-- structure:begin -->";
    private const string StructureEnd = "<!-- structure:end -->";

    private const string EnumNote =
        "> In Razor, enum values are written fully-qualified, e.g. `variant=\"ButtonVariant.Outline\"`.";

    private const string RoutingAttributesNote =
        "standard ASP.NET Core `asp-*` routing attributes (see [conventions](../conventions.md)).";

    private const string GridPlacementAttributesNote =
        "`<sa-grid>` placement attributes (`column-span[-sm|-md|-lg]`, `column-start[-sm|-md|-lg]`).";

    private const string FieldAttributesNote =
        "implicit field attributes (`asp-for`, `label`, `description`, `error`, `name`, `wrap-in-field`). See [forms](../forms.md).";

    private static readonly string[] RoutingAttributes =
    [
        "asp-action",
        "asp-area",
        "asp-controller",
        "asp-fragment",
        "asp-host",
        "asp-page",
        "asp-page-handler",
        "asp-protocol",
        "asp-route",
        "asp-all-route-data",
        "asp-route-*",
    ];

    private static readonly string[] GridPlacementAttributes =
    [
        "column-span",
        "column-span-sm",
        "column-span-md",
        "column-span-lg",
        "column-start",
        "column-start-sm",
        "column-start-md",
        "column-start-lg",
    ];

    private static readonly string[] FieldAttributes =
    [
        "asp-for",
        "label",
        "description",
        "error",
        "name",
        "wrap-in-field",
    ];

    /// <summary>
    /// Renders the markdown for a component. <paramref name="existingContent"/> is the current
    /// on-disk file (or null); its preserved structure region is carried over verbatim.
    /// </summary>
    public string RenderComponent(ComponentInfo component, string? existingContent)
    {
        var parts = new List<string> { Frontmatter(component), "# " + component.FolderName };

        var structure = PreservedStructureRegion(existingContent);

        if (
            !string.IsNullOrEmpty(component.Primary.Summary)
            && (component.Tags.Count == 1 || structure is not null)
        )
        {
            parts.Add(component.Primary.Summary);
        }

        // Only carry over a hand-authored structure region if one exists with real content;
        // simple/flat components (e.g. Switch) get no empty markers.
        if (structure is not null)
        {
            parts.Add(structure);
        }

        if (component.Tags.Count > 1)
        {
            parts.Add(TagsTable(component));
        }

        var attributes = AttributesSection(component);
        if (attributes is not null)
        {
            parts.Add(attributes);
        }

        if (component.Examples.Count > 0)
        {
            parts.Add(ExamplesSection(component.Examples));
        }

        return string.Join("\n\n", parts) + "\n";
    }

    private static string Frontmatter(ComponentInfo component)
    {
        var tags = string.Join(", ", component.Tags.Select(t => t.Name));
        return $"---\ncomponent: {component.FolderName}\ntags: [{tags}]\ngenerated: true\n---";
    }

    /// <summary>
    /// Returns the full hand-authored structure region (markers + body) from the existing file if
    /// one is present with non-whitespace content, otherwise null. This is how the "Required
    /// structure" trees on composite components (Sidebar, Sheet) are preserved across regeneration
    /// while flat components carry no empty markers.
    /// </summary>
    private static string? PreservedStructureRegion(string? existingContent)
    {
        if (string.IsNullOrEmpty(existingContent))
            return null;

        var start = existingContent.IndexOf(StructureBegin, StringComparison.Ordinal);
        if (start < 0)
            return null;

        var bodyStart = start + StructureBegin.Length;
        var end = existingContent.IndexOf(StructureEnd, bodyStart, StringComparison.Ordinal);
        if (end < 0)
            return null;

        var body = existingContent[bodyStart..end];
        if (string.IsNullOrWhiteSpace(body))
            return null;

        return StructureBegin + body + StructureEnd;
    }

    private static string TagsTable(ComponentInfo component)
    {
        var builder = new StringBuilder();
        builder.Append("## Tags\n\n");
        builder.Append("| Tag | Description |\n");
        builder.Append("|-----|-------------|\n");

        foreach (var tag in component.Tags)
            builder.Append($"| `<{tag.Name}>` | {DashIfEmpty(tag.Summary)} |\n");

        return builder.ToString().TrimEnd('\n');
    }

    private string? AttributesSection(ComponentInfo component)
    {
        var builder = new StringBuilder();
        builder.Append("## Attributes\n");

        var noteWritten = false;

        if (component.Tags.Count == 1)
        {
            var tag = component.Tags[0];
            if (tag.Attributes.Count == 0)
            {
                return null;
            }

            builder.Append('\n');
            builder.Append(RenderTagAttributes(tag, ref noteWritten));
            return builder.ToString().TrimEnd('\n');
        }

        var tagsWithAttributes = component.Tags.Where(t => t.Attributes.Count > 0).ToList();
        if (tagsWithAttributes.Count == 0)
        {
            return null;
        }

        foreach (var tag in tagsWithAttributes)
        {
            builder.Append($"\n### `<{tag.Name}>`\n\n");
            builder.Append(RenderTagAttributes(tag, ref noteWritten));
            builder.Append('\n');
        }

        return builder.ToString().TrimEnd('\n');
    }

    private string RenderTagAttributes(TagInfo tag, ref bool enumNoteWritten)
    {
        var attributeNames = tag.Attributes.Select(a => a.Name).ToHashSet(StringComparer.Ordinal);
        var omitted = new HashSet<string>(StringComparer.Ordinal);
        var inheritedNotes = new List<string>();

        if (RoutingAttributes.All(attributeNames.Contains))
        {
            omitted.UnionWith(RoutingAttributes);
            inheritedNotes.Add(RoutingAttributesNote);
        }

        if (
            !string.Equals(tag.Name, "sa-grid-item", StringComparison.Ordinal)
            && GridPlacementAttributes.All(attributeNames.Contains)
        )
        {
            omitted.UnionWith(GridPlacementAttributes);
            inheritedNotes.Add(GridPlacementAttributesNote);
        }

        if (FieldAttributes.All(attributeNames.Contains))
        {
            omitted.UnionWith(FieldAttributes);
            inheritedNotes.Add(FieldAttributesNote);
        }

        var remaining = tag.Attributes.Where(a => !omitted.Contains(a.Name)).ToList();
        var sections = new List<string>();

        if (remaining.Count > 0)
        {
            sections.Add(AttributeTable(remaining));
        }

        for (var i = 0; i < inheritedNotes.Count; i++)
        {
            var prefix = remaining.Count == 0 && i == 0 ? "Accepts " : "Also accepts ";
            sections.Add(prefix + inheritedNotes[i]);
        }

        var tagHasEnum = remaining.Any(a => enums.ContainsKey(StripNullable(a.TypeText)));
        if (tagHasEnum && !enumNoteWritten)
        {
            sections.Add(EnumNote);
            enumNoteWritten = true;
        }

        return string.Join("\n\n", sections);
    }

    private string AttributeTable(IReadOnlyList<AttributeInfo> attributes)
    {
        var builder = new StringBuilder();
        builder.Append("| Attribute | Type | Default | Values |\n");
        builder.Append("|-----------|------|---------|--------|\n");

        foreach (var attribute in attributes)
        {
            var (type, values) = TypeAndValues(attribute.TypeText);
            var def = attribute.Default == "—" ? "—" : $"`{attribute.Default}`";
            builder.Append($"| `{attribute.Name}` | {type} | {def} | {values} |\n");
        }

        return builder.ToString().TrimEnd('\n');
    }

    private (string Type, string Values) TypeAndValues(string typeText)
    {
        var stripped = StripNullable(typeText);

        if (stripped == "bool")
            return ("`bool`", "`true`, `false`");

        if (enums.TryGetValue(stripped, out var enumInfo))
        {
            var values = string.Join(", ", enumInfo.Members.Select(m => $"`{m.Name}`"));
            return ($"`{stripped}`", values);
        }

        return ($"`{stripped}`", "—");
    }

    private static string ExamplesSection(IReadOnlyList<ExampleInfo> examples)
    {
        var builder = new StringBuilder();
        builder.Append(examples.Count == 1 ? "## Example\n" : "## Examples\n");

        foreach (var example in examples)
        {
            builder.Append($"\n*From `{example.Source}`*\n\n");
            builder.Append("```razor\n");
            builder.Append(example.Snippet);
            builder.Append("\n```\n");
        }

        return builder.ToString().TrimEnd('\n');
    }

    /// <summary>Renders the component catalog index.</summary>
    public static string RenderIndex(IReadOnlyList<ComponentInfo> components, string productTitle)
    {
        var builder = new StringBuilder();
        builder.Append($"# {productTitle} component catalog\n\n");
        builder.Append("| Component | Tags | Summary |\n");
        builder.Append("|-----------|------|---------|\n");

        foreach (var component in components.OrderBy(c => c.FolderName, StringComparer.Ordinal))
        {
            var link =
                $"[{component.FolderName}](components/{Extractor.ToKebabCase(component.FolderName)}.md)";
            var tags = TagsColumn(component.Tags);
            var summary = FirstSentence(component.Primary.Summary);
            builder.Append($"| {link} | {tags} | {summary} |\n");
        }

        return builder.ToString().TrimEnd('\n') + "\n";
    }

    private static string TagsColumn(IReadOnlyList<TagInfo> tags)
    {
        var names = tags.Select(t => $"`<{t.Name}>`").ToList();
        if (names.Count > 3)
            return string.Join(", ", names.Take(3)) + ", …";

        return string.Join(", ", names);
    }

    private static string FirstSentence(string summary)
    {
        if (string.IsNullOrEmpty(summary))
            return "—";

        var idx = summary.IndexOf(". ", StringComparison.Ordinal);
        return idx < 0 ? summary : summary[..(idx + 1)];
    }

    private static string StripNullable(string typeText) =>
        typeText.EndsWith('?') ? typeText[..^1] : typeText;

    private static string DashIfEmpty(string value) => string.IsNullOrEmpty(value) ? "—" : value;
}
