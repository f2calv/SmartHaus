using Microsoft.Extensions.Configuration;

namespace CasCap.Tests.Unit;

/// <summary>Synthetic configuration shared by the event-sink tests.</summary>
internal static class SinkTestData
{
    /// <summary>Redis snapshot prefix configured by <see cref="CreateConfiguration"/>.</summary>
    public const string SnapshotPrefix = "test:snapshot:values";

    /// <summary>Builds one feature section with Redis and Azure Tables sinks enabled and its required fields set.</summary>
    public static IConfiguration CreateConfiguration(string configSection) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"CasCap:{configSection}:Sinks:AvailableSinks:Redis:Enabled"] = "true",
            [$"CasCap:{configSection}:Sinks:AvailableSinks:Redis:Settings:{SinkSettingKeys.SnapshotValues}"] = SnapshotPrefix,
            [$"CasCap:{configSection}:Sinks:AvailableSinks:Redis:Settings:{SinkSettingKeys.SeriesValues}"] = "test:series",
            [$"CasCap:{configSection}:Sinks:AvailableSinks:AzureTables:Enabled"] = "true",
            //Synthetic values satisfying each config's required fields.
            [$"CasCap:{configSection}:BaseAddress"] = "http://device.example.com",
            [$"CasCap:{configSection}:AzureTableStorageConnectionString"] = "https://mystorageaccount.table.core.windows.net",
            [$"CasCap:{configSection}:AzureBlobStorageConnectionString"] = "https://mystorageaccount.blob.core.windows.net",
            [$"CasCap:{configSection}:AzureBlobStorageContainerName"] = "container",
            [$"CasCap:{configSection}:OAuthToken"] = "token",
            [$"CasCap:{configSection}:DeviceToken"] = "token",
            [$"CasCap:{configSection}:GatewayPassword"] = "password",
            [$"CasCap:{configSection}:Username"] = "user",
            [$"CasCap:{configSection}:Password"] = "password",
            [$"CasCap:{configSection}:AuthKey"] = "key",
            [$"CasCap:{configSection}:VendorKey"] = "key",
            [$"CasCap:{configSection}:PrivatePassword"] = "password",
            [$"CasCap:{configSection}:DoorControllerID"] = "controller",
            [$"CasCap:{configSection}:DoorControllerRelayID"] = "relay",
            [$"CasCap:{configSection}:DatapointMappings:/system:ColumnName"] = "system",
            [$"CasCap:{configSection}:Devices:0:DeviceId"] = "device",
            [$"CasCap:{configSection}:Devices:0:DeviceName"] = "Test Plug",
        })
        .Build();
}
