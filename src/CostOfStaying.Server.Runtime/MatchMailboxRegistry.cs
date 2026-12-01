namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Bounds active match mailboxes and guarantees one registered mailbox per key.
    /// Retiring mailboxes remain counted until their accepted work has drained.
    /// </summary>
    public sealed class MatchMailboxRegistry<TKey, TMessage>
        where TKey : notnull
    {
        private readonly object _gate = new object();
        private readonly Dictionary<TKey, MatchMailbox<TMessage>> _mailboxes =
            new Dictionary<TKey, MatchMailbox<TMessage>>();
        private readonly int _mailboxCapacity;

        public MatchMailboxRegistry(int maximumActiveMatches, int mailboxCapacity)
        {
            if (maximumActiveMatches <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumActiveMatches), "Maximum active matches must be positive.");
            if (mailboxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(mailboxCapacity), "Mailbox capacity must be positive.");

            MaximumActiveMatches = maximumActiveMatches;
            _mailboxCapacity = mailboxCapacity;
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

                mailbox = new MatchMailbox<TMessage>(_mailboxCapacity);
                _mailboxes.Add(key, mailbox);
                return true;
            }
        }

        public bool TryGet(TKey key, out MatchMailbox<TMessage>? mailbox)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            lock (_gate)
                return _mailboxes.TryGetValue(key, out mailbox);
        }

        /// <summary>
        /// Completes and removes a mailbox only after its consumer has started and
        /// all previously accepted messages have drained. The key continues to occupy
        /// capacity while draining, preventing overlapping owners for the same match.
        /// </summary>
        public async Task<bool> TryRemoveAsync(TKey key, CancellationToken cancellationToken = default)
        {
            if (key is null)
                throw new ArgumentNullException(nameof(key));

            MatchMailbox<TMessage> mailbox;
            lock (_gate)
            {
                if (!_mailboxes.TryGetValue(key, out mailbox!))
                    return false;

                if (!mailbox.IsConsumerStarted)
                    return false;

                mailbox.Complete();
            }

            await mailbox.ConsumerStopped.WaitAsync(cancellationToken).ConfigureAwait(false);

            lock (_gate)
            {
                if (!_mailboxes.TryGetValue(key, out MatchMailbox<TMessage>? current) ||
                    !ReferenceEquals(current, mailbox))
                {
                    return false;
                }

                _mailboxes.Remove(key);
                return true;
            }
        }
    }
}
