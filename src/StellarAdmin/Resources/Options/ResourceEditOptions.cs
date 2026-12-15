namespace StellarAdmin.Resources.Options;

/// <summary>
///     Stores the configuration of a resource's edit form.
/// </summary>
public abstract class ResourceEditOptions : ResourceFormOptions
{
    // The page's record summary: its own, or once checked, the resource's when the form edits the resource
    internal ResourceSummaryOptions? Summary { get; set; }
}
