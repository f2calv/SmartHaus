namespace CasCap.Services;

/// <summary>
/// Selects the MCP tool and prompt sets supported by each application feature.
/// </summary>
public static class HausMcpToolCatalog
{
    private static readonly HausMcpToolSet[] ToolSets =
    [
        new([FeatureNames.Buderus, FeatureNames.Comms], typeof(HeatPumpMcpQueryService), [typeof(HeatPumpMcpPrompts)],
            services => services.AddSingleton<HeatPumpMcpQueryService>()),
        new([FeatureNames.EdgeHardware, FeatureNames.Comms], typeof(EdgeHardwareMcpQueryService), [],
            services => services.AddSingleton<EdgeHardwareMcpQueryService>()),
        new([FeatureNames.DoorBird, FeatureNames.Comms], typeof(FrontDoorMcpQueryService), [typeof(FrontDoorMcpPrompts)],
            services => services.AddSingleton<FrontDoorMcpQueryService>()),
        new([FeatureNames.Knx, FeatureNames.Comms], typeof(BusSystemMcpQueryService), [typeof(BusSystemMcpPrompts)],
            services => services.AddSingleton<BusSystemMcpQueryService>()),
        new([FeatureNames.Fronius, FeatureNames.Comms], typeof(InverterMcpQueryService), [typeof(InverterMcpPrompts)],
            services => services.AddSingleton<InverterMcpQueryService>()),
        new([FeatureNames.Shelly, FeatureNames.Comms], typeof(SmartPlugMcpQueryService), [],
            services => services.AddSingleton<SmartPlugMcpQueryService>()),
        // Spans Wiz, KNX and Shelly, so each query service is optional.
        new([FeatureNames.Wiz, FeatureNames.Knx, FeatureNames.Shelly, FeatureNames.Comms], typeof(SmartLightingMcpQueryService), [],
            services => services.AddSingleton(sp => new SmartLightingMcpQueryService(
                sp.GetRequiredService<IOptions<KnxConfig>>(),
                sp.GetService<IKnxQueryService>(),
                sp.GetService<IWizQueryService>(),
                sp.GetService<IShellyQueryService>()))),
        new([FeatureNames.Ubiquiti], typeof(IpCameraMcpQueryService), [],
            services => services.AddSingleton<IpCameraMcpQueryService>()),
        new([FeatureNames.Miele], typeof(AppliancesMcpQueryService), [typeof(AppliancesMcpPrompts)],
            services => services.AddSingleton<AppliancesMcpQueryService>()),
        new([FeatureNames.Sicce], typeof(AquariumMcpQueryService), [],
            services => services.AddSingleton<AquariumMcpQueryService>()),
        // The Comms feature registers its poll service itself.
        new([FeatureNames.Comms], typeof(MessagingMcpQueryService), [], _ => { }),
    ];

    /// <summary>Gets every MCP tool set known to this application.</summary>
    public static IReadOnlyList<HausMcpToolSet> AllToolSets => ToolSets;

    /// <summary>Selects the tool sets exposed for the enabled features.</summary>
    /// <param name="enabledFeatures">The features enabled for this deployment.</param>
    public static IReadOnlyList<HausMcpToolSet> GetToolSets(IReadOnlySet<string> enabledFeatures) =>
        [.. ToolSets.Where(set => set.Features.Any(enabledFeatures.Contains))];

}
