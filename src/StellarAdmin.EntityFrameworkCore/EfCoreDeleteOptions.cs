using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreDeleteOptions<TEntity>
    where TEntity : class
{
    public EfCoreDeleteEvents<TEntity> Events { get; set; } = new();

    public Type? EventsType { get; set; }

    public bool HasEvents { get; set; }

    public EfCoreDeleteEvents<TEntity>? GetEvents(IServiceProvider services) =>
        !HasEvents ? null
        : EventsType is { } type ? (EfCoreDeleteEvents<TEntity>)services.GetRequiredService(type)
        : Events;
}
