namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Bounds active match mailboxes and guarantees one registered mailbox per key.
    /// Retiring mailboxes remain counted until their accepted work has drained.
    /// When supplied, the process-wide budget lease is held for the complete mailbox
    /// lifetime and released only after the consumer has stopped.
    /// </summary>
    public sealed class MatchMailboxRegistry<TKey, TMessage>
        where TKey : notnull
    {
        private readonly object _gate = new object();
        private readonly Dictionary<TKey, RegisteredMailbox> _mailboxes =
            new Dictionary<TKey, RegisteredMailbox>();
        private readonly int _mailboxCapacity;
        private readonly ServerResourceBudget? _resourceBudget;

        public MatchMailboxRegistry(
            int maximumActiveMatches,
            int mailboxCapacity,
            ServerResourceBudget? resourceBudget = null)
        {
            if (maximumActiveMatches <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumActiveMatches), "Maximum active matches must be positive.");
            if (mailboxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(mailboxCapacity), "Mailbox capacity must be positive.");

            MaximumActiveMatches = maximumActiveMatches;
            _mailboxCapacity = mailboxCapacity;
            _resourceBudget = resourceBudget;
        }

        public int MaximumActiveMatches { get; }

        /// <summary>Includes mailboxes which are completing but have not drained yet.</summary>
        public int Count
        {
            get
            {
                lock (_gate)
                    return _mailboxes.Count;
            }
        }

        public bool TryCreate(TKey key, out MatchMailbox<TMessage>? mailbox)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            lock (_gate)
            {
                if (_mailboxes.ContainsKey(key) || _mailboxes.Count >= MaximumActiveMatches)
                {
                    mailbox = null;
                    return false;
                }

                ServerResourceBudget.ResourceLease? lease = null;
                if (_resourceBudget is not null &&
                    !_resourceBudget.TryAcquireMatch(out lease))
                {
                    mailbox = null;
                    return false;
                }

                try
                {
                    mailbox = new MatchMailbox<TMessage>(_mailboxCapacity, _resourceBudget);
                    _mailboxes.Add(key, new RegisteredMailbox(mailbox, lease));
                    return true;
                }
                catch
                {
                    lease?.Dispose();
                    throw;
                }
            }
        }

        public bool TryGet(TKey key, out MatchMailbox<TMessage>? mailbox)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            lock (_gate)
            {
                if (_mailboxes.TryGetValue(key, out RegisteredMailbox? registered))
                {
                    mailbox = registered.Mailbox;
                    return true;
                }

                mailbox = null;
                return false;
            }
        }

        /// <summary>
        /// Requests retirement without waiting for the consumer to stop. This is safe
        /// to call from the mailbox's own handler: accepted work drains after that
        /// handler returns, then the registry releases the key and capacity.
        /// </summary>
        public bool TryRetire(TKey key)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            RegisteredMailbox registered;
            lock (_gate)
            {
                if (!_mailboxes.TryGetValue(key, out registered!))
                    return false;

                if (!registered.Mailbox.IsConsumerStarted)
                    return false;

                registered.Mailbox.Complete();
            }

            _ = RemoveAfterConsumerStoppedAsync(key, registered);
            return true;
        }

        /// <summary>
        /// Completes and removes a mailbox only after its consumer has started and
        /// all previously accepted messages have drained. Do not await this method
        /// from that mailbox's own handler; use <see cref="TryRetire"/> instead.
        /// The key and its process-wide match lease remain reserved while draining.
        /// </summary>
        public async Task<bool> TryRemoveAsync(TKey key, CancellationToken cancellationToken = default)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            RegisteredMailbox registered;
            lock (_gate)
            {
                if (!_mailboxes.TryGetValue(key, out registered!))
                    return false;

                if (!registered.Mailbox.IsConsumerStarted)
                    return false;

                registered.Mailbox.Complete();
            }

            // Cleanup must outlive cancellation of the caller's wait. Otherwise the
            // completed mailbox and its match lease remain registered indefinitely.
            Task<bool> cleanup = RemoveAfterConsumerStoppedAsync(key, registered);
            return await cleanup.WaitAsync(cancellationToken).ConfigureAwait(false);
        }

        private async Task<bool> RemoveAfterConsumerStoppedAsync(TKey key, RegisteredMailbox registered)
        {
            await registered.Mailbox.ConsumerStopped.ConfigureAwait(false);
            return RemoveMailbox(key, registered);
        }

        private bool RemoveMailbox(TKey key, RegisteredMailbox registered)
        {
            lock (_gate)
            {
                if (!_mailboxes.TryGetValue(key, out RegisteredMailbox? current) ||
                    !ReferenceEquals(current, registered))
                {
                    return false;
                }

                _mailboxes.Remove(key);
                registered.MatchLease?.Dispose();
                return true;
            }
        }

        private sealed class RegisteredMailbox
        {
            public RegisteredMailbox(
                MatchMailbox<TMessage> mailbox,
                ServerResourceBudget.ResourceLease? matchLease)
            {
                Mailbox = mailbox;
                MatchLease = matchLease;
            }

            public MatchMailbox<TMessage> Mailbox { get; }

            public ServerResourceBudget.ResourceLease? MatchLease { get; }
        }
    }
}
