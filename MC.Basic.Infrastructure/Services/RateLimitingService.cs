using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace MC.Basic.Infrastructure.Services
{
    public interface IRateLimitingService
    {
        Task<T> ExecuteWithRetryAsync<T>(string platform, Func<Task<T>> operation, int maxRetries = 3);
        Task<bool> CanMakeRequestAsync(string platform);
        void RecordRequest(string platform, bool wasSuccessful, int? rateLimitRemaining = null);
        void RecordRateLimit(string platform, TimeSpan retryAfter);
    }

    public class RateLimitingService : IRateLimitingService
    {
        private readonly ILogger<RateLimitingService> _logger;
        private readonly ConcurrentDictionary<string, PlatformRateLimit> _rateLimits = new();
        private readonly ConcurrentDictionary<string, RequestHistory> _requestHistory = new();

        public RateLimitingService(ILogger<RateLimitingService> logger)
        {
            _logger = logger;
        }

        public async Task<T> ExecuteWithRetryAsync<T>(string platform, Func<Task<T>> operation, int maxRetries = 3)
        {
            var attempt = 0;
            Exception? lastException = null;

            while (attempt <= maxRetries)
            {
                try
                {
                    // Check if we can make a request
                    if (!await CanMakeRequestAsync(platform))
                    {
                        var rateLimit = _rateLimits.GetValueOrDefault(platform);
                        if (rateLimit != null)
                        {
                            var waitTime = rateLimit.ResetTime - DateTime.UtcNow;
                            if (waitTime > TimeSpan.Zero)
                            {
                                _logger.LogWarning("Rate limit exceeded for {Platform}. Waiting {WaitTime} seconds", 
                                    platform, waitTime.TotalSeconds);
                                await Task.Delay(waitTime);
                            }
                        }
                    }

                    var result = await operation();
                    RecordRequest(platform, true);
                    return result;
                }
                catch (HttpRequestException ex) when (IsRateLimitException(ex))
                {
                    lastException = ex;
                    attempt++;

                    var backoffDelay = CalculateExponentialBackoff(attempt);
                    _logger.LogWarning("Rate limit hit for {Platform} on attempt {Attempt}. Backing off for {Delay}ms", 
                        platform, attempt, backoffDelay.TotalMilliseconds);

                    RecordRequest(platform, false);
                    
                    if (attempt <= maxRetries)
                    {
                        await Task.Delay(backoffDelay);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Non-retryable error for {Platform} on attempt {Attempt}", platform, attempt);
                    RecordRequest(platform, false);
                    throw;
                }
            }

            throw new InvalidOperationException($"Max retries ({maxRetries}) exceeded for platform {platform}", lastException);
        }

        public async Task<bool> CanMakeRequestAsync(string platform)
        {
            var rateLimit = _rateLimits.GetValueOrDefault(platform);
            if (rateLimit == null)
            {
                return true;
            }

            // Check if rate limit has reset
            if (DateTime.UtcNow >= rateLimit.ResetTime)
            {
                _rateLimits.TryRemove(platform, out _);
                return true;
            }

            // Check if we have remaining requests
            return rateLimit.RemainingRequests > 0;
        }

        public void RecordRequest(string platform, bool wasSuccessful, int? rateLimitRemaining = null)
        {
            var history = _requestHistory.GetOrAdd(platform, _ => new RequestHistory());
            
            lock (history)
            {
                history.TotalRequests++;
                if (wasSuccessful)
                {
                    history.SuccessfulRequests++;
                }
                else
                {
                    history.FailedRequests++;
                }
                history.LastRequestTime = DateTime.UtcNow;

                // Update rate limit info if provided
                if (rateLimitRemaining.HasValue)
                {
                    var rateLimit = _rateLimits.GetOrAdd(platform, _ => new PlatformRateLimit());
                    rateLimit.RemainingRequests = rateLimitRemaining.Value;
                }
            }
        }

        public void RecordRateLimit(string platform, TimeSpan retryAfter)
        {
            var rateLimit = _rateLimits.GetOrAdd(platform, _ => new PlatformRateLimit());
            rateLimit.ResetTime = DateTime.UtcNow.Add(retryAfter);
            rateLimit.RemainingRequests = 0;

            _logger.LogWarning("Rate limit recorded for {Platform}. Reset time: {ResetTime}", 
                platform, rateLimit.ResetTime);
        }

        private static bool IsRateLimitException(HttpRequestException ex)
        {
            return ex.Message.Contains("429") || 
                   ex.Message.Contains("rate limit") || 
                   ex.Message.Contains("too many requests") ||
                   ex.Message.Contains("quota exceeded");
        }

        private static TimeSpan CalculateExponentialBackoff(int attempt)
        {
            // Exponential backoff with jitter: base delay * 2^attempt + random jitter
            var baseDelay = TimeSpan.FromSeconds(1);
            var exponentialDelay = TimeSpan.FromMilliseconds(baseDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
            
            // Add jitter (±25% of the delay)
            var jitter = Random.Shared.NextDouble() * 0.5 - 0.25; // -0.25 to +0.25
            var jitteredDelay = TimeSpan.FromMilliseconds(exponentialDelay.TotalMilliseconds * (1 + jitter));
            
            // Cap at 30 seconds
            return jitteredDelay > TimeSpan.FromSeconds(30) ? TimeSpan.FromSeconds(30) : jitteredDelay;
        }

        public Dictionary<string, object> GetRateLimitStatus()
        {
            var status = new Dictionary<string, object>();

            foreach (var kvp in _rateLimits)
            {
                var platform = kvp.Key;
                var rateLimit = kvp.Value;
                var history = _requestHistory.GetValueOrDefault(platform);

                status[platform] = new
                {
                    RemainingRequests = rateLimit.RemainingRequests,
                    ResetTime = rateLimit.ResetTime,
                    IsRateLimited = DateTime.UtcNow < rateLimit.ResetTime && rateLimit.RemainingRequests <= 0,
                    History = history != null ? new
                    {
                        TotalRequests = history.TotalRequests,
                        SuccessfulRequests = history.SuccessfulRequests,
                        FailedRequests = history.FailedRequests,
                        LastRequestTime = history.LastRequestTime,
                        SuccessRate = history.TotalRequests > 0 ? 
                            Math.Round((double)history.SuccessfulRequests / history.TotalRequests * 100, 2) : 0
                    } : null
                };
            }

            return status;
        }
    }

    public class PlatformRateLimit
    {
        public int RemainingRequests { get; set; } = int.MaxValue;
        public DateTime ResetTime { get; set; } = DateTime.MinValue;
    }

    public class RequestHistory
    {
        public int TotalRequests { get; set; }
        public int SuccessfulRequests { get; set; }
        public int FailedRequests { get; set; }
        public DateTime LastRequestTime { get; set; }
    }

    // Platform-specific rate limit configurations
    public static class PlatformRateLimits
    {
        public static readonly Dictionary<string, RateLimitConfig> Configs = new()
        {
            ["facebook"] = new RateLimitConfig
            {
                RequestsPerHour = 200,
                BurstLimit = 25,
                WindowSize = TimeSpan.FromHours(1)
            },
            ["instagram"] = new RateLimitConfig
            {
                RequestsPerHour = 200,
                BurstLimit = 25,
                WindowSize = TimeSpan.FromHours(1)
            },
            ["youtube"] = new RateLimitConfig
            {
                RequestsPerHour = 10000, // YouTube has higher limits but quota-based
                BurstLimit = 100,
                WindowSize = TimeSpan.FromHours(1)
            },
            ["linkedin"] = new RateLimitConfig
            {
                RequestsPerHour = 500,
                BurstLimit = 50,
                WindowSize = TimeSpan.FromHours(1)
            },
            ["pinterest"] = new RateLimitConfig
            {
                RequestsPerHour = 1000,
                BurstLimit = 100,
                WindowSize = TimeSpan.FromHours(1)
            }
        };
    }

    public class RateLimitConfig
    {
        public int RequestsPerHour { get; set; }
        public int BurstLimit { get; set; }
        public TimeSpan WindowSize { get; set; }
    }
}
