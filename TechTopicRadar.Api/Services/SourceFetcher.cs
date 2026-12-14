using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Polly.CircuitBreaker;
using Polly.Timeout;
using TechTopicRadar.Api.Clients;
using TechTopicRadar.Api.Models;

namespace TechTopicRadar.Api.Services;

public class SourceFetcher
{
    private const string NotConfiguredError = "API key not configured";

    private readonly IMemoryCache _cache;
    private readonly CacheSettings _cacheSettings;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SourceFetcher> _logger;

    public SourceFetcher(
        IMemoryCache cache,
        IOptions<CacheSettings> cacheSettings,
        TimeProvider timeProvider,
        ILogger<SourceFetcher> logger)
    {
        _cache = cache;
        _cacheSettings = cacheSettings.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<SourceResult> FetchAsync(IExternalApiClient client, string topic, CancellationToken ct)
    {
        if (!client.IsConfigured)
        {
            var notConfigured = new SourceStatus(client.Name, SourceState.NotConfigured, ItemCount: 0, DurationMs: 0, NotConfiguredError);

            return new SourceResult(notConfigured, []);
        }

        var cacheKey = (Source: client.Name, Topic: topic);
        var copy = _cache.Get<CachedItems>(cacheKey);

        if (copy is not null && IsYoungerThan(copy, _cacheSettings.FreshDuration))
        {
            return new SourceResult(
                new SourceStatus(client.Name, SourceState.Cached, copy.Items.Count, DurationMs: 0, Error: null),
                copy.Items);
        }

        var startedAt = _timeProvider.GetTimestamp();

        try
        {
            var items = await client.FetchAsync(topic, ct);
            var durationMs = ElapsedMs(startedAt);

            Store(cacheKey, items);

            return new SourceResult(
                new SourceStatus(client.Name, SourceState.Live, items.Count, durationMs, Error: null),
                items);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The caller gave up, which is not a failure of the source.
            throw;
        }
        catch (Exception exception)
        {
            var durationMs = ElapsedMs(startedAt);
            var error = DescribeError(exception);

            if (copy is not null && IsYoungerThan(copy, _cacheSettings.StaleDuration))
            {
                _logger.LogWarning(
                    exception,
                    "Source {Source} failed after {DurationMs} ms; serving its copy from {FetchedAt}",
                    client.Name,
                    durationMs,
                    copy.FetchedAt);

                return new SourceResult(
                    new SourceStatus(client.Name, SourceState.Stale, copy.Items.Count, durationMs, error),
                    copy.Items);
            }

            _logger.LogWarning(exception, "Source {Source} failed after {DurationMs} ms", client.Name, durationMs);

            return new SourceResult(
                new SourceStatus(client.Name, SourceState.Failed, ItemCount: 0, durationMs, error),
                []);
        }
    }

    // Measured with the injected clock: the memory cache's own expiry follows the real one.
    private bool IsYoungerThan(CachedItems copy, TimeSpan maxAge) =>
        _timeProvider.GetUtcNow() - copy.FetchedAt < maxAge;

    private void Store((string Source, string Topic) cacheKey, IReadOnlyList<AggregatedItem> items)
    {
        var copy = new CachedItems(items, _timeProvider.GetUtcNow());

        var entryOptions = new MemoryCacheEntryOptions
        {
            // A copy that is too old to serve even as a fallback can go.
            AbsoluteExpirationRelativeToNow = _cacheSettings.StaleDuration,

            // The cache's size limit counts entries, so every entry weighs 1.
            Size = 1
        };

        // When the cache is full, Set stores nothing and does not throw.
        _cache.Set(cacheKey, copy, entryOptions);
    }

    private long ElapsedMs(long startedAt) => (long)_timeProvider.GetElapsedTime(startedAt).TotalMilliseconds;

    // Fixed texts only, so no exception message, URL or key can end up in a response.
    private static string DescribeError(Exception exception) => exception switch
    {
        HttpRequestException { StatusCode: HttpStatusCode statusCode } => $"HTTP {(int)statusCode}",

        // Without a status code there was no response at all.
        HttpRequestException => "Network error",

        TimeoutRejectedException => "Timeout",

        // A cancellation that did not come from the caller means a timeout ran out.
        OperationCanceledException => "Timeout",

        BrokenCircuitException => "Circuit open",
        JsonException => "Invalid response",
        _ => "Unexpected error"
    };

    private record CachedItems(IReadOnlyList<AggregatedItem> Items, DateTimeOffset FetchedAt);
}
