using CasCap.Common.Authentication;
using CasCap.Extensions;
using CasCap.HealthChecks;
using CasCap.Tests.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace CasCap.Tests;

/// <summary>Exercises AppHost MCP composition without Redis, hardware workers or external HTTP.</summary>
[Trait("Category", "Integration")]
public sealed class McpHostCompositionTests
{
    [Theory]
    [InlineData(FeatureNames.Miele, true)]
    [InlineData(FeatureNames.DDns, false)]
    public async Task FeatureSelection_PreservesDiscoveryAndProviderInvocation(string feature, bool applianceToolsEnabled)
    {
        var host = await StartHost(feature);
        await using var app = host.App;
        using var provider = host.Provider;
        using var http = app.GetTestClient();
        http.DefaultRequestHeaders.Authorization = BasicHeader();
        http.DefaultRequestHeaders.Add("Origin", "https://browser.example.com");
        var baseAddress = http.BaseAddress;
        Assert.NotNull(baseAddress);
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(baseAddress, "/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
        }, http, loggerFactory: null, ownsHttpClient: false);
        await using var client = await McpClient.CreateAsync(transport, cancellationToken: TestContext.Current.CancellationToken);

        if (!applianceToolsEnabled)
        {
            Assert.Null(client.ServerCapabilities.Tools);
            Assert.Empty(provider.Calls);
            return;
        }

        var tools = await client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);
        string[] expectedTools =
        [
            "execute_appliance_action", "get_all_appliances", "get_all_appliances_summary", "get_appliance",
            "get_appliance_actions", "get_appliance_identification", "get_appliance_programs",
            "get_appliance_state", "start_appliance_program",
        ];
        Assert.Equal(expectedTools, tools.Select(tool => tool.Name).Order(StringComparer.Ordinal));
        var result = await client.CallToolAsync("get_all_appliances", cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotEqual(true, result.IsError);
        var content = Assert.Single(result.Content.OfType<TextContentBlock>());
        using var document = JsonDocument.Parse(content.Text);
        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.Empty(document.RootElement.EnumerateObject());
        Assert.Single(provider.Calls);
    }

    [Fact]
    public async Task AnonymousRequest_IsRejectedBeforeProviderAccess()
    {
        var host = await StartHost(FeatureNames.Miele);
        await using var app = host.App;
        using var provider = host.Provider;
        using var http = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp");

        using var response = await http.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(provider.Calls);
    }

    private static AuthenticationHeaderValue BasicHeader() =>
        new("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(
            $"{CasCapAppWebApplicationFactory.TestUsername}:{CasCapAppWebApplicationFactory.TestPassword}")));

    private static async Task<(WebApplication App, MieleHttpHandler Provider)> StartHost(string feature)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Test" });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["CasCap:MieleConfig:OAuthToken"] = "example",
            ["CasCap:MieleConfig:HealthCheckUri"] = "https://example.com/v1/",
            ["CasCap:MieleConfig:EventStreamUrl"] = "https://example.com/events",
            ["CasCap:MieleConfig:Sinks:AvailableSinks:Memory:Enabled"] = "false",
        });
        builder.Logging.ClearProviders();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(Options.Create(new ApiAuthConfig
        {
            Username = CasCapAppWebApplicationFactory.TestUsername,
            Password = CasCapAppWebApplicationFactory.TestPassword,
        }));
        builder.Services.AddAuthentication(BasicAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>(BasicAuthenticationHandler.SchemeName, null);
        builder.Services.AddAuthorization();
        var provider = new MieleHttpHandler();
        if (feature == FeatureNames.Miele)
        {
            builder.Services.AddMiele(builder.Configuration);
            builder.Services.AddHttpClient(nameof(MieleConnectionHealthCheck))
                .ConfigurePrimaryHttpMessageHandler(() => provider);
        }
        AppHost.AddMcp(builder, new HashSet<string>([feature]));
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        AppHost.MapMcp(app, new AppConfig { KeyVaultName = "skip", HausName = "example", McpUrl = "/mcp" });
        try
        {
            await app.StartAsync(TestContext.Current.CancellationToken);
            return (app, provider);
        }
        catch
        {
            await app.DisposeAsync();
            provider.Dispose();
            throw;
        }
    }
}
