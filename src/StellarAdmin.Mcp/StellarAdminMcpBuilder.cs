using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.Mcp;

/// <summary>
///     Configures the StellarAdmin Model Context Protocol (MCP) server.
/// </summary>
public sealed class StellarAdminMcpBuilder
{
    private readonly IServiceCollection _services;

    internal StellarAdminMcpBuilder(IServiceCollection services) => _services = services;

    internal string? ApprovalsSidebarGroupValue { get; private set; }

    internal bool EnableApprovalsUiValue { get; private set; } = true;

    /// <summary>
    ///     Gets the service collection used to register MCP services.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public IServiceCollection Services => _services;

    /// <summary>
    ///     Sets the optional sidebar group label for the built-in Approvals page.
    /// </summary>
    public string? ApprovalsSidebarGroup
    {
        set
        {
            ApprovalsSidebarGroupValue = value;
            _services.Configure<StellarAdminMcpOptions>(options =>
                options.ApprovalsSidebarGroup = value
            );
        }
    }

    /// <summary>
    ///     Sets the default expiration duration for staged change requests that do not specify a per-operation expiration.
    /// </summary>
    /// <value>
    ///     The default expiration duration. The default is 24 hours.
    /// </value>
    public TimeSpan DefaultApprovalExpiration
    {
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value, TimeSpan.Zero);
            _services.Configure<StellarAdminMcpOptions>(options =>
                options.DefaultApprovalExpiration = value
            );
        }
    }

    /// <summary>
    ///     Sets the default number of records returned by <c>list_records</c> when a caller does not specify a page size.
    /// </summary>
    /// <value>
    ///     The default page size. The default is <c>25</c>.
    /// </value>
    public int DefaultPageSize
    {
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _services.Configure<StellarAdminMcpOptions>(options => options.DefaultPageSize = value);
        }
    }

    /// <summary>
    ///     Sets whether the built-in Approvals page and sidebar link are registered in the admin panel.
    /// </summary>
    /// <value>
    ///     <see langword="true" /> to register the Approvals inbox in the admin panel; otherwise <see langword="false" />.
    ///     The default is <see langword="true" />.
    /// </value>
    public bool EnableApprovalsUi
    {
        set
        {
            EnableApprovalsUiValue = value;
            _services.Configure<StellarAdminMcpOptions>(options =>
                options.EnableApprovalsUi = value
            );
        }
    }

    /// <summary>
    ///     Sets optional instructions sent to MCP clients during server initialization.
    /// </summary>
    public string? Instructions
    {
        set => _services.Configure<StellarAdminMcpOptions>(options => options.Instructions = value);
    }

    /// <summary>
    ///     Sets the maximum number of records returned by <c>list_records</c> in a single call.
    /// </summary>
    /// <value>
    ///     The maximum page size. The default is <c>100</c>.
    /// </value>
    public int MaxPageSize
    {
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _services.Configure<StellarAdminMcpOptions>(options => options.MaxPageSize = value);
        }
    }

    /// <summary>
    ///     Sets whether the MCP server runs in global read-only mode.
    /// </summary>
    /// <value>
    ///     When <see langword="true" />, write and delete tools are never advertised or executable regardless of
    ///     per-resource configuration. The default is <see langword="false" />.
    /// </value>
    public bool ReadOnly
    {
        set => _services.Configure<StellarAdminMcpOptions>(options => options.ReadOnly = value);
    }

    /// <summary>
    ///     Sets an optional callback that resolves the MCP client name from the current HTTP request.
    /// </summary>
    /// <value>
    ///     When configured and returning a non-empty value, this takes precedence over MCP session
    ///     <c>ClientInfo</c> and the HTTP <c>User-Agent</c> header.
    /// </value>
    public Func<HttpContext, string?>? ResolveClient
    {
        set =>
            _services.Configure<StellarAdminMcpOptions>(options => options.ResolveClient = value);
    }

    /// <summary>
    ///     Sets the server name advertised to MCP clients.
    /// </summary>
    /// <value>
    ///     The server name. The default is <c>"StellarAdmin"</c>.
    /// </value>
    public string ServerName
    {
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _services.Configure<StellarAdminMcpOptions>(options => options.ServerName = value);
        }
    }

    /// <summary>
    ///     Sets the server version advertised to MCP clients.
    /// </summary>
    /// <value>
    ///     The server version. The default is <c>"1.0.0"</c>.
    /// </value>
    public string ServerVersion
    {
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _services.Configure<StellarAdminMcpOptions>(options => options.ServerVersion = value);
        }
    }
}
