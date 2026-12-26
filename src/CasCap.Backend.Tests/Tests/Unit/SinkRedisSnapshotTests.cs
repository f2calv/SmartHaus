using CasCap.Abstractions;
using CasCap.Extensions;
using CasCap.Models.Dtos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CasCap.Tests.Unit;

/// <summary>Verifies per-device Redis snapshots are listed from an index rather than a scan per request.</summary>
[Trait("Category", "Sinks")]
public sealed class SinkRedisSnapshotTests
{
    private const string SilentDevice = "silent-device";
    private const string ReportingDevice = "reporting-device";
    private static readonly DateTime _timestampUtc = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    public static TheoryData<string, string, Action<IServiceCollection, IConfiguration>, Func<IServiceProvider, Task>,
        Func<IServiceProvider, Task<IEnumerable<string?>>>> Sinks => new()
    {
        {
            nameof(ShellyConfig), nameof(ShellyEvent.DeviceId), (s, c) => s.AddShellyWithExtraSinks(c, lite: true),
            sp => sp.GetRequiredKeyedService<IEventSink<ShellyEvent>>("Redis").WriteEvent(new ShellyEvent(
                new ShellyDevice { DeviceId = ReportingDevice, DeviceName = "Test Plug" }, new ShellyDeviceStatusResponse(), _timestampUtc)),
            async sp => (await sp.GetRequiredService<IShellyQuery>().GetSnapshots()).Select(x => x.DeviceId)
        },
        {
            nameof(MieleConfig), nameof(MieleEvent.DeviceId), (s, c) => s.AddMieleWithExtraSinks(c, lite: true),
            sp => sp.GetRequiredKeyedService<IEventSink<MieleEvent>>("Redis").WriteEvent(
                new MieleEvent { DeviceId = ReportingDevice, TimestampUtc = _timestampUtc }),
            async sp => (await sp.GetRequiredService<IMieleQuery>().GetSnapshots()).Select(x => x.DeviceId)
        },
        {
            nameof(WizConfig), nameof(WizEvent.DeviceId), (s, c) => s.AddWizWithExtraSinks(c, lite: true),
            sp => sp.GetRequiredKeyedService<IEventSink<WizEvent>>("Redis").WriteEvent(
                new WizEvent { DeviceId = ReportingDevice, IpAddress = "192.0.2.1", TimestampUtc = _timestampUtc }),
            async sp => (await sp.GetRequiredService<IWizQuery>().GetSnapshots()).Select(x => x.DeviceId)
        },
        {
            nameof(EdgeHardwareConfig), nameof(EdgeHardwareEvent.NodeName), (s, c) => s.AddEdgeHardwareWithExtraSinks(c, lite: true),
            sp => sp.GetRequiredKeyedService<IEventSink<EdgeHardwareEvent>>("Redis").WriteEvent(
                new EdgeHardwareEvent { NodeName = ReportingDevice, TimestampUtc = _timestampUtc }),
            async sp => (await sp.GetRequiredService<IEdgeHardwareQuery>().GetSnapshots()).Select(x => x.NodeName)
        },
    };

    [Theory]
    [MemberData(nameof(Sinks))]
    public async Task GetSnapshots_ScansOnceAndListsSilentAndNewDevices(string configSection, string idField,
        Action<IServiceCollection, IConfiguration> register, Func<IServiceProvider, Task> write,
        Func<IServiceProvider, Task<IEnumerable<string?>>> list)
    {
        var redis = new InMemorySinkRedis();
        redis.SetHashField($"{SinkTestData.SnapshotPrefix}:{SilentDevice}", idField, SilentDevice);
        var configuration = SinkTestData.CreateConfiguration(configSection);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(redis.RemoteCache);
        register(services, configuration);
        await using var provider = services.BuildServiceProvider();

        var beforeWrite = await list(provider);
        await write(provider);
        var afterWrite = await list(provider);

        Assert.Equal([SilentDevice], beforeWrite);
        Assert.Equal([ReportingDevice, SilentDevice], afterWrite.Order(StringComparer.Ordinal));
        Assert.Equal(1, redis.ScanCount);
    }
}
