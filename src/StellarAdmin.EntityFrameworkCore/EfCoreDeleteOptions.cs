namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreDeleteOptions<TEntity>
    where TEntity : class
{
    public EfCoreEventsRegistration<EfCoreDeleteEvents<TEntity>> Events { get; } = new();

    public EfCoreDeleteEvents<TEntity>? GetEvents(IServiceProvider services) =>
        Events.GetEvents(services);
}
