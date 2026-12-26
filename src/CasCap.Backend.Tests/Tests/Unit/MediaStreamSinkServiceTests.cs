using Microsoft.Extensions.Logging.Abstractions;

namespace CasCap.Tests.Unit;

/// <summary>Verifies media events are appended to a bounded Redis stream.</summary>
[Trait("Category", "Media")]
public sealed class MediaStreamSinkServiceTests
{
    [Fact]
    public async Task WriteEvent_TrimsToConfiguredLength()
    {
        var redis = new InMemorySinkRedis();
        var sink = new MediaStreamSinkService(NullLogger<MediaStreamSinkService>.Instance,
            Options.Create(new MediaConfig { StreamMaxLength = 25 }), TimeProvider.System, redis.RemoteCache);

        await sink.WriteEvent(new MediaEvent
        {
            Source = "ExampleSource",
            EventType = "ExampleEvent",
            Media = new MediaReference { MediaRedisKey = "media:test" },
            MediaType = MediaType.Image,
            TimestampUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);

        Assert.Equal(25L, Convert.ToInt64(redis.LastStreamAdd["maxLength"]));
        Assert.Equal(true, redis.LastStreamAdd["useApproximateMaxLength"]);
    }
}
