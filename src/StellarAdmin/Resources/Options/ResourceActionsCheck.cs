using System.Text.RegularExpressions;
using StellarAdmin.Diagnostics;

namespace StellarAdmin.Resources.Options;

// Custom actions need valid unique names, record actions need a resource key (and a view handler when VisibleWhen is
// set), and form-input actions need at least one field.
internal static partial class ResourceActionsCheck
{
    public static void Run<TResource>(ResourceOptions<TResource> options)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var action in options.Actions.ToArray())
        {
            if (string.IsNullOrWhiteSpace(action.Name))
            {
                options.MutableActions.Remove(action);
                options.Report(
                    ConfigurationProblemKind.InvalidActionName,
                    "An action isn't available because its name is empty.",
                    "Give the action a URL-safe name using lowercase letters, digits and hyphens.",
                    action.Source
                );
                continue;
            }

            if (!ActionNamePattern().IsMatch(action.Name))
            {
                options.MutableActions.Remove(action);
                options.Report(
                    ConfigurationProblemKind.InvalidActionName,
                    $"The `{action.Name}` action isn't available because its name isn't valid.",
                    "Use lowercase letters and digits in the action name, optionally separated by single hyphens.",
                    action.Source
                );
                continue;
            }

            if (!names.Add(action.Name))
            {
                options.MutableActions.Remove(action);
                options.Report(
                    ConfigurationProblemKind.RepeatedActionName,
                    $"The second `{action.Name}` action isn't available because another action on the resource already uses that name.",
                    "Give each action on the resource its own name.",
                    action.Source
                );
                continue;
            }

            if (action is RecordActionOptions recordAction)
            {
                if (options.KeySelector is null)
                {
                    options.MutableActions.Remove(action);
                    options.Report(
                        ConfigurationProblemKind.RecordActionWithoutKey,
                        $"The `{action.Name}` action isn't available because record actions need a resource key.",
                        "Call `UseKey` on the resource.",
                        action.Source
                    );
                    continue;
                }

                if (
                    recordAction.VisibilityPredicate is not null
                    && !ImplementsViewHandler(options)
                )
                {
                    options.MutableActions.Remove(action);
                    options.Report(
                        ConfigurationProblemKind.ActionVisibilityWithoutViewHandler,
                        $"The `{action.Name}` action isn't available because `VisibleWhen` needs {DataSource(options)} to load records.",
                        ImplementViewHandlerFix(options),
                        action.Source
                    );
                }
            }
        }
    }

    public static void RunFormFields<TResource>(ResourceOptions<TResource> options)
    {
        foreach (var action in options.Actions.ToArray())
        {
            if (action.Form is { Fields.Count: 0 })
            {
                options.MutableActions.Remove(action);
                options.Report(
                    ConfigurationProblemKind.ActionFormWithoutFields,
                    $"The `{action.Name}` action isn't available because its form has no fields.",
                    "Add at least one field to the action's form, or register the action without an input model.",
                    action.Source
                );
            }
        }
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex ActionNamePattern();

    private static string DataSource<TResource>(ResourceOptions<TResource> options) =>
        options.DataSourceType is { } type ? $"`{type.Name}`" : "the resource's data source";

    private static bool ImplementsViewHandler<TResource>(ResourceOptions<TResource> options) =>
        options.DataSourceType is { } type
        && typeof(IResourceViewHandler<TResource>).IsAssignableFrom(type);

    private static string ImplementViewHandlerFix<TResource>(ResourceOptions<TResource> options) =>
        options.DataSourceType is { } type
            ? $"Implement `IResourceViewHandler<{typeof(TResource).Name}>` on `{type.Name}`."
            : $"Use a data source that implements `IResourceViewHandler<{typeof(TResource).Name}>`.";
}
