using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StellarAdmin.Diagnostics;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.Resources.Builders;

/// <summary>
///     Configures the custom actions registered on a resource.
/// </summary>
/// <typeparam name="TResource">The type of the resource.</typeparam>
public sealed class ResourceActionsBuilder<TResource>
{
    private readonly IServiceCollection _services;

    internal ResourceActionsBuilder(IServiceCollection services) => _services = services;

    /// <summary>
    ///     Adds a resource-level action.
    /// </summary>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <returns>A builder that configures the action.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public ResourceActionBuilder AddAction<THandler>(string name)
        where THandler : class, IResourceActionHandler
    {
        ArgumentNullException.ThrowIfNull(name);

        _services.TryAddScoped<THandler>();
        var source = ConfigurationSource.Capture();
        var builder = new ResourceActionBuilder(
            name,
            (services, context, cancellationToken) =>
                services.GetRequiredService<THandler>().ExecuteAsync(context, cancellationToken),
            source
        );
        _services.Configure<ResourceOptions<TResource>>(options =>
            options.MutableActions.Add(builder.Build())
        );

        return builder;
    }

    /// <summary>
    ///     Adds and configures a resource-level action.
    /// </summary>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <param name="configure">A delegate that configures the action.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> or <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public ResourceActionsBuilder<TResource> AddAction<THandler>(
        string name,
        Action<ResourceActionBuilder> configure
    )
        where THandler : class, IResourceActionHandler
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(AddAction<THandler>(name));

        return this;
    }

    /// <summary>
    ///     Adds a resource-level action that collects form input.
    /// </summary>
    /// <typeparam name="TInput">The type of the action's input model.</typeparam>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <returns>A builder that configures the action.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public ResourceActionBuilder<TInput> AddAction<TInput, THandler>(string name)
        where THandler : class, IResourceActionHandler<TInput>
    {
        ArgumentNullException.ThrowIfNull(name);

        _services.TryAddScoped<THandler>();
        var source = ConfigurationSource.Capture();
        Func<
            IServiceProvider,
            object,
            ResourceActionContext,
            CancellationToken,
            Task
        >? initializer = typeof(IResourceActionFormInitializer<TInput>).IsAssignableFrom(
            typeof(THandler)
        )
            ? (services, model, context, cancellationToken) =>
                (
                    (IResourceActionFormInitializer<TInput>)services.GetRequiredService<THandler>()
                ).InitializeAsync(
                    new ResourceActionContext<TInput>
                    {
                        Input = (TInput)model,
                        User = context.User,
                        Services = context.Services,
                    },
                    cancellationToken
                )
            : null;
        var builder = new ResourceActionBuilder<TInput>(
            _services,
            name,
            (services, model, context, cancellationToken) =>
                services
                    .GetRequiredService<THandler>()
                    .ExecuteAsync(
                        new ResourceActionContext<TInput>
                        {
                            Input = (TInput)model,
                            User = context.User,
                            Services = context.Services,
                        },
                        cancellationToken
                    ),
            initializer,
            source
        );
        _services.Configure<ResourceOptions<TResource>>(options =>
            options.MutableActions.Add(builder.Build())
        );

        return builder;
    }

    /// <summary>
    ///     Adds and configures a resource-level action that collects form input.
    /// </summary>
    /// <typeparam name="TInput">The type of the action's input model.</typeparam>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <param name="configure">A delegate that configures the action.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> or <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public ResourceActionsBuilder<TResource> AddAction<TInput, THandler>(
        string name,
        Action<ResourceActionBuilder<TInput>> configure
    )
        where THandler : class, IResourceActionHandler<TInput>
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(AddAction<TInput, THandler>(name));

        return this;
    }

    /// <summary>
    ///     Adds an action that operates on a single record.
    /// </summary>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <returns>A builder that configures the action.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public RecordActionBuilder<TResource> AddRecordAction<THandler>(string name)
        where THandler : class, IRecordActionHandler<TResource>
    {
        ArgumentNullException.ThrowIfNull(name);

        _services.TryAddScoped<THandler>();
        var source = ConfigurationSource.Capture();
        var builder = new RecordActionBuilder<TResource>(
            name,
            (services, context, cancellationToken) =>
                services.GetRequiredService<THandler>().ExecuteAsync(context, cancellationToken),
            source
        );
        _services.Configure<ResourceOptions<TResource>>(options =>
            options.MutableActions.Add(builder.Build())
        );

        return builder;
    }

    /// <summary>
    ///     Adds and configures an action that operates on a single record.
    /// </summary>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <param name="configure">A delegate that configures the action.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> or <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public ResourceActionsBuilder<TResource> AddRecordAction<THandler>(
        string name,
        Action<RecordActionBuilder<TResource>> configure
    )
        where THandler : class, IRecordActionHandler<TResource>
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(AddRecordAction<THandler>(name));

        return this;
    }

    /// <summary>
    ///     Adds an action that operates on a single record and collects form input.
    /// </summary>
    /// <typeparam name="TInput">The type of the action's input model.</typeparam>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <returns>A builder that configures the action.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public RecordActionBuilder<TResource, TInput> AddRecordAction<TInput, THandler>(string name)
        where THandler : class, IRecordActionHandler<TResource, TInput>
    {
        ArgumentNullException.ThrowIfNull(name);

        _services.TryAddScoped<THandler>();
        var source = ConfigurationSource.Capture();
        Func<IServiceProvider, object, RecordActionContext, CancellationToken, Task>? initializer =
            typeof(IRecordActionFormInitializer<TResource, TInput>).IsAssignableFrom(
                typeof(THandler)
            )
                ? (services, model, context, cancellationToken) =>
                    (
                        (IRecordActionFormInitializer<TResource, TInput>)
                            services.GetRequiredService<THandler>()
                    ).InitializeAsync(
                        new RecordActionContext<TInput>
                        {
                            Key = context.Key,
                            Input = (TInput)model,
                            User = context.User,
                            Services = context.Services,
                        },
                        cancellationToken
                    )
                : null;
        var builder = new RecordActionBuilder<TResource, TInput>(
            _services,
            name,
            (services, model, context, cancellationToken) =>
                services
                    .GetRequiredService<THandler>()
                    .ExecuteAsync(
                        new RecordActionContext<TInput>
                        {
                            Key = context.Key,
                            Input = (TInput)model,
                            User = context.User,
                            Services = context.Services,
                        },
                        cancellationToken
                    ),
            initializer,
            source
        );
        _services.Configure<ResourceOptions<TResource>>(options =>
            options.MutableActions.Add(builder.Build())
        );

        return builder;
    }

    /// <summary>
    ///     Adds and configures an action that operates on a single record and collects form input.
    /// </summary>
    /// <typeparam name="TInput">The type of the action's input model.</typeparam>
    /// <typeparam name="THandler">The type of the handler that executes the action.</typeparam>
    /// <param name="name">The URL-safe name that identifies the action within the resource.</param>
    /// <param name="configure">A delegate that configures the action.</param>
    /// <returns>The builder, so that calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="name" /> or <paramref name="configure" /> is <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Registers <typeparamref name="THandler" /> as a scoped service if it isn't registered
    ///     already.
    /// </remarks>
    public ResourceActionsBuilder<TResource> AddRecordAction<TInput, THandler>(
        string name,
        Action<RecordActionBuilder<TResource, TInput>> configure
    )
        where THandler : class, IRecordActionHandler<TResource, TInput>
    {
        ArgumentNullException.ThrowIfNull(configure);

        configure(AddRecordAction<TInput, THandler>(name));

        return this;
    }
}
