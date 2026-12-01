namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Threading;
    

    /// <summary>
    /// Process-local hard limits for aggregate runtime resources.
    /// Every successful acquisition must be disposed when its resource is released.
    /// This budget does not replace per-match limits, rate limiting, payload limits,
    /// or durable coordination across multiple server processes.
    /// </summary>
    public sealed class ServerResourceBudget
    {
        private readonly object _gate = new object();
        private int _activeConnections;
        private int _activeSessions;
        private int _activeMatches;
        private int _pendingCommands;

        public ServerResourceBudget(
            int maximumConnections,
            int maximumSessions,
            int maximumMatches,
            int maximumPendingCommands)
        {
            ValidateLimit(maximumConnections, nameof(maximumConnections));
            ValidateLimit(maximumSessions, nameof(maximumSessions));
            ValidateLimit(maximumMatches, nameof(maximumMatches));
            ValidateLimit(maximumPendingCommands, nameof(maximumPendingCommands));

            MaximumConnections = maximumConnections;
            MaximumSessions = maximumSessions;
            MaximumMatches = maximumMatches;
            MaximumPendingCommands = maximumPendingCommands;
        }

        public int MaximumConnections { get; }
        public int MaximumSessions { get; }
        public int MaximumMatches { get; }
        public int MaximumPendingCommands { get; }

        public int ActiveConnections
        {
            get { lock (_gate) return _activeConnections; }
        }

        public int ActiveSessions
        {
            get { lock (_gate) return _activeSessions; }
        }

        public int ActiveMatches
        {
            get { lock (_gate) return _activeMatches; }
        }

        public int PendingCommands
        {
            get { lock (_gate) return _pendingCommands; }
        }

        public bool TryAcquireConnection(out ResourceLease? lease) =>
            TryAcquire(ResourceKind.Connection, out lease);

        public bool TryAcquireSession(out ResourceLease? lease) =>
            TryAcquire(ResourceKind.Session, out lease);

        public bool TryAcquireMatch(out ResourceLease? lease) =>
            TryAcquire(ResourceKind.Match, out lease);

        public bool TryAcquirePendingCommand(out ResourceLease? lease) =>
            TryAcquire(ResourceKind.PendingCommand, out lease);

        private bool TryAcquire(ResourceKind kind, out ResourceLease? lease)
        {
            lock (_gate)
            {
                ref int current = ref GetCounter(kind);
                int maximum = GetMaximum(kind);
                if (current >= maximum)
                {
                    lease = null;
                    return false;
                }

                current++;
                lease = new ResourceLease(this, kind);
                return true;
            }
        }

        private void Release(ResourceKind kind)
        {
            lock (_gate)
            {
                ref int current = ref GetCounter(kind);
                if (current <= 0)
                    throw new InvalidOperationException("Resource budget lease accounting underflow.");

                current--;
            }
        }

        private ref int GetCounter(ResourceKind kind)
        {
            switch (kind)
            {
                case ResourceKind.Connection:
                    return ref _activeConnections;
                case ResourceKind.Session:
                    return ref _activeSessions;
                case ResourceKind.Match:
                    return ref _activeMatches;
                case ResourceKind.PendingCommand:
                    return ref _pendingCommands;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private int GetMaximum(ResourceKind kind)
        {
            switch (kind)
            {
                case ResourceKind.Connection:
                    return MaximumConnections;
                case ResourceKind.Session:
                    return MaximumSessions;
                case ResourceKind.Match:
                    return MaximumMatches;
                case ResourceKind.PendingCommand:
                    return MaximumPendingCommands;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static void ValidateLimit(int value, string parameterName)
        {
            if (value <= 0)
                throw new ArgumentOutOfRangeException(parameterName, "Resource limits must be positive.");
        }

        internal enum ResourceKind : byte
        {
            Connection,
            Session,
            Match,
            PendingCommand
        }

        /// <summary>An idempotent reservation that releases one budget slot on disposal.</summary>
        public sealed class ResourceLease : IDisposable
        {
            private ServerResourceBudget? _owner;
            private readonly ResourceKind _kind;

            internal ResourceLease(ServerResourceBudget owner, ResourceKind kind)
            {
                _owner = owner;
                _kind = kind;
            }

            public void Dispose()
            {
                ServerResourceBudget? owner = Interlocked.Exchange(ref _owner, null);
                owner?.Release(_kind);
            }
        }
    }
}
