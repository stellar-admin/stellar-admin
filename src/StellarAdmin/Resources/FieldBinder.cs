using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace StellarAdmin.Resources;

// Reads and binds a form field whose value isn't its property's, such as the keys of the entities in a collection. A
// field with a binder is never bound by MVC, so its property needs no setter. Options are cached, so a binder is shared
// by every request and gets services from the context.
internal abstract class FieldBinder
{
    // The CLR type the field's editor edits, or null when the property's own type is used
    public virtual Type? ValueType => null;

    // Whether the binder writes back to the property through its setter
    public virtual bool RequiresSetter => false;

    // Whether EditorCheck should check choice and lookup item values against ValueType
    public virtual bool ValidatesItemValueType => false;

    // Whether the binder populates ModelState itself via MVC model binding
    public virtual bool BindsModelState => false;

    // The value the field's editor shows. Return a value of the type the editor edits even when it's empty, since
    // editors convert their values to its type.
    public abstract object? GetValue(FieldBindingContext context);

    // Applies the posted values to the model, reporting a value that can't be applied with AddError
    public abstract Task BindAsync(
        FieldBindingContext context,
        CancellationToken cancellationToken
    );

    internal static bool HasModelStateErrors(ModelStateDictionary modelState, string key)
    {
        if (modelState.GetFieldValidationState(key) == ModelValidationState.Invalid)
        {
            return true;
        }

        var indexedPrefix = key + "[";
        var nestedPrefix = key + ".";
        foreach (var (entryKey, entry) in modelState)
        {
            if (
                entry.Errors.Count > 0
                && (
                    entryKey.StartsWith(indexedPrefix, StringComparison.OrdinalIgnoreCase)
                    || entryKey.StartsWith(nestedPrefix, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                return true;
            }
        }

        return false;
    }

    internal static void MarkFieldValid(ModelStateDictionary modelState, string key)
    {
        modelState.MarkFieldValid(key);

        var indexedPrefix = key + "[";
        var nestedPrefix = key + ".";
        foreach (var (entryKey, entry) in modelState)
        {
            if (
                entry.ValidationState == ModelValidationState.Unvalidated
                && (
                    entryKey.StartsWith(indexedPrefix, StringComparison.OrdinalIgnoreCase)
                    || entryKey.StartsWith(nestedPrefix, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                entry.ValidationState = ModelValidationState.Valid;
            }
        }
    }
}
