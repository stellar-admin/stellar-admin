using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using StellarAdmin.Resources.Builders;
using StellarAdmin.Resources.Options;

namespace StellarAdmin.EntityFrameworkCore;

/// <summary>
///     Provides extension methods that add resources that EF Core loads and saves.
/// </summary>
public static class StellarAdminBuilderExtensions
{
    extension(StellarAdminBuilder builder)
    {
        /// <summary>
        ///     Adds a resource that EF Core loads and saves.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <returns>A builder that configures the resource.</returns>
        /// <exception cref="ArgumentNullException">
        ///     <paramref name="builder" /> is <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     The URL slug of the resource is the kebab-case plural of the entity type's name, such as
        ///     <c>order-items</c> for <c>OrderItem</c>. <typeparamref name="TEntity" /> must be mapped
        ///     by one registered database context, or by the one <c>UseDbContext</c> picks, with a
        ///     single public primary key property of type <see cref="int" />, <see cref="long" />,
        ///     <see cref="Guid" /> or <see cref="string" />.
        ///     Fields of a form that binds the entity must be settable properties that aren't keys,
        ///     concurrency tokens or generated values, or many-to-many navigations without a join
        ///     entity type, which bind as the keys of the related entities. Otherwise, the resource is unavailable or the field is left out, and the problem is logged.
        /// </remarks>
        public EfCoreResourceBuilder<TEntity> AddEfCoreResource<TEntity>()
            where TEntity : class
        {
            ArgumentNullException.ThrowIfNull(builder);

            return ConfigureEfCoreResource<TEntity>(builder, builder.AddResource<TEntity>());
        }

        /// <summary>
        ///     Adds a resource that EF Core loads and saves under a URL slug.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <param name="slug">
        ///     The URL segment of the resource. It uses lowercase letters and digits, optionally
        ///     separated by single hyphens.
        /// </param>
        /// <returns>A builder that configures the resource.</returns>
        /// <exception cref="ArgumentNullException">
        ///     <paramref name="builder" /> or <paramref name="slug" /> is <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     <typeparamref name="TEntity" /> must be mapped by one registered database context, or
        ///     by the one <c>UseDbContext</c> picks, with a single public primary key property of type
        ///     <see cref="int" />, <see cref="long" />, <see cref="Guid" /> or <see cref="string" />. Fields of a form that binds the entity
        ///     must be settable properties that aren't keys, concurrency tokens or generated values,
        ///     or many-to-many navigations without a join entity type, which bind as the keys of the
        ///     related entities. Otherwise, the resource is unavailable or the field is left out, and the problem is logged. A slug that isn't valid, or that another resource
        ///     uses, also makes the resource unavailable.
        /// </remarks>
        public EfCoreResourceBuilder<TEntity> AddEfCoreResource<TEntity>(string slug)
            where TEntity : class
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(slug);

            return ConfigureEfCoreResource<TEntity>(builder, builder.AddResource<TEntity>(slug));
        }

        /// <summary>
        ///     Adds and configures a resource that EF Core loads and saves.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <param name="configure">A delegate that configures the resource.</param>
        /// <returns>The builder, so that calls can be chained.</returns>
        /// <exception cref="ArgumentNullException">
        ///     <paramref name="builder" /> or <paramref name="configure" /> is
        ///     <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     The URL slug of the resource is the kebab-case plural of the entity type's name, such as
        ///     <c>order-items</c> for <c>OrderItem</c>. <typeparamref name="TEntity" /> must be mapped
        ///     by one registered database context, or by the one <c>UseDbContext</c> picks, with a
        ///     single public primary key property of type <see cref="int" />, <see cref="long" />,
        ///     <see cref="Guid" /> or <see cref="string" />.
        ///     Fields of a form that binds the entity must be settable properties that aren't keys,
        ///     concurrency tokens or generated values, or many-to-many navigations without a join
        ///     entity type, which bind as the keys of the related entities. Otherwise, the resource is unavailable or the field is left out, and the problem is logged.
        /// </remarks>
        public StellarAdminBuilder AddEfCoreResource<TEntity>(
            Action<EfCoreResourceBuilder<TEntity>> configure
        )
            where TEntity : class
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(configure);
            configure(builder.AddEfCoreResource<TEntity>());

            return builder;
        }

        /// <summary>
        ///     Adds and configures a resource that EF Core loads and saves under a URL slug.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <param name="slug">
        ///     The URL segment of the resource. It uses lowercase letters and digits, optionally
        ///     separated by single hyphens.
        /// </param>
        /// <param name="configure">A delegate that configures the resource.</param>
        /// <returns>The builder, so that calls can be chained.</returns>
        /// <exception cref="ArgumentNullException">
        ///     <paramref name="builder" />, <paramref name="slug" /> or <paramref name="configure" />
        ///     is <see langword="null" />.
        /// </exception>
        /// <remarks>
        ///     <typeparamref name="TEntity" /> must be mapped by one registered database context, or
        ///     by the one <c>UseDbContext</c> picks, with a single public primary key property of type
        ///     <see cref="int" />, <see cref="long" />, <see cref="Guid" /> or <see cref="string" />. Fields of a form that binds the entity
        ///     must be settable properties that aren't keys, concurrency tokens or generated values,
        ///     or many-to-many navigations without a join entity type, which bind as the keys of the
        ///     related entities. Otherwise, the resource is unavailable or the field is left out, and the problem is logged. A slug that isn't valid, or that another resource
        ///     uses, also makes the resource unavailable.
        /// </remarks>
        public StellarAdminBuilder AddEfCoreResource<TEntity>(
            string slug,
            Action<EfCoreResourceBuilder<TEntity>> configure
        )
            where TEntity : class
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentNullException.ThrowIfNull(slug);
            ArgumentNullException.ThrowIfNull(configure);
            configure(builder.AddEfCoreResource<TEntity>(slug));

            return builder;
        }
    }

    private static EfCoreResourceBuilder<TEntity> ConfigureEfCoreResource<TEntity>(
        StellarAdminBuilder builder,
        ResourceBuilder<TEntity> resource
    )
        where TEntity : class
    {
        resource.UseDataSource<EfCoreResourceDataSource<TEntity>>();
        builder.Services.TryAddSingleton<EfCoreContexts>();
        builder.Services.TryAddSingleton<EfCoreResourceTitles>();
        builder.Services.AddSingleton(
            new EfCoreResourceTitle(
                typeof(TEntity),
                services =>
                    services.GetRequiredService<IOptions<ResourceOptions<TEntity>>>().Value.Title
            )
        );
        builder.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<
                IPostConfigureOptions<ResourceOptions<TEntity>>,
                EfCoreResourcePostConfigure<TEntity>
            >()
        );

        return new(builder.Services);
    }
}
