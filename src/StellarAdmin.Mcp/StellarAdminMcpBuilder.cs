using Microsoft.Extensions.DependencyInjection;

namespace StellarAdmin.Mcp;

/// <summary>
///     Configures the StellarAdmin Model Context Protocol (MCP) server.
/// </summary>
public sealed class StellarAdminMcpBuilder
{
    private readonly IServiceCollection _services;

    internal StellarAdminMcpBuilder(IServiceCollection services) => _services = services;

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
