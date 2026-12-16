using Microsoft.AspNetCore.Http;

namespace StellarAdmin.Mcp;

internal sealed class StellarAdminMcpOptions
{
    internal string ServerName { get; set; } = "StellarAdmin";

    internal string ServerVersion { get; set; } = "1.0.0";

    internal string? Instructions { get; set; }

    internal int DefaultPageSize { get; set; } = 25;

    internal int MaxPageSize { get; set; } = 100;

    internal bool ReadOnly { get; set; }

    internal bool EnableApprovalsUi { get; set; } = true;

    internal string? ApprovalsSidebarGroup { get; set; }

    internal TimeSpan DefaultApprovalExpiration { get; set; } = TimeSpan.FromHours(24);

    internal Func<HttpContext, string?>? ResolveClient { get; set; }
}
