using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using StellarAdmin.Resources;

namespace StellarAdmin.Mcp;

internal static class McpAdapterHelpers
{
    internal static async Task<bool> AuthorizeMetadataAsync(
        IAuthorizationPolicyProvider policyProvider,
        IReadOnlyList<object> metadata,
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService
    )
    {
        if (authorizationService is null)
        {
            return true;
        }

        var authorizeData = metadata.OfType<IAuthorizeData>().ToArray();
        if (authorizeData.Length == 0)
        {
            return true;
        }

        var policy = await AuthorizationPolicy.CombineAsync(policyProvider, authorizeData);
        if (policy is null)
        {
            return true;
        }

        var result = await authorizationService.AuthorizeAsync(user, resource: null, policy);
        return result.Succeeded;
    }

    internal static Task<bool> AuthorizeResourceAsync<TResource>(
        ResourceRegistry resourceRegistry,
        IServiceProvider services,
        IAuthorizationPolicyProvider policyProvider,
        IReadOnlyList<object> mcpAuthMetadata,
        ClaimsPrincipal user,
        IAuthorizationService authorizationService
    )
        where TResource : class
    {
        var metadata = new List<object>();
        metadata.AddRange(resourceRegistry.GetAuthorizationMetadata<TResource>(services));
        metadata.AddRange(mcpAuthMetadata);

        return AuthorizeMetadataAsync(policyProvider, metadata, user, authorizationService);
    }

    internal static Task<bool> AuthorizeOperationAsync(
        bool readOnly,
        IReadOnlyList<object>? operationAuthMetadata,
        IAuthorizationPolicyProvider policyProvider,
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService
    )
    {
        if (readOnly || operationAuthMetadata is null)
        {
            return Task.FromResult(false);
        }

        return AuthorizeMetadataAsync(
            policyProvider,
            operationAuthMetadata,
            user,
            authorizationService
        );
    }

    internal static async Task<McpCapabilities> GetCapabilitiesAsync(
        bool readOnly,
        IReadOnlyList<object>? createAuthMetadata,
        IReadOnlyList<object>? editAuthMetadata,
        IReadOnlyList<object>? deleteAuthMetadata,
        IAuthorizationPolicyProvider policyProvider,
        ClaimsPrincipal user,
        IAuthorizationService? authorizationService
    )
    {
        if (readOnly)
        {
            return new(Read: true, Create: false, Update: false, Delete: false);
        }

        var canCreate =
            createAuthMetadata is not null
            && await AuthorizeMetadataAsync(
                policyProvider,
                createAuthMetadata,
                user,
                authorizationService
            );

        var canUpdate =
            editAuthMetadata is not null
            && await AuthorizeMetadataAsync(
                policyProvider,
                editAuthMetadata,
                user,
                authorizationService
            );

        var canDelete =
            deleteAuthMetadata is not null
            && await AuthorizeMetadataAsync(
                policyProvider,
                deleteAuthMetadata,
                user,
                authorizationService
            );

        return new(Read: true, Create: canCreate, Update: canUpdate, Delete: canDelete);
    }

    internal static McpChangeRequest CreatePendingChangeRequest(
        string slug,
        string singularLabel,
        McpMutationOperation operation,
        string? recordKey,
        string? recordTitle,
        string summary,
        string? reason,
        ClaimsPrincipal user,
        string? clientName,
        string? payloadJson,
        IReadOnlyList<McpFieldDiff> diffs,
        IReadOnlyDictionary<string, string?> originalSnapshot,
        TimeSpan? operationExpiration,
        TimeSpan defaultExpiration
    )
    {
        var now = DateTimeOffset.UtcNow;
        var expiration = operationExpiration ?? defaultExpiration;
        var id = $"cr_{Guid.NewGuid():N}"[..15];
        var requestedBy =
            user.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(user.Identity.Name)
                ? user.Identity.Name
                : "MCP Agent";

        return new()
        {
            Id = id,
            Resource = slug,
            ResourceSingularLabel = singularLabel,
            Operation = operation,
            RecordKey = recordKey,
            RecordTitle = recordTitle,
            Summary = summary,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            RequestedBy = requestedBy,
            ClientName = string.IsNullOrWhiteSpace(clientName) ? null : clientName.Trim(),
            PayloadJson = payloadJson,
            FieldDiffs = diffs,
            OriginalFieldSnapshot = originalSnapshot,
            Status = McpApprovalStatus.Pending,
            CreatedAt = now,
            ExpiresAt = now + expiration,
        };
    }

    internal static McpToolOutcome<McpMutationResult> BuildPendingOutcome(
        string slug,
        McpChangeRequest changeRequest,
        string? reviewBaseUrl
    )
    {
        var reviewUrl = string.IsNullOrWhiteSpace(reviewBaseUrl)
            ? null
            : $"{reviewBaseUrl.TrimEnd('/')}/{changeRequest.Id}";

        return McpToolOutcome<McpMutationResult>.Ok(
            new(
                slug,
                "pending_approval",
                Key: changeRequest.RecordKey,
                Title: changeRequest.RecordTitle,
                Record: null,
                ChangeRequestId: changeRequest.Id,
                ReviewUrl: reviewUrl,
                Summary: changeRequest.Summary,
                ExpiresAt: changeRequest.ExpiresAt
            )
        );
    }

    internal static McpError BuildValidationError(IReadOnlyList<ResourceValidationError> errors) =>
        BuildValidationError(
            errors
                .Select(e => new McpValidationError(
                    string.IsNullOrWhiteSpace(e.FieldName)
                        ? null
                        : ResourceMcpValueConverter.ToCamelPath(e.FieldName),
                    e.Message
                ))
                .ToArray()
        );

    internal static McpError BuildValidationError(IReadOnlyList<McpValidationError> errors) =>
        new(
            "validation_failed",
            "One or more validation errors occurred.",
            "Fix the invalid field values reported in 'validationErrors' and retry.",
            errors
        );

    internal static JsonNode? SerializeScalar(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is Enum e)
        {
            return JsonValue.Create(e.ToString());
        }

        return JsonSerializer.SerializeToNode(value);
    }
}
