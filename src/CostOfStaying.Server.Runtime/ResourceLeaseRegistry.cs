namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Owns one process-local resource lease per trusted lifecycle key.
    /// Hosts can use separate instances for SessionId and TransportConnectionId,
    /// acquiring before Core registration/binding and releasing after Core cleanup/detach.
    /// This class does not perform those Core transitions itself.
    /// </summary>
    public sealed class ResourceLeaseRegistry<TKey> : IDisposable
        where TKey : notnull
    {
        private readonly object _gate = new object();
        private readonly Dictionary<TKey, ServerResourceBudget.ResourceLease> _leases =
            new Dictionary<TKey, ServerResourceBudget.ResourceLease>();
        private readonly Func<ServerResourceBudget.ResourceLease?> _acquire;
        private bool _disposed;

        public ResourceLeaseRegistry(Func<ServerResourceBudget.ResourceLease?> acquire)
        {
            _acquire = acquire ?? throw new ArgumentNullException(nameof(acquire));
        }

        public int Count
        {
            get
            {
                lock (_gate)
                    return _leases.Count;
            }
        }

        public bool TryAcquire(TKey key)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            lock (_gate)
            {
                if (_disposed || _leases.ContainsKey(key))
                    return false;

                ServerResourceBudget.ResourceLease? lease = _acquire();
                if (lease is null)
                    return false;

                _leases.Add(key, lease);
                return true;
            }
        }

        public bool Release(TKey key)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            lock (_gate)
            {
                if (!_leases.Remove(key, out ServerResourceBudget.ResourceLease? lease))
                    return false;

                lease.Dispose();
                return true;
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                _disposed = true;
                foreach (ServerResourceBudget.ResourceLease lease in _leases.Values)
                    lease.Dispose();

                _leases.Clear();
            }
        }
    }
}
