using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources;

internal sealed class FieldBindingContext
{
    private readonly List<string> _errors = [];

    public ActionContext? ActionContext { get; }

    public FormFieldOptions Field { get; }

    public IModelMetadataProvider? MetadataProvider { get; }

    public object Model { get; }

    public string? ModelName { get; }

    public IServiceProvider Services { get; }

    public IValueProvider? ValueProvider { get; }

    // No values when the field's value is read
    public StringValues Values { get; }

    public IReadOnlyList<string> Errors => _errors;

    public FieldBindingContext(
        FormFieldOptions field,
        object model,
        StringValues values,
        IServiceProvider services,
        ActionContext? actionContext = null,
        IValueProvider? valueProvider = null,
        IModelMetadataProvider? metadataProvider = null,
        string? modelName = null
    )
    {
        Field = field;
        Model = model;
        Values = values;
        Services = services;
        ActionContext = actionContext;
        ValueProvider = valueProvider;
        MetadataProvider = metadataProvider;
        ModelName = modelName;
    }

    // The form shows the message under the field
    public void AddError(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _errors.Add(message);
    }
}
