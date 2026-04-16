using System.Collections.Concurrent;

namespace NL2SQL.Infrastructure.Database;

/// <summary>
/// SEC-009: Sliding-window rate limiter that tracks query counts per client
/// to prevent abuse and DDoS-style resource exhaustion.
/// </summary>
public interface IRateLimiter
{
    /// <summary>
    /// Checks whether a client is within their permitted query rate.
    /// </summary>
    /// <param name="clientId">Unique client identifier (e.g. IP address).</param>
    /// <param name="queriesPerMinute">Maximum queries allowed per minute for this client.</param>
    /// <returns><c>true</c> if the request is permitted; <c>false</c> if rate-limited.</returns>
    bool Allow(string clientId, int queriesPerMinute);
}

/// <summary>
/// SEC-009: Default in-memory sliding-window rate limiter.
/// </summary>
public class SlidingWindowRateLimiter : IRateLimiter
{
    private readonly ConcurrentDictionary<string, SlidingWindow> _windows = new();

    /// <inheritdoc />
    public bool Allow(string clientId, int queriesPerMinute)
    {
        var window = _windows.GetOrAdd(clientId, _ => new SlidingWindow());

        var now = DateTimeOffset.UtcNow;
        var windowStart = now.AddMinutes(-1);

        // Prune old entries
        window.Prune(windowStart);

        if (window.Count >= queriesPerMinute)
            return false;

        window.Record(now);
        return true;
    }

    private sealed class SlidingWindow
    {
        private readonly object _lock = new();
        private readonly List<DateTimeOffset> _timestamps = new();

        public int Count
        {
            get { lock (_lock) return _timestamps.Count; }
        }

        public void Record(DateTimeOffset timestamp)
        {
            lock (_lock) _timestamps.Add(timestamp);
        }

        public void Prune(DateTimeOffset cutoff)
        {
            lock (_lock) _timestamps.RemoveAll(t => t < cutoff);
        }
    }
}
