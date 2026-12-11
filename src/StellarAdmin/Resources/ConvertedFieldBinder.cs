using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Areas.StellarAdmin;

namespace StellarAdmin.Resources;

internal sealed class ConvertedFieldBinder<TValue, TConverted>(
    Func<TValue, TConverted> convert,
    Func<TConverted, TValue> convertBack
) : FieldBinder
{
    public override bool BindsModelState => true;

    public override bool RequiresSetter => true;

    public override bool ValidatesItemValueType => true;

    public override Type ValueType => typeof(TConverted);

    public override object? GetValue(FieldBindingContext context)
    {
        var raw = ResourcePropertyPath.GetValue(context.Model, context.Field.PropertyPath);
        var typed = raw is null ? default! : (TValue)raw;

        return convert(typed);
    }

    public override async Task BindAsync(
        FieldBindingContext context,
        CancellationToken cancellationToken
    )
    {
        if (
            context.ActionContext is not { } actionContext
            || context.ValueProvider is not { } valueProvider
            || context.MetadataProvider is not { } metadataProvider
        )
        {
            throw new InvalidOperationException(
                "Converted field binding requires an action context, value provider, and metadata provider."
            );
        }

        var modelName = context.ModelName ?? context.Field.FieldName;
        var metadata = ConvertedFieldMetadata.ForField(
            context.Field,
            metadataProvider,
            context.Services
        );
        var binderFactory = context.Services.GetRequiredService<IModelBinderFactory>();
        var binder = binderFactory.CreateBinder(
            new ModelBinderFactoryContext
            {
                Metadata = metadata,
                BindingInfo = new BindingInfo
                {
                    BinderModelName = metadata.BinderModelName,
                    BinderType = metadata.BinderType,
                    BindingSource = metadata.BindingSource,
                },
                CacheToken = context.Field,
            }
        );

        var bindingContext = DefaultModelBindingContext.CreateBindingContext(
            actionContext,
            valueProvider,
            metadata,
            bindingInfo: null,
            modelName
        );
        await binder.BindModelAsync(bindingContext);

        if (!bindingContext.Result.IsModelSet)
        {
            return;
        }

        var bound = bindingContext.Result.Model;
        var hasBindingErrors = HasModelStateErrors(actionContext.ModelState, modelName);
        if (hasBindingErrors && (bound is null || !metadata.IsComplexType))
        {
            return;
        }

        var converted = bound is null ? default! : (TConverted)bound;

        TValue propertyValue;
        try
        {
            propertyValue = convertBack(converted);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            if (!hasBindingErrors)
            {
                context.AddError(exception.Message);
            }

            return;
        }

        ResourcePropertyPath.SetValue(context.Model, context.Field.PropertyPath, propertyValue);

        if (bound is not null && metadata.IsComplexType)
        {
            context
                .Services.GetService<IObjectModelValidator>()
                ?.Validate(actionContext, validationState: null, prefix: modelName, model: bound);
        }
    }
}
