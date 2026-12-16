using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using StellarAdmin.Resources;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Provides the record that a resource is about to save, and lets an event reject the save or
///     save the record itself.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
/// <remarks>
///     The entity is tracked by <see cref="EfCoreEntityContext{TEntity}.Db" />. Whatever else an
///     event adds or modifies on the context is saved in the same transaction.
/// </remarks>
public sealed class EfCoreSaveContext<TEntity> : EfCoreEntityContext<TEntity>
    where TEntity : class
{
    private readonly List<ResourceValidationError> _errors = [];

    /// <summary>
    ///     Gets the entity's change tracking entry.
    /// </summary>
    /// <value>
    ///     The entry, whose original values are the stored ones when updating a record.
    /// </value>
    public EntityEntry<TEntity> Entry => Db.Entry(Entity);

    internal IReadOnlyList<ResourceValidationError> Errors => _errors;

    internal bool IsHandled { get; private set; }

    internal TEntity? Replacement { get; private set; }

    internal TEntity SavedEntity => Replacement ?? Entity;

    internal EfCoreSaveContext(DbContext db, TEntity entity, IServiceProvider services)
        : base(db, entity, services) { }

    /// <summary>
    ///     Rejects the save with an error for the whole record.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="message" /> is <see langword="null" />, empty or white space.
    /// </exception>
    /// <remarks>
    ///     Nothing is saved, including what the event saved itself.
    /// </remarks>
    public void Fail(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _errors.Add(new(null, message));
    }

    /// <summary>
    ///     Rejects the save with an error on a field identified by its property path.
    /// </summary>
    /// <param name="fieldName">
    ///     The property path of the field on the entity, such as <c>Price</c> or
    ///     <c>Details.Sku</c>, or <see langword="null" /> or white space for an error on the whole
    ///     record.
    /// </param>
    /// <param name="message">The error message.</param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="message" /> is <see langword="null" />, empty or white space.
    /// </exception>
    /// <remarks>
    ///     Nothing is saved, including what the event saved itself. When saving through a wrapped
    ///     form model, the field path is prefixed with the entity property automatically.
    /// </remarks>
    public void Fail(string? fieldName, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        _errors.Add(new(string.IsNullOrWhiteSpace(fieldName) ? null : fieldName.Trim(), message));
    }

    /// <summary>
    ///     Rejects the save with an error on a field.
    /// </summary>
    /// <typeparam name="TValue">The type of the field's value.</typeparam>
    /// <param name="field">An expression that selects the field's property on the entity.</param>
    /// <param name="message">The error message.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="field" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="field" /> isn't a property path of the entity, or
    ///     <paramref name="message" /> is <see langword="null" />, empty or white space.
    /// </exception>
    /// <remarks>
    ///     Nothing is saved, including what the event saved itself. When saving through a wrapped
    ///     form model, the field path is prefixed with the entity property automatically.
    /// </remarks>
    public void Fail<TValue>(Expression<Func<TEntity, TValue>> field, string message)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var path =
            EfCorePropertyPaths.GetPropertyPath(field)
            ?? throw new ArgumentException(
                $"`{field}` isn't a property path of `{typeof(TEntity).Name}`.",
                nameof(field)
            );
        _errors.Add(new(string.Join('.', path.Select(property => property.Name)), message));
    }

    /// <summary>
    ///     Skips saving the record, because the event saved it itself.
    /// </summary>
    /// <remarks>
    ///     The event saves through <see cref="EfCoreEntityContext{TEntity}.Db" />, or a service
    ///     that uses the same context. Its saves are part of the operation's transaction.
    /// </remarks>
    public void Handled() => IsHandled = true;

    /// <summary>
    ///     Replaces the entity that is validated, passed to post-save events and used for the
    ///     operation's returned key.
    /// </summary>
    /// <param name="replacement">The entity that replaces the current record.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="replacement" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Use this in an append-only or versioned update when the event archives
    ///     <see cref="EfCoreEntityContext{TEntity}.Entity" /> and inserts a new row instead.
    ///     <see cref="EfCoreEntityContext{TEntity}.Entity" /> and <see cref="Entry" /> continue to
    ///     refer to the original entity, and the caller controls change tracking on
    ///     <see cref="EfCoreEntityContext{TEntity}.Db" /> (for example, calling
    ///     <c>context.Db.Add(replacement)</c>).
    /// </remarks>
    public void ReplaceWith(TEntity replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);

        Replacement = replacement;
    }
}
