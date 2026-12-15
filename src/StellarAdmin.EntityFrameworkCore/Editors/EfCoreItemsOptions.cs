using System.Linq.Expressions;

namespace StellarAdmin.EntityFrameworkCore;

// The settings that lookup items and choices loading from an entity set share. The builders set them without knowing
// the value's type, which the typed options take from the value expression
internal abstract class EfCoreItemsOptions<TEntity, TItems>
    where TEntity : class
{
    // The context UseDbContext pins, or a referenced resource's; otherwise, the one that maps the entity is found
    internal Type? ContextType { get; set; }

    internal Expression<Func<TEntity, string?>>? DescriptionExpression { get; set; }

    internal List<Func<object?, Expression<Func<TEntity, bool>>>> FormFilters { get; } = [];

    internal EfCoreItemMedia<TEntity>? Media { get; set; }

    internal Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? OrderQuery { get; set; }

    internal Expression<Func<TEntity, string>> TitleExpression { get; }

    private protected EfCoreItemsOptions(Expression<Func<TEntity, string>> titleExpression)
    {
        TitleExpression = titleExpression;
    }

    internal abstract TItems CreateItems();

    internal void OrderBy<TSort>(Expression<Func<TEntity, TSort>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        OrderQuery = query => query.OrderBy(selector);
    }

    internal void OrderByDescending<TSort>(Expression<Func<TEntity, TSort>> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);
        OrderQuery = query => query.OrderByDescending(selector);
    }

    internal void UseAvatar(Expression<Func<TEntity, string?>> imageUrl)
    {
        ArgumentNullException.ThrowIfNull(imageUrl);
        Media = EfCoreItemMedia<TEntity>.Avatar(imageUrl);
    }

    internal void UseCode(Expression<Func<TEntity, string?>> code)
    {
        ArgumentNullException.ThrowIfNull(code);
        Media = EfCoreItemMedia<TEntity>.Code(code);
    }

    internal void UseDescription(Expression<Func<TEntity, string?>> description)
    {
        ArgumentNullException.ThrowIfNull(description);
        DescriptionExpression = description;
    }

    internal void UseIcon(Expression<Func<TEntity, string?>> iconName)
    {
        ArgumentNullException.ThrowIfNull(iconName);
        Media = EfCoreItemMedia<TEntity>.Icon(iconName);
    }

    internal void UseImage(Expression<Func<TEntity, string?>> imageUrl)
    {
        ArgumentNullException.ThrowIfNull(imageUrl);
        Media = EfCoreItemMedia<TEntity>.Image(imageUrl);
    }

    internal void Where(Expression<Func<TEntity, bool>> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        FormFilters.Add(_ => predicate);
    }

    internal void Where<TModel>(Expression<Func<TEntity, TModel, bool>> filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        FormFilters.Add(EfCoreFormFilter.Create(filter));
    }

    // Creates the typed options of a definition, such as EfCoreLookupItemsOptions<,>, for the type the value
    // expression boxes
    private protected static TOptions CreateTyped<TOptions>(
        Type definition,
        Expression<Func<TEntity, object?>> value,
        Expression<Func<TEntity, string>> title
    )
        where TOptions : EfCoreItemsOptions<TEntity, TItems>
    {
        var typedValue = EfCoreItemValue.Unbox(value);

        return (TOptions)
            Activator.CreateInstance(
                definition.MakeGenericType(typeof(TEntity), typedValue.ReturnType),
                typedValue,
                title
            )!;
    }
}
