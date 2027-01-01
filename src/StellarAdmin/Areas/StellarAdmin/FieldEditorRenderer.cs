using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Areas.StellarAdmin;

// A field with a binder edits the binder's value, such as a list of keys, in place of its property's. Its template
// renders that value with the property's metadata, so it keeps the property's label, description and validation.
internal static class FieldEditorRenderer
{
    public static ModelExplorer CreateExplorer(
        IModelMetadataProvider metadataProvider,
        FormFieldOptions field,
        object model,
        IServiceProvider services
    )
    {
        var explorer = metadataProvider.GetModelExplorerForType(model.GetType(), model);
        foreach (var property in field.PropertyPath)
        {
            explorer =
                explorer.GetExplorerForProperty(property.Name)
                ?? throw new ConfigurationException(
                    ConfigurationProblemKind.InvalidSelector,
                    $"`{explorer.ModelType.Name}` has no `{property.Name}` property",
                    $"Select a property of `{explorer.ModelType.Name}` for the field."
                );
        }

        if (field.Binder is null)
        {
            return explorer;
        }

        var metadata = ConvertedFieldMetadata.ForField(field, metadataProvider, services);
        return explorer.Container.GetExplorerForExpression(
            metadata,
            field.GetValue(model, services)
        );
    }

    // A form's field, from the editor data and templates the form prepared. A field whose items depend on other fields
    // renders for refreshing, disabled while any of them has no value.
    public static IHtmlContent RenderFormField(
        IHtmlHelper html,
        FormFieldOptions field,
        object model
    )
    {
        var viewData = html.ViewData;
        var editorData = (
            viewData[ViewDataKeys.EditorData] as IReadOnlyDictionary<string, object?>
        )?.GetValueOrDefault(field.FieldName);
        var templateName = (
            viewData[ViewDataKeys.EditorTemplates] as IReadOnlyDictionary<string, string>
        )?.GetValueOrDefault(field.FieldName);
        var services = html.ViewContext.HttpContext.RequestServices;
        var waitingText = FieldDependencies.GetWaitingText(
            field,
            model,
            services,
            html.MetadataProvider
        );
        var fieldViewData = new Dictionary<string, object>
        {
            [ViewDataKeys.FormFieldProperties] = CreateFieldProperties(
                field,
                model,
                editorData,
                waitingText,
                services,
                html.MetadataProvider
            ),
        };

        // A field with a binder edits the binder's value in place of its property's. A field whose configuration only
        // fails as it renders, or as its editor data was prepared, is left out.
        var editor = Guard(
            html,
            field,
            () =>
                editorData is ConfigurationException exception ? throw exception
                : field.Binder is null
                    ? html.Editor(
                        field.FieldName,
                        templateName
                            ?? FindDefaultTemplate(
                                html,
                                CreateExplorer(
                                    html.MetadataProvider,
                                    field,
                                    model,
                                    html.ViewContext.HttpContext.RequestServices
                                ).Metadata
                            ),
                        fieldViewData
                    )
                : RenderFormEditor(html, field, model, templateName, fieldViewData)
        );

        return DependentFieldRenderer.Wrap(html, field, editor, grid: false);
    }

    // A form's editor for a field with a binder, as Html.Editor renders the others
    public static IHtmlContent RenderFormEditor(
        IHtmlHelper html,
        FormFieldOptions field,
        object model,
        string? templateName,
        object additionalViewData
    )
    {
        var viewContext = html.ViewContext;
        var services = viewContext.HttpContext.RequestServices;
        var viewData = new ViewDataDictionary(html.ViewData)
        {
            ModelExplorer = CreateExplorer(html.MetadataProvider, field, model, services),
        };
        viewData.TemplateInfo.HtmlFieldPrefix = html.ViewData.TemplateInfo.GetFullHtmlFieldName(
            field.FieldName
        );

        var helper = services.GetRequiredService<IHtmlHelper>();
        ((IViewContextAware)helper).Contextualize(
            new ViewContext(viewContext, viewContext.View, viewData, viewContext.Writer)
        );

        return helper.Editor(
            string.Empty,
            templateName ?? FindDefaultTemplate(html, viewData.ModelExplorer.Metadata),
            additionalViewData
        );
    }

    // Renders a field, leaving it out when its configuration only fails as it renders, and reporting why
    public static IHtmlContent Guard(
        IHtmlHelper html,
        FormFieldOptions field,
        Func<IHtmlContent> render
    )
    {
        try
        {
            return render();
        }
        catch (ConfigurationException exception)
        {
            Report(html, field, exception);

            return HtmlString.Empty;
        }
    }

    public static async Task<IHtmlContent> GuardAsync(
        IHtmlHelper html,
        FormFieldOptions field,
        Func<Task<IHtmlContent>> render
    )
    {
        try
        {
            return await render();
        }
        catch (ConfigurationException exception)
        {
            Report(html, field, exception);

            return HtmlString.Empty;
        }
    }

    public static FormFieldProperties CreateFieldProperties(
        FormFieldOptions field,
        object model,
        object? editorData,
        string? waitingText,
        IServiceProvider services,
        IModelMetadataProvider metadataProvider
    ) =>
        new()
        {
            Description = field.Description,
            EditorData = editorData,
            Editor = field.Editor,
            FieldName = field.FieldName,
            IsBound = field.Binder is { RequiresSetter: false },
            IsDisabled = field.IsDisabled,
            IsLabelHidden = field.IsLabelHidden,
            IsReadOnly = field.IsReadOnly(model),
            Title = FieldLabels.Get(field, services, metadataProvider),
            WaitingText = waitingText,
        };

    // The template of a field without an editor, or null to leave a complex type to MVC
    private static string? FindDefaultTemplate(IHtmlHelper html, ModelMetadata metadata) =>
        EditorTemplateFinder
            .FindDefault(html.ViewContext, EditorTemplateFinder.FormFolder, metadata)
            ?.Name;

    private static void Report(
        IHtmlHelper html,
        FormFieldOptions field,
        ConfigurationException exception
    )
    {
        var httpContext = html.ViewContext.HttpContext;
        httpContext
            .RequestServices.GetRequiredService<ConfigurationProblems>()
            .Report(
                exception.ToProblem(field.FieldName, field.Source),
                httpContext.GetRouteValue("controller") as string
            );
    }
}
