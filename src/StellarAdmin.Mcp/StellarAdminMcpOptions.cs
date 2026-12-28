using Microsoft.AspNetCore.Http;

namespace StellarAdmin.Mcp;

/// <summary>
///     Holds global configuration options for the StellarAdmin MCP server.
/// </summary>
public sealed class StellarAdminMcpOptions
{
    /// <summary>
    ///     Gets the optional sidebar group label for the built-in Approvals page.
    /// </summary>
    public string? ApprovalsSidebarGroup { get; internal set; }

    /// <summary>
    ///     Gets the default expiration duration for staged change requests.
    /// </summary>
    /// <value>
    ///     The default expiration duration. The default is 24 hours.
    /// </value>
    public TimeSpan DefaultApprovalExpiration { get; internal set; } = TimeSpan.FromHours(24);

    /// <summary>
    ///     Gets the default number of records returned by <c>list_records</c>.
    /// </summary>
    /// <value>
    ///     The default page size. The default is <c>25</c>.
    /// </value>
    public int DefaultPageSize { get; internal set; } = 25;

    /// <summary>
    ///     Gets a value that indicates whether the built-in Approvals page and sidebar link are enabled.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> when the Approvals UI is enabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="true" />.
    /// </value>
    public bool EnableApprovalsUi { get; internal set; } = true;

    /// <summary>
    ///     Gets optional instructions sent to MCP clients during server initialization.
    /// </summary>
    public string? Instructions { get; internal set; }

    /// <summary>
    ///     Gets the maximum number of records returned by <c>list_records</c> in a single call.
    /// </summary>
    /// <value>
    ///     The maximum page size. The default is <c>100</c>.
    /// </value>
    public int MaxPageSize { get; internal set; } = 100;

    /// <summary>
    ///     Gets a value that indicates whether the MCP server runs in global read-only mode.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> when mutations are globally disabled; otherwise, <see langword="false" />.
    ///     The default is <see langword="false" />.
    /// </value>
    public bool ReadOnly { get; internal set; }

    /// <summary>
    ///     Gets an optional callback that resolves the MCP client name from the current HTTP request.
    /// </summary>
    public Func<HttpContext, string?>? ResolveClient { get; internal set; }

    /// <summary>
    ///     Gets the server name advertised to MCP clients.
    /// </summary>
    /// <value>
    ///     The server name. The default is <c>"StellarAdmin"</c>.
    /// </value>
    public string ServerName { get; internal set; } = "StellarAdmin";

    /// <summary>
    ///     Gets the server version advertised to MCP clients.
    /// </summary>
    /// <value>
    ///     The server version. The default is <c>"1.0.0"</c>.
    /// </value>
    public string ServerVersion { get; internal set; } = "1.0.0";
}
