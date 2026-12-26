using StackExchange.Redis;
using System.Reflection;

namespace CasCap.Tests.Unit;

/// <summary>
/// In-memory hashes, sets and stream appends behind <see cref="IRemoteCache"/>; any other command throws so an
/// unexpected call fails the test.
/// </summary>
internal sealed class InMemorySinkRedis
{
    private readonly Dictionary<string, Dictionary<string, RedisValue>> _hashes = [];
    private readonly Dictionary<string, HashSet<string>> _sets = [];
    private readonly IDatabase _database;
    private readonly IServer _server;

    /// <summary>Creates the fake and its proxied Redis interfaces.</summary>
    public InMemorySinkRedis()
    {
        _database = Proxy.Create<IDatabase>(InvokeDatabase);
        _server = Proxy.Create<IServer>(InvokeServer);
        RemoteCache = Proxy.Create<IRemoteCache>((method, _) => method.Name switch
        {
            "get_Db" => _database,
            "get_Server" => _server,
            _ => throw new NotSupportedException(method.Name),
        });
    }

    /// <summary>The cache passed to the sink under test.</summary>
    public IRemoteCache RemoteCache { get; }

    /// <summary>Number of database-wide key scans started.</summary>
    public int ScanCount { get; private set; }

    /// <summary>Arguments of the last stream append, keyed by parameter name.</summary>
    public Dictionary<string, object?> LastStreamAdd { get; private set; } = [];

    /// <summary>Stores one hash field, as an earlier release would have left it.</summary>
    public void SetHashField(string key, string field, string value)
    {
        if (!_hashes.TryGetValue(key, out var hash))
            _hashes[key] = hash = [];
        hash[field] = value;
    }

    private object? InvokeDatabase(MethodInfo method, object?[] args)
    {
        switch (method.Name, args)
        {
            case ("get_Database", _):
                return 0;
            case (nameof(IDatabase.HashSetAsync), [RedisKey key, HashEntry[] entries, ..]):
                foreach (var entry in entries)
                    SetHashField(key.ToString(), entry.Name.ToString(), entry.Value.ToString());
                return Task.CompletedTask;
            case (nameof(IDatabase.HashGetAllAsync), [RedisKey key, ..]):
                return Task.FromResult(_hashes.TryGetValue(key.ToString(), out var hash)
                    ? hash.Select(field => new HashEntry(field.Key, field.Value)).ToArray()
                    : []);
            case (nameof(IDatabase.SetAddAsync), [RedisKey key, RedisValue member, ..]):
                return Task.FromResult(AddMembers(key, [member]) == 1);
            case (nameof(IDatabase.SetAddAsync), [RedisKey key, RedisValue[] members, ..]):
                return Task.FromResult(AddMembers(key, members));
            case (nameof(IDatabase.SetMembersAsync), [RedisKey key, ..]):
                return Task.FromResult(_sets.TryGetValue(key.ToString(), out var set)
                    ? set.Select(member => (RedisValue)member).ToArray()
                    : []);
            case (nameof(IDatabase.SortedSetAddAsync), _):
            case (nameof(IDatabase.KeyExpireAsync), _):
                return Task.FromResult(true);
            case (nameof(IDatabase.StreamAddAsync), _):
                LastStreamAdd = method.GetParameters().Zip(args).ToDictionary(pair => pair.First.Name!, pair => pair.Second);
                return Task.FromResult((RedisValue)"1-0");
            default:
                throw new NotSupportedException(method.Name);
        }
    }

    private object? InvokeServer(MethodInfo method, object?[] args)
    {
        if (method.Name != nameof(IServer.KeysAsync))
            throw new NotSupportedException(method.Name);
        ScanCount++;
        var prefix = args.OfType<RedisValue>().First().ToString().TrimEnd('*');
        return _hashes.Keys.Concat(_sets.Keys)
            .Where(key => key.StartsWith(prefix, StringComparison.Ordinal))
            .Select(key => (RedisKey)key)
            .ToAsyncEnumerable();
    }

    private long AddMembers(RedisKey key, RedisValue[] members)
    {
        if (!_sets.TryGetValue(key.ToString(), out var set))
            _sets[key.ToString()] = set = [];
        return members.Count(member => set.Add(member.ToString()));
    }

    /// <summary>Routes every call on a proxied interface to one handler.</summary>
    private class Proxy : DispatchProxy
    {
        private Func<MethodInfo, object?[], object?> _handler = null!;

        public static T Create<T>(Func<MethodInfo, object?[], object?> handler) where T : class
        {
            var proxy = Create<T, Proxy>();
            ((Proxy)(object)proxy)._handler = handler;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => _handler(targetMethod!, args ?? []);
    }
}
