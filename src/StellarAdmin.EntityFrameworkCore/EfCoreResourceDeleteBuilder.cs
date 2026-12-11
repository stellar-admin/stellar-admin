using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Resources.Builders;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Configures record deletion for a resource that EF Core saves.
/// </summary>
/// <typeparam name="TEntity">The type of the entity.</typeparam>
public sealed class EfCoreResourceDeleteBuilder<TEntity> : ResourceDeleteBuilder<TEntity>
    where TEntity : class
{
    private readonly IServiceCollection _services;

    internal EfCoreResourceDeleteBuilder(
        IServiceCollection services,
        ResourceDeleteBuilder<TEntity> builder
    )
        : base(builder)
    {
        _services = services;
        services.Configure<EfCoreDeleteOptions<TEntity>>(options =>
        {
            options.Events = new();
            options.EventsType = null;
            options.HasEvents = false;
        });
    }

    /// <summary>
    ///     Configures the events that run when a record is deleted.
    /// </summary>
    /// <param name="configure">A delegate that sets the events' delegates.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     An events class set with <see cref="UseEvents{TEvents}" /> replaces these delegates.
    /// </remarks>
    public EfCoreResourceDeleteBuilder<TEntity> Events(
        Action<EfCoreDeleteEvents<TEntity>> configure
    )
    {
        ArgumentNullException.ThrowIfNull(configure);

        _services.Configure<EfCoreDeleteOptions<TEntity>>(options =>
        {
            options.HasEvents = true;
            configure(options.Events);
        });

        return this;
    }

    /// <summary>
    ///     Runs the delete events from a class that the request's services create.
    /// </summary>
    /// <typeparam name="TEvents">The type of the events class.</typeparam>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <remarks>
    ///     Registers <typeparamref name="TEvents" /> as a scoped service if it isn't registered
    ///     already, so its constructor can take services.
    /// </remarks>
    public EfCoreResourceDeleteBuilder<TEntity> UseEvents<TEvents>()
        where TEvents : EfCoreDeleteEvents<TEntity>
    {
        _services.TryAddScoped<TEvents>();
        _services.Configure<EfCoreDeleteOptions<TEntity>>(options =>
        {
            options.EventsType = typeof(TEvents);
            options.HasEvents = true;
        });

        return this;
    }
}
