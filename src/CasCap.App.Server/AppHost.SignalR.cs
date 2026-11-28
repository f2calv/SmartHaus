using CasCap.Constants;
using StackExchange.Redis;

namespace CasCap;

public static partial class AppHost
{
    private static void AddSignalR(WebApplicationBuilder builder)
    {
        // HausHub sinks need IHubContext<> even when the hub endpoint and backplane are disabled.
        builder.Services.AddSignalR();
    }

    private static SignalRHubConfig? AddSignalRBackplane(
        WebApplicationBuilder builder,
        HashSet<string> enabledFeatures,
        IConnectionMultiplexer connectionMultiplexer
    )
    {
        if (!enabledFeatures.Contains(FeatureNames.SignalRHub))
            return null;

        var signalRHubConfig = builder.Services.AddSignalRHub(builder.Configuration);
        builder.Services.AddSignalR()
            .AddStackExchangeRedis(connectionMultiplexer.Configuration, options =>
            {
                options.Configuration.ChannelPrefix = RedisChannel.Literal(FeatureNames.SignalRHub);
            });

        return signalRHubConfig;
    }

    private static void MapSignalR(
        WebApplication app,
        IReadOnlySet<string> enabledFeatures,
        SignalRHubConfig? signalRHubConfig)
    {
        if (enabledFeatures.Contains(FeatureNames.SignalRHub))
            app.MapHub<HausHub>(signalRHubConfig!.HubPath).RequireAuthorization();
    }
}
