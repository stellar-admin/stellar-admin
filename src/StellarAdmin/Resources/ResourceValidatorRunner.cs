using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.Resources;

internal static class ResourceValidatorRunner
{
    public static async Task<IReadOnlyList<ResourceValidationError>> ValidateAsync<
        TResource,
        TModel
    >(
        IServiceProvider services,
        object? resource,
        TModel model,
        ResourceValidationOperation operation,
        IReadOnlyList<Type> resourceValidatorTypes,
        IReadOnlyList<Type> formValidatorTypes,
        string? resourcePropertyName,
        CancellationToken cancellationToken
    )
    {
        if (typeof(TModel) == typeof(TResource))
        {
            var target = resource is TResource typed ? typed : (TResource)(object)model!;
            var explicitTypes =
                formValidatorTypes.Count == 0 ? resourceValidatorTypes
                : resourceValidatorTypes.Count == 0 ? formValidatorTypes
                : [.. resourceValidatorTypes, .. formValidatorTypes];

            return await RunValidatorsAsync(
                services,
                target,
                operation,
                explicitTypes,
                cancellationToken
            );
        }

        var errors = new List<ResourceValidationError>();
        var modelErrors = await RunValidatorsAsync(
            services,
            model,
            operation,
            formValidatorTypes,
            cancellationToken
        );
        errors.AddRange(modelErrors);

        if (resourcePropertyName is not null && resource is TResource typedResource)
        {
            var resourceErrors = await RunValidatorsAsync(
                services,
                typedResource,
                operation,
                resourceValidatorTypes,
                cancellationToken
            );
            foreach (var error in resourceErrors)
            {
                errors.Add(
                    error.FieldName is { } fieldName
                        ? new($"{resourcePropertyName}.{fieldName}", error.Message)
                        : error
                );
            }
        }

        return errors;
    }

    private static async Task<IReadOnlyList<ResourceValidationError>> RunValidatorsAsync<T>(
        IServiceProvider services,
        T target,
        ResourceValidationOperation operation,
        IReadOnlyList<Type> explicitValidatorTypes,
        CancellationToken cancellationToken
    )
    {
        var validators = CollectValidators<T>(services, explicitValidatorTypes);
        if (validators.Count == 0)
        {
            return [];
        }

        var context = new ResourceValidationContext<T>(target, operation, services);
        foreach (var validator in validators)
        {
            await validator.ValidateAsync(context, cancellationToken);
        }

        return context.Errors;
    }

    private static List<IResourceValidator<T>> CollectValidators<T>(
        IServiceProvider services,
        IReadOnlyList<Type> explicitValidatorTypes
    )
    {
        var seen = new HashSet<Type>();
        var result = new List<IResourceValidator<T>>();

        foreach (var validator in services.GetServices<IResourceValidator<T>>())
        {
            if (seen.Add(validator.GetType()))
            {
                result.Add(validator);
            }
        }

        foreach (var validatorType in explicitValidatorTypes)
        {
            if (!seen.Add(validatorType))
            {
                continue;
            }

            result.Add((IResourceValidator<T>)services.GetRequiredService(validatorType));
        }

        return result;
    }
}
