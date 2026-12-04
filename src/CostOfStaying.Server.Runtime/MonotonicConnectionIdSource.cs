namespace CostOfStaying.Server.Runtime
{
    using System;

    /// <summary>
    /// Issues strictly increasing, non-zero unsigned identifiers.
    /// Register exactly one instance as a process-wide singleton and use it for every
    /// transport connection identity in that process. Wrap each returned value in the
    /// Core TransportConnectionId at the adapter boundary. This source is process-local;
    /// it does not persist or coordinate identifiers across server processes/restarts.
    /// </summary>
    public sealed class MonotonicConnectionIdSource
    {
        private readonly object _gate = new object();
        private ulong _lastIssued;

        public MonotonicConnectionIdSource(ulong lastIssued = 0)
        {
            _lastIssued = lastIssued;
        }

        public bool TryIssue(out ulong value)
        {
            lock (_gate)
            {
                if (_lastIssued == ulong.MaxValue)
                {
                    value = 0;
                    return false;
                }

                value = ++_lastIssued;
                return true;
            }
        }

        public ulong LastIssued
        {
            get
            {
                lock (_gate)
                    return _lastIssued;
            }
        }
    }
}
