namespace StellarAdmin.EntityFrameworkCore;

// A create or edit form's events, and where its model holds the entity
internal sealed class EfCoreFormOptions<TEvents>
    where TEvents : class, new()
{
    public EfCoreFormEntity? Entity { get; set; }

    public EfCoreEventsRegistration<TEvents> Events { get; } = new();

    public TEvents? GetEvents(IServiceProvider services) => Events.GetEvents(services);
}
