namespace CostOfStaying.Server.Runtime
{
    using System;

    /// <summary>Explicit outcome of the transport-neutral command ingress gate.</summary>
    public enum CommandIngressResult : byte
    {
        Accepted = 0,
        MatchUnavailable = 1,
        FrameTooLarge = 2,
        DecodedPayloadTooLarge = 3,
        RateLimited = 4,
        RateLimitCapacityExceeded = 5,
        MailboxFull = 6,
        PendingCommandBudgetExceeded = 7,
        MailboxCompleted = 8
    }

    /// <summary>
    /// Applies post-authentication ingress guards before enqueueing a command.
    /// The caller must supply a trusted session key resolved by the host's
    /// authentication/authorization layer. Invoke frame validation before
    /// buffering and decoded-size validation during decompression at the transport.
    /// This component does not parse, authenticate, authorize, or deserialize payloads.
    /// </summary>
    public sealed class MatchCommandIngress<TMatchKey, TSessionKey, TMessage>
        where TMatchKey : notnull
        where TSessionKey : notnull
    {
        private readonly MatchMailboxRegistry<TMatchKey, TMessage> _mailboxes;
        private readonly IngressPayloadLimits _payloadLimits;
        private readonly SessionCommandRateLimiter<TSessionKey> _rateLimiter;

        public MatchCommandIngress(
            MatchMailboxRegistry<TMatchKey, TMessage> mailboxes,
            IngressPayloadLimits payloadLimits,
            SessionCommandRateLimiter<TSessionKey> rateLimiter)
        {
            _mailboxes = mailboxes ?? throw new ArgumentNullException(nameof(mailboxes));
            _payloadLimits = payloadLimits ?? throw new ArgumentNullException(nameof(payloadLimits));
            _rateLimiter = rateLimiter ?? throw new ArgumentNullException(nameof(rateLimiter));
        }

        public CommandIngressResult TryPost(
            TMatchKey matchKey,
            TSessionKey trustedSessionKey,
            int frameBytes,
            int decodedPayloadBytes,
            TMessage message,
            double tokenCost = 1)
        {
            if (matchKey is null)
                throw new ArgumentNullException(nameof(matchKey));
            if (trustedSessionKey is null)
                throw new ArgumentNullException(nameof(trustedSessionKey));
            if (message is null)
                throw new ArgumentNullException(nameof(message));

            if (!_mailboxes.TryGet(matchKey, out MatchMailbox<TMessage>? mailbox) || mailbox is null)
                return CommandIngressResult.MatchUnavailable;

            if (!_payloadLimits.AllowsFrameLength(frameBytes))
                return CommandIngressResult.FrameTooLarge;

            if (!_payloadLimits.AllowsDecodedPayloadLength(decodedPayloadBytes))
                return CommandIngressResult.DecodedPayloadTooLarge;

            RateLimitResult rateLimit = _rateLimiter.TryConsume(trustedSessionKey, tokenCost);
            if (rateLimit == RateLimitResult.RateLimited)
                return CommandIngressResult.RateLimited;
            if (rateLimit == RateLimitResult.CapacityExceeded)
                return CommandIngressResult.RateLimitCapacityExceeded;

            return mailbox.TryPost(message) switch
            {
                MailboxPostResult.Accepted => CommandIngressResult.Accepted,
                MailboxPostResult.Full => CommandIngressResult.MailboxFull,
                MailboxPostResult.ResourceLimit => CommandIngressResult.PendingCommandBudgetExceeded,
                MailboxPostResult.Completed => CommandIngressResult.MailboxCompleted,
                _ => throw new InvalidOperationException("Unknown mailbox post result.")
            };
        }
    }
}
