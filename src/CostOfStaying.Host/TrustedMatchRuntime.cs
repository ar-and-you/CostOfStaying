namespace CostOfStaying.Host
{
    using System;
    using System.Runtime.ExceptionServices;
    using System.Threading;
    using System.Threading.Tasks;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using CostOfStaying.Domain;
    using CostOfStaying.Server.Runtime;
    using DomainMatch = CostOfStaying.Domain.Match;
    using DomainPlayer = CostOfStaying.Domain.Player;

    /// <summary>Lifecycle state of one Host-owned, serialized Domain match runtime.</summary>
    public enum TrustedMatchRuntimeState : byte
    {
        Created = 0,
        Running = 1,
        Stopping = 2,
        Stopped = 3,
        Faulted = 4
    }

    /// <summary>
    /// Signals that a command was accepted into the mailbox but was not executed because
    /// the single consumer stopped after cancellation or an earlier unhandled failure.
    /// The inner exception describes the consumer termination reason, not command outcome.
    /// </summary>
    public sealed class MatchOperationAbandonedException : Exception
    {
        public MatchOperationAbandonedException(Exception reason)
            : base("The accepted match operation was abandoned before execution.", reason ?? throw new ArgumentNullException(nameof(reason)))
        {
        }
    }

    /// <summary>
    /// Owns one Domain.Match and its bounded single-consumer mailbox. The aggregate is
    /// created internally and is never returned to callers. All player registration,
    /// start, tick, and actor-scoped operations are serialized through the mailbox.
    ///
    /// Operation delegates are trusted Host code only; never construct them from client
    /// input. Delegates must be synchronous, bounded, perform no I/O, and use Domain
    /// methods rather than mutating public collections directly. An unhandled operation
    /// exception faults this runtime and abandons queued work; no rollback is implied.
    /// </summary>
    public sealed class TrustedMatchRuntime : IAsyncDisposable
    {
        private readonly object _stateGate = new object();
        private readonly object _runtimeToken = new object();
        private readonly MatchId _coreMatchId;
        private readonly Guid _domainMatchId;
        private readonly IdentityMappingRegistry _identityMappings;
        private readonly IIdentityMappingOwner _identityMappingOwner;
        private readonly IMatchMembershipRegistry _membership;
        private readonly IMatchMembershipOwner _membershipOwner;
        private readonly DomainMatch _domainMatch;
        private readonly int _maxPlayers;
        private readonly MatchMailbox<WorkItem> _mailbox;
        private ServerResourceBudget.ResourceLease? _matchLease;
        private Task? _consumerTask;
        private TrustedMatchRuntimeState _state = TrustedMatchRuntimeState.Created;
        private Exception? _fault;
        private int _cleanupStarted;

        public TrustedMatchRuntime(
            MatchId coreMatchId,
            Guid domainMatchId,
            MatchConfig config,
            IMatchClock clock,
            IMatchMembershipRegistry membership,
            IdentityMappingRegistry identityMappings,
            int mailboxCapacity,
            double maximumFrameDeltaSignalSeconds,
            ServerResourceBudget? resourceBudget = null)
        {
            if (!coreMatchId.IsValid)
                throw new ArgumentException("Core match identity must be non-zero.", nameof(coreMatchId));
            if (domainMatchId == Guid.Empty)
                throw new ArgumentException("Domain match identity must not be empty.", nameof(domainMatchId));
            ArgumentNullException.ThrowIfNull(membership);
            ArgumentNullException.ThrowIfNull(identityMappings);
            if (membership.MatchId != coreMatchId)
                throw new ArgumentException("Membership registry must belong to the Core match.", nameof(membership));
            if (membership.Count != 0)
                throw new ArgumentException("A trusted runtime requires an empty, exclusively owned membership registry.", nameof(membership));
            if (!(membership is MatchPlayerRegistry ownedMembership))
                throw new ArgumentException("Membership registry must be the canonical CoreComposition registry.", nameof(membership));
            if (!double.IsFinite(maximumFrameDeltaSignalSeconds) || maximumFrameDeltaSignalSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumFrameDeltaSignalSeconds), "Maximum tick delta must be finite and positive.");

            _domainMatch = new DomainMatch(domainMatchId, config, clock);
            MaximumFrameDeltaSignalSeconds = maximumFrameDeltaSignalSeconds;
            _maxPlayers = _domainMatch.Config.PlayerCount;
            _mailbox = new MatchMailbox<WorkItem>(mailboxCapacity, resourceBudget);
            if (resourceBudget is not null && !resourceBudget.TryAcquireMatch(out _matchLease))
                throw new InvalidOperationException("The process-wide active-match resource limit has been reached.");

            IMatchMembershipOwner? membershipOwner = null;
            IIdentityMappingOwner? identityMappingOwner = null;
            try
            {
                if (!ownedMembership.TryAcquireOwner(out membershipOwner) || membershipOwner is null)
                    throw new InvalidOperationException("The membership registry is already owned or is no longer empty.");
                if (!identityMappings.TryAcquireOwner(coreMatchId, domainMatchId, out identityMappingOwner) ||
                    identityMappingOwner is null)
                    throw new InvalidOperationException("The Core or Domain match identity is already mapped or exclusively owned.");

                identityMappingOwner.RegisterMatch();
            }
            catch
            {
                identityMappingOwner?.Dispose();
                membershipOwner?.Dispose();
                Interlocked.Exchange(ref _matchLease, null)?.Dispose();
                throw;
            }

            _coreMatchId = coreMatchId;
            _domainMatchId = domainMatchId;
            _membership = membership;
            _membershipOwner = membershipOwner;
            _identityMappings = identityMappings;
            _identityMappingOwner = identityMappingOwner;
        }

        /// <summary>The Core-side identity of this runtime.</summary>
        public MatchId CoreMatchId => _coreMatchId;

        /// <summary>The Domain aggregate identity of this runtime.</summary>
        public Guid DomainMatchId => _domainMatchId;

        /// <summary>Maximum caller-supplied frame-delta signal accepted by this runtime; it does not cap elapsed monotonic clock time.</summary>
        public double MaximumFrameDeltaSignalSeconds { get; }

        /// <summary>Current lifecycle state. Faulted runtimes never accept more work.</summary>
        public TrustedMatchRuntimeState State
        {
            get { lock (_stateGate) return _state; }
        }

        /// <summary>The unhandled consumer exception, if this runtime faulted.</summary>
        public Exception? Fault
        {
            get { lock (_stateGate) return _fault; }
        }

        /// <summary>
        /// Starts the sole mailbox consumer. The returned task completes when the runtime
        /// stops and faults if an operation throws unexpectedly. A runtime cannot restart.
        /// </summary>
        public Task RunAsync(CancellationToken cancellationToken = default)
        {
            lock (_stateGate)
            {
                if (_state != TrustedMatchRuntimeState.Created)
                    throw new InvalidOperationException("A trusted match runtime can be started exactly once.");

                _state = TrustedMatchRuntimeState.Running;
                _consumerTask = RunConsumerAsync(cancellationToken);
                return _consumerTask;
            }
        }

        /// <summary>
        /// Adds a Domain player and its Core ActorId membership/mapping as one serialized
        /// Host operation. Expected validation failures return a failed Result; unexpected
        /// exceptions fault-stop the runtime after compensating technical registrations.
        /// </summary>
        public MailboxPostResult TryAddPlayer(
            ActorId actorId,
            Guid domainPlayerId,
            out Task<Result<Guid>>? completion)
        {
            if (!actorId.IsValid)
                throw new ArgumentException("Actor identity must be non-zero.", nameof(actorId));
            if (domainPlayerId == Guid.Empty)
                throw new ArgumentException("Domain player identity must not be empty.", nameof(domainPlayerId));

            return TryPost(
                match => AddPlayer(match, actorId, domainPlayerId),
                out completion);
        }

        /// <summary>Starts the Domain match through the serialized execution boundary.</summary>
        public MailboxPostResult TryStartMatch(out Task<Result>? completion)
        {
            return TryPost(
                match =>
                {
                    if ((match.State != MatchState.Created && match.State != MatchState.Waiting) ||
                        match.Players.Count == 0)
                        return Result.Failure(CoreErrorCode.InvalidState);

                    match.Start();
                    return Result.Success();
                },
                out completion);
        }

        /// <summary>
        /// Advances Domain simulation through the same queue used by gameplay operations.
        /// The host must provide a finite frame-delta signal derived from its monotonic clock;
        /// this input bound does not clamp the elapsed time read by Domain from that clock.
        /// </summary>
        public MailboxPostResult TryTick(double deltaSeconds, out Task<Result>? completion)
        {
            if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0 || deltaSeconds > MaximumFrameDeltaSignalSeconds)
                throw new ArgumentOutOfRangeException(
                    nameof(deltaSeconds),
                    $"Frame delta signal must be finite, positive, and no greater than {MaximumFrameDeltaSignalSeconds} seconds.");

            return TryPost(
                match =>
                {
                    match.Tick(deltaSeconds);
                    return Result.Success();
                },
                out completion);
        }

        /// <summary>
        /// Runs trusted Host code for an authenticated ActorId. Membership, match-scoped
        /// identity mapping, and Domain player existence are rechecked inside the mailbox.
        /// The operation must perform final gameplay validation in Domain and return a
        /// Result rather than throwing for expected gameplay rejection.
        /// </summary>
        public MailboxPostResult TryExecuteForActor<T>(
            ActorId actorId,
            Func<DomainMatch, DomainPlayer, Result<T>> operation,
            out Task<Result<T>>? completion)
        {
            if (!actorId.IsValid)
                throw new ArgumentException("Actor identity must be non-zero.", nameof(actorId));
            ArgumentNullException.ThrowIfNull(operation);

            return TryPost(
                match =>
                {
                    if (!_membership.Contains(actorId) ||
                        !_identityMappings.TryResolveDomainPlayer(_coreMatchId, actorId, out Guid domainPlayerId) ||
                        !match.Players.TryGetValue(domainPlayerId, out DomainPlayer? player))
                        return Result<T>.Failure(CoreErrorCode.Unauthorized);

                    return operation(match, player);
                },
                out completion);
        }

        /// <summary>
        /// Creates a credential-authentication seam owned by this exact match runtime.
        /// Session and connection registries must belong to this runtime's MatchId and
        /// must be backed by the same canonical SessionRegistry instance.
        /// </summary>
        public CredentialAuthenticationService CreateCredentialAuthenticationService(
            ICredentialVerifier verifier,
            ISessionRegistry sessions,
            IConnectionSessionRegistry connections,
            int maximumCredentialPayloadBytes)
        {
            ArgumentNullException.ThrowIfNull(sessions);
            if (sessions.MatchId != _coreMatchId)
                throw new ArgumentException("Session registry must belong to this match runtime.", nameof(sessions));
            if (!(_membership is MatchPlayerRegistry ownedMembership) ||
                !ownedMembership.SharesCompositionScope(sessions as SessionRegistry ?? throw new ArgumentException(
                    "Credential authentication requires the canonical Core SessionRegistry.",
                    nameof(sessions))))
            {
                throw new ArgumentException(
                    "Session and membership registries must originate from the same CoreComposition instance.",
                    nameof(sessions));
            }

            return new CredentialAuthenticationService(
                verifier,
                sessions,
                connections,
                maximumCredentialPayloadBytes,
                _runtimeToken);
        }

        /// <summary>
        /// Creates and binds a Pending session for a server-issued connection. SessionId and
        /// TransportConnectionId must be allocated by trusted server infrastructure. Core
        /// registration and connection binding run together inside this match's owner mailbox.
        /// If binding fails, Core closes/removes the newly created session before returning.
        /// </summary>
        public MailboxPostResult TryCreatePendingSessionForConnection(
            CredentialAuthenticationService authentication,
            TransportConnectionId connectionId,
            SessionId sessionId,
            out Task<Result<SessionId>>? completion)
        {
            ArgumentNullException.ThrowIfNull(authentication);
            if (!authentication.IsOwnedBy(_runtimeToken) || authentication.MatchId != _coreMatchId)
                throw new ArgumentException(
                    "Credential authentication service must be created by this exact match runtime.",
                    nameof(authentication));
            if (!connectionId.IsValid || !sessionId.IsValid)
                throw new ArgumentException("Server-issued connection and session identities must be valid.");

            return TryPost(
                _ => authentication.CreatePendingSessionOnOwner(connectionId, sessionId),
                out completion);
        }

        /// <summary>
        /// Verifies credentials and binds the verifier-assigned ActorId to the pending session
        /// resolved from a server-issued connection ID. The request is copied and size-checked
        /// before enqueue, and verification/session mutation execute inside this match's
        /// single-consumer mailbox alongside Tick and other owner operations.
        /// </summary>
        public MailboxPostResult TryAuthenticateConnection(
            CredentialAuthenticationService authentication,
            TransportConnectionId connectionId,
            in CredentialVerificationRequest request,
            out Task<Result<ActorId>>? completion)
        {
            ArgumentNullException.ThrowIfNull(authentication);
            if (!authentication.IsOwnedBy(_runtimeToken) || authentication.MatchId != _coreMatchId)
                throw new ArgumentException(
                    "Credential authentication service must be created by this exact match runtime.",
                    nameof(authentication));

            CredentialVerificationRequest requestSnapshot = authentication.SnapshotRequest(request);
            return TryPost(
                _ => authentication.AuthenticateConnectionOnOwner(connectionId, requestSnapshot),
                out completion);
        }

        /// <summary>
        /// Executes trusted Host work for the ActorId authenticated on a currently bound
        /// server-issued connection. The caller supplies no ActorId or SessionId. Connection,
        /// session state, membership, identity mapping and Domain player existence are resolved
        /// again inside the owner mailbox immediately before the delegate runs.
        ///
        /// The delegate remains trusted Host code only; never construct it from client input.
        /// </summary>
        public MailboxPostResult TryExecuteForAuthenticatedConnection<T>(
            CredentialAuthenticationService authentication,
            TransportConnectionId connectionId,
            Func<DomainMatch, DomainPlayer, Result<T>> operation,
            out Task<Result<T>>? completion)
        {
            ArgumentNullException.ThrowIfNull(authentication);
            ArgumentNullException.ThrowIfNull(operation);
            if (!authentication.IsOwnedBy(_runtimeToken) || authentication.MatchId != _coreMatchId)
                throw new ArgumentException(
                    "Credential authentication service must be created by this exact match runtime.",
                    nameof(authentication));
            if (!connectionId.IsValid)
                throw new ArgumentException("Transport connection identity must be non-zero.", nameof(connectionId));

            return TryPost(
                match =>
                {
                    Result<ActorId> actor = authentication.ResolveAuthenticatedActorOnOwner(connectionId);
                    if (actor.IsFailure)
                        return Result<T>.Failure(actor.ErrorCode);

                    if (!_membership.Contains(actor.Value) ||
                        !_identityMappings.TryResolveDomainPlayer(_coreMatchId, actor.Value, out Guid domainPlayerId) ||
                        !match.Players.TryGetValue(domainPlayerId, out DomainPlayer? player))
                    {
                        return Result<T>.Failure(CoreErrorCode.Unauthorized);
                    }

                    return operation(match, player);
                },
                out completion);
        }

        /// <summary>
        /// Adds the player associated with an authenticated server-side connection.
        /// ActorId is resolved from the pending-to-authenticated session binding, and the
        /// Domain Player Guid is generated by Host. Membership registration, identity mapping
        /// and Domain player creation execute in one mailbox work item.
        /// </summary>
        public MailboxPostResult TryAddAuthenticatedPlayer(
            CredentialAuthenticationService authentication,
            TransportConnectionId connectionId,
            out Task<Result<Guid>>? completion)
        {
            ArgumentNullException.ThrowIfNull(authentication);
            if (!authentication.IsOwnedBy(_runtimeToken) || authentication.MatchId != _coreMatchId)
                throw new ArgumentException(
                    "Credential authentication service must be created by this exact match runtime.",
                    nameof(authentication));

            if (!connectionId.IsValid)
                throw new ArgumentException("Transport connection identity must be non-zero.", nameof(connectionId));

            return TryPost(
                match =>
                {
                    Result<ActorId> actor = authentication.ResolveAuthenticatedActorOnOwner(connectionId);
                    if (actor.IsFailure)
                        return Result<Guid>.Failure(actor.ErrorCode);

                    return AddPlayer(match, actor.Value, Guid.NewGuid());
                },
                out completion);
        }

        /// <summary>
        /// Detaches a server-issued connection through Core's session lifecycle contract.
        /// Detach is serialized with credential verification, roster admission and Tick.
        /// The existing Core semantics apply: Pending becomes Closed; Authenticated becomes
        /// Disconnected. This method does not decide reconnect, roster, vote or cleanup policy.
        /// </summary>
        public MailboxPostResult TryDetachConnection(
            CredentialAuthenticationService authentication,
            TransportConnectionId connectionId,
            out Task<Result<SessionId>>? completion)
        {
            ArgumentNullException.ThrowIfNull(authentication);
            if (!authentication.IsOwnedBy(_runtimeToken) || authentication.MatchId != _coreMatchId)
                throw new ArgumentException(
                    "Credential authentication service must be created by this exact match runtime.",
                    nameof(authentication));

            if (!connectionId.IsValid)
                throw new ArgumentException("Transport connection identity must be non-zero.", nameof(connectionId));

            return TryPost(
                _ => authentication.DetachConnectionOnOwner(connectionId),
                out completion);
        }

        /// <summary>
        /// Completes the mailbox, drains already accepted work, awaits the consumer, then
        /// releases match-scoped identity/membership and the process resource lease.
        /// Cleanup is idempotent. A consumer fault is rethrown after cleanup.
        /// </summary>
        public async Task StopAsync()
        {
            Task? consumer;
            lock (_stateGate)
            {
                if (_state == TrustedMatchRuntimeState.Created)
                {
                    _state = TrustedMatchRuntimeState.Stopping;
                    _mailbox.Complete();
                }
                else if (_state == TrustedMatchRuntimeState.Running)
                {
                    _state = TrustedMatchRuntimeState.Stopping;
                    _mailbox.Complete();
                }

                consumer = _consumerTask;
            }

            Exception? failure = null;
            try
            {
                if (consumer is not null)
                    await consumer.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                CleanupResources();
                lock (_stateGate)
                {
                    if (_state != TrustedMatchRuntimeState.Faulted)
                        _state = TrustedMatchRuntimeState.Stopped;
                }
            }

            if (failure is not null)
                ExceptionDispatchInfo.Capture(failure).Throw();
        }

        /// <summary>Stops the runtime and releases all owned resources.</summary>
        public async ValueTask DisposeAsync()
        {
            await StopAsync().ConfigureAwait(false);
        }

        private Result<Guid> AddPlayer(DomainMatch match, ActorId actorId, Guid domainPlayerId)
        {
            Result validation = ValidatePlayerAddition(match, actorId, domainPlayerId);
            if (validation.IsFailure)
                return Result<Guid>.Failure(validation.ErrorCode);

            Result membershipResult = _membershipOwner.Register(actorId);
            if (membershipResult.IsFailure)
                return Result<Guid>.Failure(membershipResult.ErrorCode);

            if (!TryRegisterPlayerMapping(actorId, domainPlayerId))
                return Result<Guid>.Failure(CoreErrorCode.Conflict);

            try
            {
                match.AddPlayer(domainPlayerId);
                return Result<Guid>.Success(domainPlayerId);
            }
            catch (Exception exception)
            {
                CompensateFailedDomainPlayerAddition(actorId, exception);
                throw;
            }
        }

        private Result ValidatePlayerAddition(DomainMatch match, ActorId actorId, Guid domainPlayerId)
        {
            if (match.State != MatchState.Created && match.State != MatchState.Waiting)
                return Result.Failure(CoreErrorCode.InvalidState);
            if (match.Players.ContainsKey(domainPlayerId) ||
                _membership.Contains(actorId) ||
                _identityMappings.TryResolveDomainPlayer(_coreMatchId, actorId, out _) ||
                _identityMappings.TryResolveCoreActor(_coreMatchId, domainPlayerId, out _))
                return Result.Failure(CoreErrorCode.Conflict);
            if (match.Players.Count >= _maxPlayers)
                return Result.Failure(CoreErrorCode.CapacityExceeded);

            return Result.Success();
        }

        private bool TryRegisterPlayerMapping(ActorId actorId, Guid domainPlayerId)
        {
            try
            {
                _identityMappingOwner.RegisterPlayer(actorId, domainPlayerId);
                return true;
            }
            catch (InvalidOperationException)
            {
                Result rollback = _membershipOwner.Remove(actorId);
                if (rollback.IsFailure)
                    throw new InvalidOperationException("Membership compensation failed after identity registration conflict.");

                return false;
            }
        }

        private void CompensateFailedDomainPlayerAddition(ActorId actorId, Exception exception)
        {
            bool mappingRemoved = _identityMappingOwner.RemovePlayer(actorId);
            Result membershipRemoved = _membershipOwner.Remove(actorId);
            if (!mappingRemoved || membershipRemoved.IsFailure)
                throw new InvalidOperationException(
                    "Player registration compensation failed; the match runtime must remain faulted.",
                    exception);
        }

        private MailboxPostResult TryPost<T>(
            Func<DomainMatch, T> operation,
            out Task<T>? completion)
        {
            var item = new WorkItem<T>(operation);
            lock (_stateGate)
            {
                if (_state != TrustedMatchRuntimeState.Running)
                {
                    completion = null;
                    return MailboxPostResult.Completed;
                }

                MailboxPostResult result = _mailbox.TryPost(item);
                completion = result == MailboxPostResult.Accepted ? item.Completion : null;
                return result;
            }
        }

        private async Task RunConsumerAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _mailbox.RunAsync(
                    ExecuteWorkItemAsync,
                    AbandonWorkItem,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                lock (_stateGate)
                {
                    if (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                    {
                        _fault = exception;
                        _state = TrustedMatchRuntimeState.Faulted;
                    }
                }
                throw;
            }
            finally
            {
                CleanupResources();
                lock (_stateGate)
                {
                    if (_state == TrustedMatchRuntimeState.Running ||
                        _state == TrustedMatchRuntimeState.Stopping)
                        _state = TrustedMatchRuntimeState.Stopped;
                }
            }
        }

        private ValueTask ExecuteWorkItemAsync(WorkItem item, CancellationToken cancellationToken)
        {
            item.Execute(_domainMatch);
            return ValueTask.CompletedTask;
        }

        private static void AbandonWorkItem(WorkItem item, Exception reason)
        {
            item.Abandon(reason);
        }

        private void CleanupResources()
        {
            if (Interlocked.Exchange(ref _cleanupStarted, 1) != 0)
                return;

            try
            {
                foreach (ActorId actorId in _membership.GetPlayerIdsSnapshot())
                {
                    Result removed = _membershipOwner.Remove(actorId);
                    if (removed.IsFailure)
                    {
                        System.Diagnostics.Trace.TraceError(
                            "Trusted match runtime could not remove an owned actor membership during cleanup.");
                    }
                }
            }
            finally
            {
                try
                {
                    if (!_identityMappingOwner.RemoveMatch())
                    {
                        System.Diagnostics.Trace.TraceError(
                            "Trusted match runtime could not remove its owned identity mapping during cleanup.");
                    }
                }
                finally
                {
                    _identityMappingOwner.Dispose();
                    _membershipOwner.Dispose();
                    Interlocked.Exchange(ref _matchLease, null)?.Dispose();
                }
            }
        }

        private abstract class WorkItem
        {
            public abstract void Execute(DomainMatch match);
            public abstract void Abandon(Exception reason);
        }

        private sealed class WorkItem<T> : WorkItem
        {
            private readonly Func<DomainMatch, T> _operation;
            private readonly TaskCompletionSource<T> _completion =
                new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

            public WorkItem(Func<DomainMatch, T> operation)
            {
                _operation = operation ?? throw new ArgumentNullException(nameof(operation));
            }

            public Task<T> Completion => _completion.Task;

            public override void Execute(DomainMatch match)
            {
                try
                {
                    _completion.TrySetResult(_operation(match));
                }
                catch (Exception exception)
                {
                    _completion.TrySetException(exception);
                    throw;
                }
            }

            public override void Abandon(Exception reason)
            {
                _completion.TrySetException(new MatchOperationAbandonedException(reason));
            }
        }
    }
}
