using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using StellarAdmin.Infrastructure.Authorization;

namespace StellarAdmin.Tests.Infrastructure.Authorization;

public class AuthorizationMetadataTests
{
    [Test]
    public async Task AuthorizeAsync_WhenProviderAllowsCaching_CombinesPolicyOnce()
    {
        // Arrange
        var policyProvider = new CountingPolicyProvider(allowsCachingPolicies: true);
        var httpContext = CreateHttpContext(policyProvider);
        var metadata = new List<object>(AuthorizationMetadata.Create(["AdminOnly"]));

        // Act
        var first = await AuthorizationMetadata.AuthorizeAsync(metadata, httpContext);
        var second = await AuthorizationMetadata.AuthorizeAsync(metadata, httpContext);

        // Assert
        await Assert.That(first).IsTrue();
        await Assert.That(second).IsTrue();
        await Assert.That(policyProvider.GetPolicyCalls).IsEqualTo(1);
    }

    [Test]
    public async Task AuthorizeAsync_WhenProviderDisallowsCaching_CombinesPolicyEveryCall()
    {
        // Arrange
        var policyProvider = new CountingPolicyProvider(allowsCachingPolicies: false);
        var httpContext = CreateHttpContext(policyProvider);
        var metadata = new List<object>(AuthorizationMetadata.Create(["AdminOnly"]));

        // Act
        var first = await AuthorizationMetadata.AuthorizeAsync(metadata, httpContext);
        var second = await AuthorizationMetadata.AuthorizeAsync(metadata, httpContext);

        // Assert
        await Assert.That(first).IsTrue();
        await Assert.That(second).IsTrue();
        await Assert.That(policyProvider.GetPolicyCalls).IsEqualTo(2);
    }

    [Test]
    public async Task AuthorizeAsync_WhenMetadataCountChanges_RebuildsCachedPolicy()
    {
        // Arrange
        var policyProvider = new CountingPolicyProvider(allowsCachingPolicies: true);
        var httpContext = CreateHttpContext(policyProvider);
        var metadata = new List<object>(AuthorizationMetadata.Create(["AdminOnly"]));

        await AuthorizationMetadata.AuthorizeAsync(metadata, httpContext);

        // Act
        metadata.AddRange(AuthorizationMetadata.Create(["EditorOnly"]));
        await AuthorizationMetadata.AuthorizeAsync(metadata, httpContext);

        // Assert
        await Assert.That(policyProvider.GetPolicyCalls).IsEqualTo(3);
    }

    private static DefaultHttpContext CreateHttpContext(IAuthorizationPolicyProvider policyProvider)
    {
        var services = new ServiceCollection();
        services.AddSingleton(policyProvider);
        services.AddSingleton<IAuthorizationService, AllowAllAuthorizationService>();

        return new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
    }

    private sealed class CountingPolicyProvider(bool allowsCachingPolicies)
        : IAuthorizationPolicyProvider
    {
        private readonly AuthorizationPolicy _defaultPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        public bool AllowsCachingPolicies { get; } = allowsCachingPolicies;

        public int GetPolicyCalls { get; private set; }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
            Task.FromResult(_defaultPolicy);

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
            Task.FromResult<AuthorizationPolicy?>(null);

        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            GetPolicyCalls++;
            return Task.FromResult<AuthorizationPolicy?>(_defaultPolicy);
        }
    }

    private sealed class AllowAllAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            IEnumerable<IAuthorizationRequirement> requirements
        ) => Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            string policyName
        ) => Task.FromResult(AuthorizationResult.Success());
    }
}
