namespace CostOfStaying.Core.Domain
{
    using System;

    /// <summary>
    /// Immutable technical ingress facts resolved by Core. This context deliberately
    /// contains no gameplay phase, player lifecycle, role, vitality, or gameplay eligibility.
    /// The Host must make the final Domain decision inside the match's serialized execution boundary.
    /// </summary>
    public readonly struct MatchCommandAuthorizationContext<TCommand>
    {
        public MatchCommandAuthorizationContext(
            SessionId sessionId,
            ActorId actorId,
            MatchId matchId,
            ServerTick receivedAt,
            TCommand command)
        {
            if (!sessionId.IsValid)
                throw new ArgumentException("Session identity must be non-zero.", nameof(sessionId));
            if (!actorId.IsValid)
                throw new ArgumentException("Actor identity must be non-zero.", nameof(actorId));
            if (!matchId.IsValid)
                throw new ArgumentException("Match identity must be non-zero.", nameof(matchId));
            if (command is null)
                throw new ArgumentNullException(nameof(command));

            SessionId = sessionId;
            ActorId = actorId;
            MatchId = matchId;
            ReceivedAt = receivedAt;
            Command = command;
        }

        public SessionId SessionId { get; }
        public ActorId ActorId { get; }
        public MatchId MatchId { get; }
        public ServerTick ReceivedAt { get; }
        public TCommand Command { get; }

        public bool IsValid =>
            SessionId.IsValid &&
            ActorId.IsValid &&
            MatchId.IsValid &&
            Command is not null;
    }
}
