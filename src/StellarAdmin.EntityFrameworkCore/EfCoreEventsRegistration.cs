using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.EntityFrameworkCore;

internal sealed class EfCoreEventsRegistration<TEvents>
    where TEvents : class, new()
{
    private TEvents _events = new();
    private Type? _eventsType;
    private bool _hasEvents;

    internal void Configure(Action<TEvents> configure)
    {
        _eventsType = null;
        _hasEvents = true;
        configure(_events);
    }

    internal TEvents? GetEvents(IServiceProvider services) =>
        !_hasEvents ? null
        : _eventsType is { } type ? (TEvents)services.GetRequiredService(type)
        : _events;

    internal void Reset()
    {
        _events = new();
        _eventsType = null;
        _hasEvents = false;
    }

    internal void UseType<TImplementation>()
        where TImplementation : TEvents
    {
        _eventsType = typeof(TImplementation);
        _hasEvents = true;
    }
}
