using CasCap.Constants;

namespace CasCap;

public static partial class AppHost
{
    private static void AddFeatures(
        WebApplicationBuilder builder,
        HashSet<string> enabledFeatures,
        AppConfig appConfig
    )
    {
        AddBuderus(builder, enabledFeatures);
        AddSicce(builder, enabledFeatures);
        AddWiz(builder, enabledFeatures);
        AddEdgeHardware(builder, enabledFeatures);
        AddDoorBird(builder, enabledFeatures, appConfig);
        AddDDns(builder, enabledFeatures);
        AddKnx(builder, enabledFeatures);
        AddFronius(builder, enabledFeatures);
        AddShelly(builder, enabledFeatures);
        AddUbiquiti(builder, enabledFeatures);
        AddMiele(builder, enabledFeatures);
        AddComms(builder, enabledFeatures);
    }

    private static void AddBackgroundFeatures(
        WebApplicationBuilder builder,
        HashSet<string> enabledFeatures
    ) =>
        builder.Services.AddFeatureFlagService(enabledFeatures);

    private static void AddBuderus(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Buderus) && !enabledFeatures.Contains(FeatureNames.Comms))
            return;

        builder.Services.AddBuderusWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.Buderus),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddSicce(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Sicce))
            return;

        builder.Services.AddSicceWithExtraSinks(builder.Configuration,
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddWiz(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Wiz) && !enabledFeatures.Contains(FeatureNames.Comms))
            return;

        builder.Services.AddWizWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.Wiz),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddEdgeHardware(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.EdgeHardware) && !enabledFeatures.Contains(FeatureNames.Comms))
            return;

        if (enabledFeatures.Contains(FeatureNames.EdgeHardware))
            builder.Services.AddEdgeHardwarePi(builder.Configuration);

        builder.Services.AddEdgeHardwareWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.EdgeHardware),
            cpuEnabled: enabledFeatures.Contains(FeatureNames.EdgeHardware),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddDoorBird(
        WebApplicationBuilder builder,
        HashSet<string> enabledFeatures,
        AppConfig appConfig
    )
    {
        if (!enabledFeatures.Contains(FeatureNames.DoorBird) && !enabledFeatures.Contains(FeatureNames.Comms))
            return;

        builder.Services.AddMediaStreamSink();
        builder.Services.AddCameraClipCapture(
            runWorker: enabledFeatures.Contains(FeatureNames.DoorBird));
        builder.Services.AddDoorBirdWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.DoorBird),
            tokenCredential: appConfig.TokenCredential,
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddDDns(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.DDns))
            return;

        builder.Services.AddDDns(builder.Configuration);
    }

    private static void AddKnx(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Knx) && !enabledFeatures.Contains(FeatureNames.Comms))
            return;

        builder.Services.AddKnxWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.Knx),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddFronius(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Fronius) && !enabledFeatures.Contains(FeatureNames.Comms))
            return;

        builder.Services.AddFroniusWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.Fronius),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddShelly(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Shelly) && !enabledFeatures.Contains(FeatureNames.Comms))
            return;

        builder.Services.AddShellyWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.Shelly),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddUbiquiti(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Ubiquiti))
            return;

        builder.Services.AddMediaStreamSink();
        builder.Services.AddCameraClipCapture();
        builder.Services.AddUbiquitiWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.Ubiquiti),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddMiele(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Miele))
            return;

        builder.Services.AddMieleWithExtraSinks(builder.Configuration,
            lite: !enabledFeatures.Contains(FeatureNames.Miele),
            additionalSinkAssemblies: [typeof(HausServiceCollectionExtensions).Assembly]);
    }

    private static void AddComms(WebApplicationBuilder builder, HashSet<string> enabledFeatures)
    {
        if (!enabledFeatures.Contains(FeatureNames.Comms))
            return;

        builder.AddComms();
    }
}
