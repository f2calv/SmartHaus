using StackExchange.Redis;

namespace CasCap.Services;

/// <summary>Lists per-device snapshot hashes through an index set instead of a database-wide key scan per request.</summary>
/// <remarks>
/// Compiled into each sink project that keeps one hash per device under <c>{snapshotPrefix}:{deviceId}</c>. The
/// index key is <c>{snapshotPrefix}-index</c>, which deliberately falls outside that key pattern. The first
/// listing in each process scans once, so devices that stopped reporting before the index existed stay listed.
/// </remarks>
internal sealed class RedisSnapshotIndex(IRemoteCache remoteCache)
{
    private volatile bool _existingKeysIndexed;

    /// <summary>Records <paramref name="snapshotKey"/> so later listings include it.</summary>
    public Task AddAsync(string snapshotPrefix, string snapshotKey) =>
        remoteCache.Db.SetAddAsync(GetIndexKey(snapshotPrefix), snapshotKey, CommandFlags.FireAndForget);

    /// <summary>Reads every indexed snapshot hash, omitting keys that no longer exist.</summary>
    public async Task<List<HashEntry[]>> GetSnapshotsAsync(string snapshotPrefix)
    {
        var db = remoteCache.Db;
        if (!_existingKeysIndexed)
        {
            await IndexExistingKeysAsync(snapshotPrefix).ConfigureAwait(false);
            _existingKeysIndexed = true;
        }

        var snapshotKeys = await db.SetMembersAsync(GetIndexKey(snapshotPrefix)).ConfigureAwait(false);
        var hashes = await Task.WhenAll(snapshotKeys.Select(key => db.HashGetAllAsync(key.ToString()))).ConfigureAwait(false);
        return [.. hashes.Where(hash => hash.Length > 0)];
    }

    private async Task IndexExistingKeysAsync(string snapshotPrefix)
    {
        var snapshotKeys = new List<RedisValue>();
        await foreach (var key in remoteCache.Server
            .KeysAsync(database: remoteCache.Db.Database, pattern: $"{snapshotPrefix}:*").ConfigureAwait(false))
            snapshotKeys.Add(key.ToString());
        if (snapshotKeys.Count > 0)
            await remoteCache.Db.SetAddAsync(GetIndexKey(snapshotPrefix), [.. snapshotKeys]).ConfigureAwait(false);
    }

    private static RedisKey GetIndexKey(string snapshotPrefix) => $"{snapshotPrefix}-index";
}
