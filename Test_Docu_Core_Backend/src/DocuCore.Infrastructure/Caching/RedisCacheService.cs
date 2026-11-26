using System.Collections.Concurrent;
using System.Text.Json;
using DocuCore.Application.Ports.Outbound;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace DocuCore.Infrastructure.Caching;

public sealed partial class RedisCacheService : ICacheService, IDisposable
{
    private readonly IDistributedCache _cache;
    private readonly IConnectionMultiplexer? _redis;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly TimeSpan _defaultTtl;
    private readonly TimeSpan _operationTimeout;
    private readonly string _instanceName;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public RedisCacheService(
        IDistributedCache cache,
        ILogger<RedisCacheService> logger,
        IConnectionMultiplexer? redis = null,
        TimeSpan? defaultTtl = null,
        TimeSpan? operationTimeout = null,
        string? instanceName = null)
    {
        _cache = cache;
        _logger = logger;
        _redis = redis;
        _defaultTtl = defaultTtl ?? TimeSpan.FromMinutes(60);
        _operationTimeout = operationTimeout ?? TimeSpan.FromMilliseconds(2000);
        _instanceName = instanceName ?? "DocuCore:";
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            using var cts = CreateTimeoutCts(cancellationToken);
            string? cached = await _cache.GetStringAsync(key, cts.Token);

            if (cached is null)
            {
                LogCacheMiss(_logger, key);
                return null;
            }

            LogCacheHit(_logger, key);
            return JsonSerializer.Deserialize<T>(cached, JsonOptions);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCacheGetFailed(_logger, key, ex);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            using var cts = CreateTimeoutCts(cancellationToken);
            string serialized = JsonSerializer.Serialize(value, JsonOptions);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiration ?? _defaultTtl
            };

            await _cache.SetStringAsync(key, serialized, options, cts.Token);
            LogCacheSet(_logger, key, (expiration ?? _defaultTtl).TotalSeconds);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCacheSetFailed(_logger, key, ex);
        }
    }

    public async Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        var cached = await GetAsync<T>(key, cancellationToken);
        if (cached is not null)
            return cached;

        var semaphore = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        try
        {
            cached = await GetAsync<T>(key, cancellationToken);
            if (cached is not null)
                return cached;

            var value = await factory(cancellationToken);

            await SetAsync(key, value, expiration, cancellationToken);

            return value;
        }
        finally
        {
            semaphore.Release();
            if (semaphore.CurrentCount == 1)
                _locks.TryRemove(key, out _);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            using var cts = CreateTimeoutCts(cancellationToken);
            await _cache.RemoveAsync(key, cts.Token);
            LogCacheRemoved(_logger, key);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCacheRemoveFailed(_logger, key, ex);
        }
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        if (_redis is null || !_redis.IsConnected)
        {
            LogCachePrefixRemoveNoConnection(_logger, prefix);
            return;
        }

        try
        {
            var server = GetServer();
            if (server is null)
            {
                LogCachePrefixRemoveNoServer(_logger, prefix);
                return;
            }

            int removedCount = 0;
            var fullPattern = $"{_instanceName}{prefix}*";
            await foreach (var redisKey in server.KeysAsync(pattern: fullPattern).WithCancellation(cancellationToken))
            {
                var db = _redis.GetDatabase();
                await db.KeyDeleteAsync(redisKey);
                removedCount++;
            }

            LogCachePrefixRemoved(_logger, prefix, removedCount);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogCachePrefixRemoveFailed(_logger, prefix, ex);
        }
    }

    public void Dispose()
    {
        foreach (var semaphore in _locks.Values)
            semaphore.Dispose();
        _locks.Clear();
    }

    private IServer? GetServer()
    {
        if (_redis is null) return null;
        var endpoints = _redis.GetEndPoints();
        return endpoints.Length > 0 ? _redis.GetServer(endpoints[0]) : null;
    }

    private CancellationTokenSource CreateTimeoutCts(CancellationToken cancellationToken)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_operationTimeout);
        return cts;
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache HIT for key {CacheKey}")]
    private static partial void LogCacheHit(ILogger logger, string cacheKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache MISS for key {CacheKey}")]
    private static partial void LogCacheMiss(ILogger logger, string cacheKey);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache SET for key {CacheKey} with TTL {TtlSeconds}s")]
    private static partial void LogCacheSet(ILogger logger, string cacheKey, double ttlSeconds);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache REMOVED key {CacheKey}")]
    private static partial void LogCacheRemoved(ILogger logger, string cacheKey);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache GET failed for key {CacheKey}")]
    private static partial void LogCacheGetFailed(ILogger logger, string cacheKey, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache SET failed for key {CacheKey}")]
    private static partial void LogCacheSetFailed(ILogger logger, string cacheKey, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache REMOVE failed for key {CacheKey}")]
    private static partial void LogCacheRemoveFailed(ILogger logger, string cacheKey, Exception ex);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Cache prefix REMOVED {Prefix} ({RemovedCount} keys)")]
    private static partial void LogCachePrefixRemoved(ILogger logger, string prefix, int removedCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache prefix remove failed for {Prefix}")]
    private static partial void LogCachePrefixRemoveFailed(ILogger logger, string prefix, Exception ex);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache prefix remove skipped for {Prefix} - no Redis connection")]
    private static partial void LogCachePrefixRemoveNoConnection(ILogger logger, string prefix);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Cache prefix remove skipped for {Prefix} - no server endpoint")]
    private static partial void LogCachePrefixRemoveNoServer(ILogger logger, string prefix);
}
