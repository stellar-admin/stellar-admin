using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.Areas.StellarAdmin;

// Caches ActivatorUtilities factories for field editor and display handlers keyed by handler and option types.
internal static class FieldHandlerActivator
{
    private static readonly ConcurrentDictionary<
        (Type HandlerType, Type ArgumentType),
        ObjectFactory
    > Factories = new();

    public static THandler Create<THandler>(
        IServiceProvider services,
        Type handlerType,
        object argument
    )
    {
        var factory = Factories.GetOrAdd(
            (handlerType, argument.GetType()),
            static key => ActivatorUtilities.CreateFactory(key.HandlerType, [key.ArgumentType])
        );

        return (THandler)factory(services, [argument]);
    }
}
