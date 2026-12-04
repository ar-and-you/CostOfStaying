namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Collections.Generic;

    /// <summary>Outcome of consuming a session's command-rate budget.</summary>
    public enum RateLimitResult : byte
    {
        Allowed = 0,
        RateLimited = 1,
        CapacityExceeded = 2
    }

    /// <summary>
    /// Bounded process-local token buckets keyed by trusted server-side session identity.
    /// The host must call RemoveSession when the session is permanently closed.
    /// Unknown identities fail closed when the tracking capacity is exhausted.
    /// </summary>
    public sealed class SessionCommandRateLimiter<TSessionKey>
        where TSessionKey : notnull
    {
        private readonly object _gate = new object();
        private readonly Dictionary<TSessionKey, TokenBucket> _buckets =
            new Dictionary<TSessionKey, TokenBucket>();
        private readonly TimeProvider _timeProvider;
        private readonly double _bucketCapacity;
        private readonly double _tokensPerSecond;

        public SessionCommandRateLimiter(
            int maximumTrackedSessions,
            double bucketCapacity,
            double tokensPerSecond,
            TimeProvider? timeProvider = null)
        {
            if (maximumTrackedSessions <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumTrackedSessions), "Tracked-session capacity must be positive.");
            if (double.IsNaN(bucketCapacity) || double.IsInfinity(bucketCapacity) || bucketCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(bucketCapacity), "Token bucket capacity must be finite and positive.");
            if (double.IsNaN(tokensPerSecond) || double.IsInfinity(tokensPerSecond) || tokensPerSecond <= 0)
                throw new ArgumentOutOfRangeException(nameof(tokensPerSecond), "Token refill rate must be finite and positive.");

            MaximumTrackedSessions = maximumTrackedSessions;
            _bucketCapacity = bucketCapacity;
            _tokensPerSecond = tokensPerSecond;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public int MaximumTrackedSessions { get; }

        public int TrackedSessionCount
        {
            get
            {
                lock (_gate)
                    return _buckets.Count;
            }
        }

        public RateLimitResult TryConsume(TSessionKey sessionKey, double cost = 1)
        {
            if (sessionKey is null)
                throw new ArgumentNullException(nameof(sessionKey));
            if (double.IsNaN(cost) || double.IsInfinity(cost) || cost <= 0 || cost > _bucketCapacity)
                throw new ArgumentOutOfRangeException(nameof(cost), "Token cost must be finite, positive, and no greater than bucket capacity.");

            lock (_gate)
            {
                long now = _timeProvider.GetTimestamp();
                if (!_buckets.TryGetValue(sessionKey, out TokenBucket? bucket))
                {
                    if (_buckets.Count >= MaximumTrackedSessions)
                        return RateLimitResult.CapacityExceeded;

                    bucket = new TokenBucket(_bucketCapacity, now);
                    _buckets.Add(sessionKey, bucket);
                }
                else
                {
                    TimeSpan elapsed = _timeProvider.GetElapsedTime(bucket.LastTimestamp, now);
                    if (elapsed > TimeSpan.Zero)
                    {
                        bucket.Tokens = Math.Min(
                            _bucketCapacity,
                            bucket.Tokens + (elapsed.TotalSeconds * _tokensPerSecond));
                        bucket.LastTimestamp = now;
                    }
                }

                if (bucket.Tokens < cost)
                    return RateLimitResult.RateLimited;

                bucket.Tokens -= cost;
                return RateLimitResult.Allowed;
            }
        }

        public bool RemoveSession(TSessionKey sessionKey)
        {
            if (sessionKey is null)
                throw new ArgumentNullException(nameof(sessionKey));

            lock (_gate)
                return _buckets.Remove(sessionKey);
        }

        private sealed class TokenBucket
        {
            public TokenBucket(double tokens, long lastTimestamp)
            {
                Tokens = tokens;
                LastTimestamp = lastTimestamp;
            }

            public double Tokens { get; set; }

            public long LastTimestamp { get; set; }
        }
    }
}
