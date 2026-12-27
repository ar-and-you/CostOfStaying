namespace CostOfStaying.Host.Tests;

using System;
using System.Threading;
using System.Threading.Tasks;
using CostOfStaying;
using CostOfStaying.Core;
using CostOfStaying.Core.Contracts;
using CostOfStaying.Core.Domain;
using CostOfStaying.Domain;
using CostOfStaying.Server.Runtime;
using NUnit.Framework;

[TestFixture]
public sealed class CredentialAuthenticationServiceTests
{
    private const int MaximumCredentialPayloadBytes = 64;

    private static readonly CredentialVerificationRequest ValidRequest =
        new(new MatchId(42), new byte[] { 0x11, 0x22, 0x33 });

    [Test]
    public void TryCreatePendingSessionForConnection_CreatesAndBindsWithinMailbox()
    {
        using TestSetup setup = CreateSetup();
        var actor = new ActorId(9);
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, actor, null));
        var service = CreateAuthenticationService(setup, verifier);
        var connectionId = new TransportConnectionId(51);
        var sessionId = new SessionId(6);

        Assert.That(
            setup.Runtime.TryCreatePendingSessionForConnection(
                service,
                connectionId,
                sessionId,
                out Task<Result<SessionId>>? created),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<SessionId> createResult = created!.GetAwaiter().GetResult();
        Assert.That(createResult.IsSuccess, Is.True);
        Assert.That(createResult.Value, Is.EqualTo(sessionId));
        Assert.That(setup.Sessions.Count, Is.EqualTo(2));
        Assert.That(setup.Connections.GetSessionId(connectionId).Value, Is.EqualTo(sessionId));
        Assert.That(setup.Sessions.Get(sessionId).Value.State, Is.EqualTo(SessionState.Pending));

        Assert.That(
            setup.Runtime.TryAuthenticateConnection(
                service,
                connectionId,
                ValidRequest,
                out Task<Result<ActorId>>? authenticated),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(authenticated!.GetAwaiter().GetResult().Value, Is.EqualTo(actor));
        Assert.That(setup.Sessions.Get(sessionId).Value.ActorId, Is.EqualTo(actor));
    }

    [Test]
    public void TryCreatePendingSessionForConnection_CompensatesWhenConnectionIsAlreadyBound()
    {
        using TestSetup setup = CreateSetup();
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());

        Assert.That(
            setup.Runtime.TryCreatePendingSessionForConnection(
                service,
                setup.ConnectionId,
                new SessionId(6),
                out Task<Result<SessionId>>? completion),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<SessionId> result = completion!.GetAwaiter().GetResult();
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
        Assert.That(setup.Sessions.Count, Is.EqualTo(1));
        Assert.That(setup.Sessions.Get(new SessionId(6)).ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
        Assert.That(setup.Connections.GetSessionId(setup.ConnectionId).Value, Is.EqualTo(setup.Session.SessionId));
    }

    [Test]
    public void TryCreatePendingSessionForConnection_DoesNotBindWhenSessionIdAlreadyExists()
    {
        using TestSetup setup = CreateSetup();
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());
        var newConnection = new TransportConnectionId(51);

        Assert.That(
            setup.Runtime.TryCreatePendingSessionForConnection(
                service,
                newConnection,
                setup.Session.SessionId,
                out Task<Result<SessionId>>? completion),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<SessionId> result = completion!.GetAwaiter().GetResult();
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
        Assert.That(setup.Sessions.Count, Is.EqualTo(1));
        Assert.That(setup.Connections.GetSessionId(newConnection).ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
    }

    [Test]
    public void TryAuthenticateConnection_UsesVerifierActorAndAuthenticatesBoundPendingSession()
    {
        using TestSetup setup = CreateSetup();
        var actor = new ActorId(9);
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, actor, null));
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(setup, service, setup.ConnectionId, ValidRequest);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(actor));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Authenticated));
        Assert.That(setup.Session.ActorId, Is.EqualTo(actor));
        Assert.That(verifier.Calls, Is.EqualTo(1));
    }

    [Test]
    public void TryAddAuthenticatedPlayer_UsesVerifiedActorAndCreatesDomainPlayerInsideMailbox()
    {
        using TestSetup setup = CreateSetup();
        var actor = new ActorId(9);
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, actor, null));
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> authenticated = Authenticate(setup, service, setup.ConnectionId, ValidRequest);
        Assert.That(authenticated.IsSuccess, Is.True);

        Assert.That(
            setup.Runtime.TryAddAuthenticatedPlayer(
                service,
                setup.ConnectionId,
                out Task<Result<Guid>>? completion),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<Guid> added = completion!.GetAwaiter().GetResult();
        Assert.That(added.IsSuccess, Is.True);
        Assert.That(added.Value, Is.Not.EqualTo(Guid.Empty));
        Assert.That(setup.Membership.Contains(actor), Is.True);

        Assert.That(
            setup.Runtime.TryExecuteForActor<Guid>(
                actor,
                (_, player) => Result<Guid>.Success(player.Id),
                out Task<Result<Guid>>? lookup),
            Is.EqualTo(MailboxPostResult.Accepted));
        Result<Guid> resolved = lookup!.GetAwaiter().GetResult();
        Assert.That(resolved.IsSuccess, Is.True);
        Assert.That(resolved.Value, Is.EqualTo(added.Value));

        Assert.That(
            setup.Runtime.TryAddAuthenticatedPlayer(
                service,
                setup.ConnectionId,
                out Task<Result<Guid>>? duplicate),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(duplicate!.GetAwaiter().GetResult().ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
    }

    [Test]
    public void TryAddAuthenticatedPlayer_RejectsPendingSessionWithoutRosterMutation()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = CreateAuthenticationService(setup, verifier);

        Assert.That(
            setup.Runtime.TryAddAuthenticatedPlayer(
                service,
                setup.ConnectionId,
                out Task<Result<Guid>>? completion),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<Guid> result = completion!.GetAwaiter().GetResult();
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Membership.Count, Is.Zero);
    }

    [Test]
    public void TryExecuteForAuthenticatedConnection_ResolvesActorFromBoundSessionAndDomainRoster()
    {
        using TestSetup setup = CreateSetup();
        var actor = new ActorId(9);
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, actor, null));
        var service = CreateAuthenticationService(setup, verifier);
        Assert.That(Authenticate(setup, service, setup.ConnectionId, ValidRequest).IsSuccess, Is.True);

        Assert.That(
            setup.Runtime.TryAddAuthenticatedPlayer(
                service,
                setup.ConnectionId,
                out Task<Result<Guid>>? added),
            Is.EqualTo(MailboxPostResult.Accepted));
        Guid expectedPlayerId = added!.GetAwaiter().GetResult().Value;

        Assert.That(
            setup.Runtime.TryExecuteForAuthenticatedConnection<Guid>(
                service,
                setup.ConnectionId,
                (_, player) => Result<Guid>.Success(player.Id),
                out Task<Result<Guid>>? executed),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<Guid> result = executed!.GetAwaiter().GetResult();
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(expectedPlayerId));
    }

    [Test]
    public void TryExecuteForAuthenticatedConnection_RejectsDetachedConnectionWithoutInvokingDelegate()
    {
        using TestSetup setup = CreateSetup(initiallyAuthenticatedActor: new ActorId(9));
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());
        bool invoked = false;

        Assert.That(
            setup.Runtime.TryDetachConnection(
                service,
                setup.ConnectionId,
                out Task<Result<SessionId>>? detached),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(detached!.GetAwaiter().GetResult().IsSuccess, Is.True);

        Assert.That(
            setup.Runtime.TryExecuteForAuthenticatedConnection<int>(
                service,
                setup.ConnectionId,
                (_, _) =>
                {
                    invoked = true;
                    return Result<int>.Success(1);
                },
                out Task<Result<int>>? executed),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<int> result = executed!.GetAwaiter().GetResult();
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
        Assert.That(invoked, Is.False);
    }

    [Test]
    public void TryExecuteForAuthenticatedConnection_RejectsPendingSessionWithoutInvokingDelegate()
    {
        using TestSetup setup = CreateSetup();
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());
        bool invoked = false;

        Assert.That(
            setup.Runtime.TryExecuteForAuthenticatedConnection<int>(
                service,
                setup.ConnectionId,
                (_, _) =>
                {
                    invoked = true;
                    return Result<int>.Success(1);
                },
                out Task<Result<int>>? executed),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<int> result = executed!.GetAwaiter().GetResult();
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(invoked, Is.False);
    }

    [Test]
    public void TryDetachConnection_ClosesPendingSessionAndRemovesConnectionBinding()
    {
        using TestSetup setup = CreateSetup();
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());

        Assert.That(
            setup.Runtime.TryDetachConnection(
                service,
                setup.ConnectionId,
                out Task<Result<SessionId>>? completion),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<SessionId> detached = completion!.GetAwaiter().GetResult();
        Assert.That(detached.IsSuccess, Is.True);
        Assert.That(detached.Value, Is.EqualTo(setup.Session.SessionId));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Closed));
        Assert.That(setup.Session.ActorId, Is.Null);
        Assert.That(
            setup.Connections.GetSessionId(setup.ConnectionId).ErrorCode,
            Is.EqualTo(CoreErrorCode.NotFound));
        Assert.That(setup.Membership.Count, Is.Zero);
    }

    [Test]
    public void TryDetachConnection_DisconnectsAuthenticatedSessionAndPreservesActor()
    {
        var actor = new ActorId(9);
        using TestSetup setup = CreateSetup(initiallyAuthenticatedActor: actor);
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());

        Assert.That(
            setup.Runtime.TryDetachConnection(
                service,
                setup.ConnectionId,
                out Task<Result<SessionId>>? completion),
            Is.EqualTo(MailboxPostResult.Accepted));

        Result<SessionId> detached = completion!.GetAwaiter().GetResult();
        Assert.That(detached.IsSuccess, Is.True);
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Disconnected));
        Assert.That(setup.Session.ActorId, Is.EqualTo(actor));
        Assert.That(
            setup.Connections.GetSessionId(setup.ConnectionId).ErrorCode,
            Is.EqualTo(CoreErrorCode.NotFound));

        Assert.That(
            setup.Runtime.TryAddAuthenticatedPlayer(
                service,
                setup.ConnectionId,
                out Task<Result<Guid>>? add),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(add!.GetAwaiter().GetResult().IsFailure, Is.True);
    }

    [Test]
    public void TryDetachConnection_QueuedBeforeAuthenticatedOperationPreventsThatOperation()
    {
        var actor = new ActorId(9);
        using TestSetup setup = CreateSetup(initiallyAuthenticatedActor: actor, mailboxCapacity: 4);
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());

        Assert.That(
            setup.Runtime.TryAddAuthenticatedPlayer(
                service,
                setup.ConnectionId,
                out Task<Result<Guid>>? added),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(added!.GetAwaiter().GetResult().IsSuccess, Is.True);

        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        Assert.That(
            setup.Runtime.TryExecuteForActor<int>(
                actor,
                (_, _) =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(5)))
                        throw new TimeoutException("The test did not release the mailbox operation.");
                    return Result<int>.Success(1);
                },
                out Task<Result<int>>? blocking),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);

        bool authenticatedOperationInvoked = false;
        try
        {
            Assert.That(
                setup.Runtime.TryDetachConnection(
                    service,
                    setup.ConnectionId,
                    out Task<Result<SessionId>>? detached),
                Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(
                setup.Runtime.TryExecuteForAuthenticatedConnection<int>(
                    service,
                    setup.ConnectionId,
                    (_, _) =>
                    {
                        authenticatedOperationInvoked = true;
                        return Result<int>.Success(1);
                    },
                    out Task<Result<int>>? afterDetach),
                Is.EqualTo(MailboxPostResult.Accepted));

            Assert.That(detached!.IsCompleted, Is.False);
            Assert.That(afterDetach!.IsCompleted, Is.False);

            release.Set();
            Assert.That(blocking!.GetAwaiter().GetResult().IsSuccess, Is.True);
            Assert.That(detached.GetAwaiter().GetResult().IsSuccess, Is.True);

            Result<int> operationResult = afterDetach.GetAwaiter().GetResult();
            Assert.That(operationResult.IsFailure, Is.True);
            Assert.That(operationResult.ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
            Assert.That(authenticatedOperationInvoked, Is.False);
            Assert.That(setup.Session.State, Is.EqualTo(SessionState.Disconnected));
        }
        finally
        {
            release.Set();
        }
    }

    [Test]
    public void TryDetachConnection_IsQueuedBehindCurrentOwnerOperation()
    {
        var actor = new ActorId(9);
        using TestSetup setup = CreateSetup(initiallyAuthenticatedActor: actor, mailboxCapacity: 4);
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());

        Assert.That(
            setup.Runtime.TryAddAuthenticatedPlayer(
                service,
                setup.ConnectionId,
                out Task<Result<Guid>>? added),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(added!.GetAwaiter().GetResult().IsSuccess, Is.True);

        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        Assert.That(
            setup.Runtime.TryExecuteForActor<int>(
                actor,
                (_, _) =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(5)))
                        throw new TimeoutException("The test did not release the mailbox operation.");
                    return Result<int>.Success(1);
                },
                out Task<Result<int>>? blocking),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);

        try
        {
            Assert.That(
                setup.Runtime.TryDetachConnection(
                    service,
                    setup.ConnectionId,
                    out Task<Result<SessionId>>? detached),
                Is.EqualTo(MailboxPostResult.Accepted));
            Assert.That(detached!.IsCompleted, Is.False);

            release.Set();
            Assert.That(blocking!.GetAwaiter().GetResult().IsSuccess, Is.True);

            Result<SessionId> result = detached.GetAwaiter().GetResult();
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(setup.Session.State, Is.EqualTo(SessionState.Disconnected));
        }
        finally
        {
            release.Set();
        }
    }

    [Test]
    public void TryAuthenticateConnection_DenyAllVerifierLeavesSessionPending()
    {
        using TestSetup setup = CreateSetup();
        var service = CreateAuthenticationService(setup, new DenyAllCredentialVerifier());

        Result<ActorId> result = Authenticate(setup, service, setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsMalformedRequestBeforeQueueAdmission()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = CreateAuthenticationService(setup, verifier);

        Assert.Throws<ArgumentException>(() =>
        {
            setup.Runtime.TryAuthenticateConnection(
                service,
                setup.ConnectionId,
                default,
                out _);
        });

        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Running));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsRequestForAnotherMatchBeforeQueueAdmission()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = CreateAuthenticationService(setup, verifier);
        var wrongMatchRequest = new CredentialVerificationRequest(
            new MatchId(99),
            new byte[] { 0x11 });

        Assert.Throws<ArgumentException>(() =>
        {
            setup.Runtime.TryAuthenticateConnection(
                service,
                setup.ConnectionId,
                wrongMatchRequest,
                out _);
        });

        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsOversizedPayloadBeforeCopyOrQueueAdmission()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = CreateAuthenticationService(setup, verifier);
        var oversizedRequest = new CredentialVerificationRequest(
            new MatchId(42),
            new byte[MaximumCredentialPayloadBytes + 1]);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            setup.Runtime.TryAuthenticateConnection(
                service,
                setup.ConnectionId,
                oversizedRequest,
                out _);
        });

        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Running));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsUnknownConnectionBeforeCallingVerifier()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(
            setup,
            service,
            new TransportConnectionId(999),
            ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsInvalidConnectionIdBeforeCallingVerifier()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(setup, service, default, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
        Assert.That(verifier.Calls, Is.Zero);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsNonPendingSessionBeforeCallingVerifier()
    {
        using TestSetup setup = CreateSetup(initiallyAuthenticatedActor: new ActorId(7));
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(setup, service, setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Session.ActorId, Is.EqualTo(new ActorId(7)));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsDeniedVerificationDecision()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(false, default, "credential-denied"));
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(setup, service, setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsDefaultVerificationDecision()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ => default);
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(setup, service, setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_MapsVerifierFailureToUnavailableWithoutFaultingRuntime()
    {
        using TestSetup setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            throw new InvalidOperationException("Sensitive provider detail must not escape."));
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(setup, service, setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
        Assert.That(setup.Runtime.State, Is.EqualTo(TrustedMatchRuntimeState.Running));
        Assert.That(setup.Runtime.Fault, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_RevalidatesBindingAfterVerifierReturns()
    {
        using TestSetup setup = CreateSetup();
        var actor = new ActorId(9);
        var verifier = new DelegateCredentialVerifier(_ =>
        {
            Result<SessionId> detached = setup.Connections.TryDetach(setup.ConnectionId);
            Assert.That(detached.IsSuccess, Is.True);
            return new CredentialVerificationResult(true, actor, null);
        });
        var service = CreateAuthenticationService(setup, verifier);

        Result<ActorId> result = Authenticate(setup, service, setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Closed));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_UsesActorReturnedForEachConnection()
    {
        using TestSetup setup = CreateSetup(secondSession: true);
        ISessionLifecycle secondSession = setup.SecondSession!;
        var firstActor = new ActorId(9);
        var secondActor = new ActorId(10);
        var verifier = new DelegateCredentialVerifier(request =>
            request.EncryptedPayload.Span[0] == 0x11
                ? new CredentialVerificationResult(true, firstActor, null)
                : new CredentialVerificationResult(true, secondActor, null));
        var service = CreateAuthenticationService(setup, verifier);
        var secondRequest = new CredentialVerificationRequest(
            new MatchId(42),
            new byte[] { 0x22 });

        Result<ActorId> first = Authenticate(setup, service, setup.ConnectionId, ValidRequest);
        Result<ActorId> second = Authenticate(setup, service, setup.SecondConnectionId!.Value, secondRequest);

        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsSuccess, Is.True);
        Assert.That(setup.Session.ActorId, Is.EqualTo(firstActor));
        Assert.That(secondSession.ActorId, Is.EqualTo(secondActor));
    }

    [Test]
    public void TryAuthenticateConnection_CopiesPayloadBeforeMailboxAdmission()
    {
        using TestSetup setup = CreateSetup(mailboxCapacity: 4);
        Assert.That(
            setup.Runtime.TryAddPlayer(new ActorId(77), Guid.NewGuid(), out Task<Result<Guid>>? added),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(added!.GetAwaiter().GetResult().IsSuccess, Is.True);

        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        Assert.That(
            setup.Runtime.TryExecuteForActor<int>(
                new ActorId(77),
                (_, _) =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(5)))
                        throw new TimeoutException("The test did not release the mailbox operation.");
                    return Result<int>.Success(1);
                },
                out Task<Result<int>>? blocking),
            Is.EqualTo(MailboxPostResult.Accepted));
        Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);

        byte[] payload = { 0x11 };
        bool verifierSawOriginalPayload = false;
        var verifier = new DelegateCredentialVerifier(request =>
        {
            verifierSawOriginalPayload = request.EncryptedPayload.Span[0] == 0x11;
            return new CredentialVerificationResult(true, new ActorId(9), null);
        });
        var service = CreateAuthenticationService(setup, verifier);
        var request = new CredentialVerificationRequest(new MatchId(42), payload);

        try
        {
            Assert.That(
                setup.Runtime.TryAuthenticateConnection(
                    service,
                    setup.ConnectionId,
                    request,
                    out Task<Result<ActorId>>? completion),
                Is.EqualTo(MailboxPostResult.Accepted));

            payload[0] = 0x22;
            release.Set();

            Assert.That(blocking!.GetAwaiter().GetResult().IsSuccess, Is.True);
            Result<ActorId> result = completion!.GetAwaiter().GetResult();
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(verifierSawOriginalPayload, Is.True);
        }
        finally
        {
            release.Set();
        }
    }

    [Test]
    public void RuntimeFactory_RejectsConnectionRegistryBackedByDifferentSessionRegistry()
    {
        using TestSetup setup = CreateSetup();
        CoreComposition otherComposition = CoreComposition.Create(new MatchId(42));
        SessionRegistry otherSessions = otherComposition.CreateSessionRegistry(4);

        Assert.Throws<ArgumentException>(() =>
        {
            _ = setup.Runtime.CreateCredentialAuthenticationService(
                new DenyAllCredentialVerifier(),
                otherSessions,
                setup.Connections,
                MaximumCredentialPayloadBytes);
        });
    }

    [Test]
    public void RuntimeFactory_RejectsRegistriesFromAnotherCompositionWithSameMatchId()
    {
        using TestSetup setup = CreateSetup();
        CoreComposition otherComposition = CoreComposition.Create(new MatchId(42));
        SessionRegistry otherSessions = otherComposition.CreateSessionRegistry(4);
        IConnectionSessionRegistry otherConnections =
            otherComposition.CreateConnectionSessionRegistry(otherSessions, 4);

        Assert.Throws<ArgumentException>(() =>
        {
            _ = setup.Runtime.CreateCredentialAuthenticationService(
                new DenyAllCredentialVerifier(),
                otherSessions,
                otherConnections,
                MaximumCredentialPayloadBytes);
        });
    }

    [Test]
    public void Runtime_RejectsCredentialServiceCreatedByAnotherRuntimeWithSameMatchId()
    {
        using TestSetup first = CreateSetup();
        using TestSetup second = CreateSetup();
        CredentialAuthenticationService service =
            CreateAuthenticationService(first, new DenyAllCredentialVerifier());

        Assert.Throws<ArgumentException>(() =>
        {
            second.Runtime.TryAuthenticateConnection(
                service,
                second.ConnectionId,
                ValidRequest,
                out _);
        });
    }

    private static Result<ActorId> Authenticate(
        TestSetup setup,
        CredentialAuthenticationService service,
        TransportConnectionId connectionId,
        CredentialVerificationRequest request)
    {
        Assert.That(
            setup.Runtime.TryAuthenticateConnection(service, connectionId, request, out Task<Result<ActorId>>? completion),
            Is.EqualTo(MailboxPostResult.Accepted));
        return completion!.GetAwaiter().GetResult();
    }

    private static CredentialAuthenticationService CreateAuthenticationService(
        TestSetup setup,
        ICredentialVerifier verifier)
    {
        return setup.Runtime.CreateCredentialAuthenticationService(
            verifier,
            setup.Sessions,
            setup.Connections,
            MaximumCredentialPayloadBytes);
    }

    private static TestSetup CreateSetup(
        ActorId? initiallyAuthenticatedActor = null,
        bool secondSession = false,
        int mailboxCapacity = 8)
    {
        CoreComposition composition = CoreComposition.Create(new MatchId(42));
        SessionRegistry sessions = composition.CreateSessionRegistry(4);
        ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(5));
        Assert.That(sessions.Register(session).IsSuccess, Is.True);

        IConnectionSessionRegistry connections =
            composition.CreateConnectionSessionRegistry(sessions, 4);
        var connectionId = new TransportConnectionId(50);
        Assert.That(connections.TryBind(connectionId, session.SessionId).IsSuccess, Is.True);

        if (initiallyAuthenticatedActor.HasValue)
            Assert.That(session.TryAuthenticate(initiallyAuthenticatedActor.Value).IsSuccess, Is.True);

        ISessionLifecycle? second = null;
        TransportConnectionId? secondConnectionId = null;
        if (secondSession)
        {
            second = composition.CreateSessionLifecycle(new SessionId(6));
            Assert.That(sessions.Register(second).IsSuccess, Is.True);
            secondConnectionId = new TransportConnectionId(51);
            Assert.That(connections.TryBind(secondConnectionId.Value, second.SessionId).IsSuccess, Is.True);
        }

        IMatchMembershipRegistry membership =
            composition.CreateMatchPlayerRegistry(composition.MatchId, 4);
        var runtime = new TrustedMatchRuntime(
            composition.MatchId,
            Guid.NewGuid(),
            new MatchConfig { PlayerCount = 4 },
            new ManualClock(),
            membership,
            new IdentityMappingRegistry(),
            mailboxCapacity,
            1.0);
        Task consumer = runtime.RunAsync();

        return new TestSetup(
            sessions,
            connections,
            membership,
            session,
            second,
            connectionId,
            secondConnectionId,
            runtime,
            consumer);
    }

    private sealed class TestSetup : IDisposable
    {
        public TestSetup(
            SessionRegistry sessions,
            IConnectionSessionRegistry connections,
            IMatchMembershipRegistry membership,
            ISessionLifecycle session,
            ISessionLifecycle? secondSession,
            TransportConnectionId connectionId,
            TransportConnectionId? secondConnectionId,
            TrustedMatchRuntime runtime,
            Task consumer)
        {
            Sessions = sessions;
            Connections = connections;
            Membership = membership;
            Session = session;
            SecondSession = secondSession;
            ConnectionId = connectionId;
            SecondConnectionId = secondConnectionId;
            Runtime = runtime;
            Consumer = consumer;
        }

        public SessionRegistry Sessions { get; }
        public IConnectionSessionRegistry Connections { get; }
        public IMatchMembershipRegistry Membership { get; }
        public ISessionLifecycle Session { get; }
        public ISessionLifecycle? SecondSession { get; }
        public TransportConnectionId ConnectionId { get; }
        public TransportConnectionId? SecondConnectionId { get; }
        public TrustedMatchRuntime Runtime { get; }
        private Task Consumer { get; }

        public void Dispose()
        {
            Runtime.StopAsync().GetAwaiter().GetResult();
            Consumer.GetAwaiter().GetResult();
        }
    }

    private sealed class DelegateCredentialVerifier : ICredentialVerifier
    {
        private readonly Func<CredentialVerificationRequest, CredentialVerificationResult> _verify;

        public DelegateCredentialVerifier(
            Func<CredentialVerificationRequest, CredentialVerificationResult> verify)
        {
            _verify = verify ?? throw new ArgumentNullException(nameof(verify));
        }

        public int Calls { get; private set; }

        public CredentialVerificationResult Verify(in CredentialVerificationRequest request)
        {
            Calls++;
            return _verify(request);
        }
    }
}
