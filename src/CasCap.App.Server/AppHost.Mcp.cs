using ModelContextProtocol.AspNetCore;

namespace CasCap;

public static partial class AppHost
{
    /// <summary>Registers feature-selected MCP tools and prompts for the application host.</summary>
    /// <remarks>Approval-gated tools are refused without the Comms approval service.</remarks>
    /// <param name="builder">Application builder.</param>
    /// <param name="enabledFeatures">Validated effective roles.</param>
    internal static void AddMcp(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        var toolSets = HausMcpToolCatalog.GetToolSets(enabledFeatures);
        foreach (var toolSet in toolSets)
            toolSet.Register(builder.Services);

        builder.Services.AddMcpServer()
            .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
            .WithTools(toolSets.Select(set => set.ToolType))
            .WithPrompts(toolSets.SelectMany(set => set.PromptTypes))
            .WithToolApproval();
    }

    /// <summary>Maps the application's authorized MCP endpoint.</summary>
    /// <param name="app">Built application.</param>
    /// <param name="appConfig">Application route configuration.</param>
    internal static void MapMcp(WebApplication app, AppConfig appConfig)
    {
        app.MapGroup(appConfig.McpUrl)
            .RequireAuthorization()
            .MapMcp();
    }
}
