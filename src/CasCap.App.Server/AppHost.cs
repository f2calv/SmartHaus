using Serilog;
using StackExchange.Redis;

namespace CasCap;

/// <summary>Builds and runs the SmartHaus server host.</summary>
public static partial class AppHost
{
    /// <summary>Bootstraps and runs the server host.</summary>
    /// <param name="args">Command-line arguments forwarded from the entry point.</param>
    /// <param name="entryAssembly">Entry assembly used for configuration and user-secrets resolution.</param>
    /// <returns>The process exit code: zero after normal shutdown, or one after an unexpected fault.</returns>
    public static async Task<int> RunAsync(string[] args, Assembly entryAssembly)
    {
        SerilogExtensions.GetBootstrapLogger();

        try
        {
            // Host builder
            var builder = WebApplication.CreateBuilder(args);

            // Configuration
            var (appConfig, apiAuthConfig, enabledFeatures, applicationMetadata) =
                builder.InitializeConfiguration(entryAssembly);
            builder.Services.AddApplicationHostLifecycle(builder.Configuration);

            // Logging
            var logger = SerilogWebApplicationBuilderExtensions.InitializeSerilog(builder);

            // Infrastructure
            var connectionMultiplexer = builder.Services.AddCasCapCaching(builder.Configuration)
                ?? throw new ConfigurationException($"Failed to create {nameof(IConnectionMultiplexer)}");

            // Observability
            builder.InitializeOpenTelemetry(
                (IMetricsConfig)appConfig,
                applicationMetadata,
                connectionMultiplexer,
                apiAuthConfig,
                configureMetrics: metricsBuilder => metricsBuilder
                    .AddHistogramView(appConfig.MetricNamePrefix, "test_processing.time", 5, 10, 15, 20));

            // Feature validation and startup diagnostics
            if (enabledFeatures.Count == 0)
                throw new ConfigurationException(
                    $"{nameof(enabledFeatures)} is not set via Configuration (i.e. appsettings.json or ENV variable)");
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("{ClassName} {AppName} running on {NodeName} with features {@Flags}",
                    nameof(AppHost),
                    appConfig.PodName ?? AppDomain.CurrentDomain.FriendlyName,
                    appConfig.NodeName ?? Environment.MachineName,
                    enabledFeatures);
            }

            // Feature transport prerequisites
            AddSignalR(builder);

            // Feature registration
            AddFeatures(builder, enabledFeatures, appConfig);

            // MCP registration
            AddMcp(builder, enabledFeatures);
            builder.Services.AddTrackedOperations();

            // SignalR registration
            var signalRHubConfig = AddSignalRBackplane(builder, enabledFeatures, connectionMultiplexer);

            // Background feature registration
            AddBackgroundFeatures(builder, enabledFeatures);

            // Web API registration
            AddWebApi(builder, enabledFeatures);

            // Build
            var app = builder.Build();
            var exitState = app.Services.GetApplicationExitState();

            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("{ClassName} starting", nameof(AppHost));

            // Endpoint mapping
            MapEndpoints(app, appConfig, enabledFeatures, signalRHubConfig);

            // Run
            await app.RunAsync();
            return exitState.ExitCode;
        }
        catch (Exception exception) when (exception is not OperationCanceledException and not TaskCanceledException and not HostAbortedException)
        {
            Log.Fatal(exception, "{AppName} terminated unexpectedly", AppDomain.CurrentDomain.FriendlyName);
            return 1;
        }
        finally
        {
            Log.Information("Stopped {AppName}", AppDomain.CurrentDomain.FriendlyName);
            await Log.CloseAndFlushAsync();
        }

    }
}
