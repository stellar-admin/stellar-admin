namespace StellarAdmin.Resources;

internal interface IResourceSurfaceFinder<TResource>
{
    Task<TResource?> FindForViewAsync(string id, CancellationToken cancellationToken = default);

    Task<TResource?> FindForEditAsync(string id, CancellationToken cancellationToken = default);
}
