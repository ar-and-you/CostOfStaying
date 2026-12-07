namespace CostOfStaying.Core.Services
{
    using System;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Applies a technical ingress policy using only authenticated session identity,
    /// match-scoped ActorId membership, and the command payload. It never reads Domain
    /// gameplay state or Core VitalityAccount state. Final gameplay authorization and
    /// mutation must occur together inside the Host's serialized Domain.Match boundary.
    /// All operations are single-writer/server-serialized; this type is not thread-safe.
    /// </summary>
    public sealed class MatchCommandAuthorizationService<TCommand> : IMatchCommandAuthorizationService<TCommand>
    {
        private readonly ISessionRegistry _sessions;
        private readonly IMatchMembershipRegistry _members;
        private readonly IMatchCommandAdmissionService<TCommand> _admission;
        private readonly IMatchCommandAuthorizationPolicy<TCommand> _policy;

        internal MatchCommandAuthorizationService(
            ISessionRegistry sessions,
            IMatchMembershipRegistry members,
            IMatchCommandAdmissionService<TCommand> admission,
            IMatchCommandAuthorizationPolicy<TCommand> policy)
        {
            _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            _members = members ?? throw new ArgumentNullException(nameof(members));
            _admission = admission ?? throw new ArgumentNullException(nameof(admission));
            _policy = policy ?? throw new ArgumentNullException(nameof(policy));

            if (!_members.MatchId.IsValid || _admission.MatchId != _members.MatchId)
                throw new ArgumentException("Membership and admission must use the same valid MatchId.");

            MatchId = _members.MatchId;
        }

        public MatchId MatchId { get; }

        /// <summary>
        /// Evaluates technical ingress policy before queue admission. Rejected decisions
        /// do not consume sequence or queue capacity.
        /// </summary>
        public Result TryAdmit(CommandEnvelope<TCommand> envelope)
        {
            if (!envelope.IsValid)
                return Result.Failure(CoreErrorCode.InvalidArgument);

            Result<MatchCommandAuthorizationContext<TCommand>> context =
                ResolveContext(envelope.SessionId, expectedActorId: null, envelope.ReceivedAt, envelope.Command);

            if (context.IsFailure)
                return Result.Failure(context.ErrorCode);

            Result authorization = EvaluatePolicy(context.Value);
            if (authorization.IsFailure)
                return authorization;

            return _admission.TryAdmit(envelope);
        }

        /// <summary>
        /// Rechecks technical identity and policy after dequeue. This is not a substitute
        /// for Domain gameplay authorization at the point of mutation.
        /// </summary>
        public Result<AuthenticatedCommand<TCommand>> TryTakeNext()
        {
            Result<AuthenticatedCommand<TCommand>> admitted = _admission.TryTakeNext();
            if (admitted.IsFailure)
                return admitted;

            Result<MatchCommandAuthorizationContext<TCommand>> context =
                ResolveContext(
                    admitted.Value.SessionId,
                    admitted.Value.ActorId,
                    admitted.Value.ReceivedAt,
                    admitted.Value.Command);

            if (context.IsFailure)
                return Result<AuthenticatedCommand<TCommand>>.Failure(context.ErrorCode);

            Result authorization = EvaluatePolicy(context.Value);
            if (authorization.IsFailure)
                return Result<AuthenticatedCommand<TCommand>>.Failure(authorization.ErrorCode);

            return admitted;
        }

        private Result<MatchCommandAuthorizationContext<TCommand>> ResolveContext(
            SessionId sessionId,
            ActorId? expectedActorId,
            ServerTick receivedAt,
            TCommand command)
        {
            Result<ISessionLifecycle> sessionLookup = _sessions.Get(sessionId);
            if (sessionLookup.IsFailure)
                return Result<MatchCommandAuthorizationContext<TCommand>>.Failure(sessionLookup.ErrorCode);

            ISessionLifecycle session = sessionLookup.Value;
            if (session.SessionId != sessionId ||
                session.State != SessionState.Authenticated ||
                !session.ActorId.HasValue ||
                !session.ActorId.Value.IsValid ||
                (expectedActorId.HasValue && session.ActorId.Value != expectedActorId.Value))
            {
                return Result<MatchCommandAuthorizationContext<TCommand>>.Failure(CoreErrorCode.Unauthorized);
            }

            if (!_members.Contains(session.ActorId.Value))
                return Result<MatchCommandAuthorizationContext<TCommand>>.Failure(CoreErrorCode.Unauthorized);

            try
            {
                return Result<MatchCommandAuthorizationContext<TCommand>>.Success(
                    new MatchCommandAuthorizationContext<TCommand>(
                        sessionId,
                        session.ActorId.Value,
                        MatchId,
                        receivedAt,
                        command));
            }
            catch (ArgumentException)
            {
                return Result<MatchCommandAuthorizationContext<TCommand>>.Failure(CoreErrorCode.InvalidState);
            }
        }

        private Result EvaluatePolicy(MatchCommandAuthorizationContext<TCommand> context)
        {
            Result result;
            try
            {
                result = _policy.Authorize(context);
            }
            catch (Exception)
            {
                return Result.Failure(CoreErrorCode.Unavailable);
            }

            if (result.IsSuccess)
                return Result.Success();

            return result.ErrorCode == CoreErrorCode.Uninitialized
                ? Result.Failure(CoreErrorCode.InvalidState)
                : result;
        }
    }
}
