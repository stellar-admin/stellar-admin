using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using StellarAdmin.Mcp.Areas.StellarAdmin.Controllers;
using StellarAdmin.Sidebar;

namespace StellarAdmin.Mcp;

/// <summary>
///     Extension methods for adding and mapping the StellarAdmin MCP server.
/// </summary>
public static class StellarAdminMcpBuilderExtensions
{
    private const string DefaultInstructions =
        "This server exposes registered StellarAdmin resources. Start with list_resources to see available resource slugs and capabilities, call describe_resource to inspect fields, scopes, search support, allowed filter operators, and writable fields before querying or mutating a resource, then use list_records, get_record, and any enabled write tools (create_record, update_record, delete_record). Mutations that require human approval return status 'pending_approval' with a changeRequestId and reviewUrl; use get_change_request to check their status or cancel_change_request to withdraw a pending request.";

    extension(StellarAdminBuilder admin)
    {
        /// <summary>
        ///     Adds the StellarAdmin Model Context Protocol (MCP) server to the application.
        /// </summary>
        /// <param name="configure">An optional delegate that configures server metadata and paging limits.</param>
        /// <returns>The admin builder, so that calls can be chained.</returns>
        public StellarAdminBuilder AddMcp(Action<StellarAdminMcpBuilder>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(admin);
            admin.Services.AddHttpContextAccessor();
            admin.Services.TryAddSingleton<IMcpApprovalStore, InMemoryMcpApprovalStore>();

            var previewOptions = new StellarAdminMcpOptions();
            if (configure is not null)
            {
                configure(new(admin.Services));

                var probe = new ServiceCollection();
                configure(new(probe));
                using var provider = probe.BuildServiceProvider();
                previewOptions = provider.GetRequiredService<IOptions<StellarAdminMcpOptions>>().Value;
            }

            if (previewOptions.EnableApprovalsUi)
            {
                admin.AddController(typeof(ApprovalsController), "approvals");
                admin.ConfigureSidebar(sidebar =>
                    sidebar.AddLink(
                        "Approvals",
                        SidebarLinkTarget.Action("Index", "Approvals", "StellarAdmin"),
                        link =>
                        {
                            link.Icon = "shield-check";
                            if (!string.IsNullOrWhiteSpace(previewOptions.ApprovalsSidebarGroup))
                            {
                                link.Group = previewOptions.ApprovalsSidebarGroup;
                            }
                        }
                    )
                );
            }

            admin
                .Services.AddMcpServer()
                .WithHttpTransport(transport =>
                {
                    transport.Stateless = true;
                })
                .WithListToolsHandler(StellarAdminMcpToolHandler.ListToolsAsync)
                .WithCallToolHandler(StellarAdminMcpToolHandler.CallToolAsync);

            admin
                .Services.AddOptions<McpServerOptions>()
                .Configure<IOptions<StellarAdminMcpOptions>>(
                    (serverOptions, mcpOptions) =>
                    {
                        var opts = mcpOptions.Value;
                        serverOptions.ServerInfo = new Implementation
                        {
                            Name = opts.ServerName,
                            Version = opts.ServerVersion,
                        };
                        serverOptions.ServerInstructions = string.IsNullOrWhiteSpace(
                            opts.Instructions
                        )
                            ? DefaultInstructions
                            : $"{DefaultInstructions}\n\n{opts.Instructions}";
                    }
                );

            return admin;
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        /// <summary>
        ///     Maps the StellarAdmin MCP Streamable HTTP endpoint at the specified route pattern.
        /// </summary>
        /// <param name="pattern">The route pattern for the MCP endpoint. The default is <c>"/admin/mcp"</c>.</param>
        /// <returns>An endpoint convention builder for configuring authorization or other endpoint metadata.</returns>
        public IEndpointConventionBuilder MapStellarAdminMcp(string pattern = "/admin/mcp")
        {
            ArgumentNullException.ThrowIfNull(endpoints);
            ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

            return endpoints.MapMcp(pattern);
        }
    }
}
