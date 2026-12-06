namespace CostOfStaying.Core.Services
{
    using System;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Adds identity-only match membership validation to authenticated-session admission.
    /// No player account, vitality, lifecycle, or gameplay phase is available to this service.
    /// The wrapped admission service must share the same SessionRegistry instance.
    /// Single-writer/server-serialized; not thread-safe.
    /// </summary>
    public sealed class MatchCommandAdmissionService<TCommand> : IMatchCommandAdmissionService<TCommand>
    {
        private readonly ISessionRegistry _sessions;
        private readonly IMatchMembershipRegistry _members;
        private readonly ICommandAdmissionService<TCommand> _inner;

        internal MatchCommandAdmissionService(
            ISessionRegistry sessions,
            IMatchMembershipRegistry members,
            ICommandAdmissionService<TCommand> inner)
        {
            _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            _members = members ?? throw new ArgumentNullException(nameof(members));
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));

            if (!_members.MatchId.IsValid)
                throw new ArgumentException("Match membership registry must have a valid MatchId.", nameof(members));

            MatchId = _members.MatchId;
        }

        public MatchId MatchId { get; }

        /// <summary>Checks authenticated identity membership before sequence/replay and queue mutation.</summary>
        public Result TryAdmit(CommandEnvelope<TCommand> envelope)
        {
            if (!envelope.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            Result<ISessionLifecycle> lookup = _sessions.Get(envelope.SessionId);
            if (lookup.IsFailure)
                return Result.Failure(lookup.ErrorCode);
            if (!IsAuthenticatedBinding(lookup.Value, envelope.SessionId))
                return Result.Failure(CoreErrorCode.Unauthorized);

            Result membership = ValidateMembership(lookup.Value.ActorId!.Value);
            return membership.IsFailure ? membership : _inner.TryAdmit(envelope);
        }

        /// <summary>Rechecks identity membership after dequeue before gameplay handoff.</summary>
        public Result<AuthenticatedCommand<TCommand>> TryTakeNext()
        {
            Result<AuthenticatedCommand<TCommand>> admitted = _inner.TryTakeNext();
            if (admitted.IsFailure)
                return admitted;

            Result membership = ValidateMembership(admitted.Value.ActorId);
            return membership.IsFailure
                ? Result<AuthenticatedCommand<TCommand>>.Failure(membership.ErrorCode)
                : admitted;
        }

        private Result ValidateMembership(ActorId actorId)
        {
            return actorId.IsValid && _members.Contains(actorId)
                ? Result.Success()
                : Result.Failure(CoreErrorCode.Unauthorized);
        }

        private static bool IsAuthenticatedBinding(ISessionLifecycle session, SessionId expectedSessionId)
        {
            return session.SessionId == expectedSessionId &&
                session.State == SessionState.Authenticated &&
                session.ActorId.HasValue &&
                session.ActorId.Value.IsValid;
        }
    }
}
