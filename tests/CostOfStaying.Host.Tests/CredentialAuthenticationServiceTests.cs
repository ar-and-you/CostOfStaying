namespace CostOfStaying.Host.Tests;

using System;
using CostOfStaying;
using CostOfStaying.Core;
using CostOfStaying.Core.Contracts;
using CostOfStaying.Core.Domain;
using NUnit.Framework;

[TestFixture]
public sealed class CredentialAuthenticationServiceTests
{
    private static readonly CredentialVerificationRequest ValidRequest =
        new(new MatchId(42), new byte[] { 0x11, 0x22, 0x33 });

    [Test]
    public void TryAuthenticateConnection_UsesVerifierActorAndAuthenticatesBoundPendingSession()
    {
        var setup = CreateSetup();
        var actor = new ActorId(9);
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, actor, null));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(actor));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Authenticated));
        Assert.That(setup.Session.ActorId, Is.EqualTo(actor));
        Assert.That(verifier.Calls, Is.EqualTo(1));
    }

    [Test]
    public void TryAuthenticateConnection_DenyAllVerifierLeavesSessionPending()
    {
        var setup = CreateSetup();
        var service = new CredentialAuthenticationService(
            new DenyAllCredentialVerifier(),
            setup.Sessions,
            setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsMalformedRequestBeforeCallingVerifier()
    {
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(
            setup.ConnectionId,
            default);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsRequestForAnotherMatchBeforeCallingVerifier()
    {
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);
        var wrongMatchRequest = new CredentialVerificationRequest(
            new MatchId(99),
            new byte[] { 0x11 });

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, wrongMatchRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsUnknownConnectionBeforeCallingVerifier()
    {
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(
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
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(default, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
        Assert.That(verifier.Calls, Is.Zero);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsNonPendingSessionBeforeCallingVerifier()
    {
        var setup = CreateSetup();
        Result authenticated = setup.Session.TryAuthenticate(new ActorId(7));
        Assert.That(authenticated.IsSuccess, Is.True);

        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), null));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
        Assert.That(verifier.Calls, Is.Zero);
        Assert.That(setup.Session.ActorId, Is.EqualTo(new ActorId(7)));
    }

    [Test]
    public void TryAuthenticateConnection_RejectsDeniedVerificationDecision()
    {
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(false, default, "credential-denied"));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsAuthenticatedDecisionWithFailureReason()
    {
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(true, new ActorId(9), "contradictory"));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsDeniedDecisionWithActor()
    {
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ =>
            new CredentialVerificationResult(false, new ActorId(9), "contradictory"));
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void TryAuthenticateConnection_RejectsDefaultVerificationDecision()
    {
        var setup = CreateSetup();
        var verifier = new DelegateCredentialVerifier(_ => default);
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Pending));
    }

    [Test]
    public void TryAuthenticateConnection_RevalidatesBindingAfterVerifierReturns()
    {
        var setup = CreateSetup();
        var actor = new ActorId(9);
        var verifier = new DelegateCredentialVerifier(_ =>
        {
            Result<SessionId> detached = setup.Connections.TryDetach(setup.ConnectionId);
            Assert.That(detached.IsSuccess, Is.True);
            return new CredentialVerificationResult(true, actor, null);
        });
        var service = new CredentialAuthenticationService(verifier, setup.Sessions, setup.Connections);

        Result<ActorId> result = service.TryAuthenticateConnection(setup.ConnectionId, ValidRequest);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
        Assert.That(setup.Session.State, Is.EqualTo(SessionState.Closed));
        Assert.That(setup.Session.ActorId, Is.Null);
    }

    [Test]
    public void Constructor_RejectsConnectionRegistryBackedByDifferentSessionRegistry()
    {
        var composition = CoreComposition.Create(new MatchId(42));
        SessionRegistry firstSessions = composition.CreateSessionRegistry(4);
        SessionRegistry secondSessions = composition.CreateSessionRegistry(4);
        IConnectionSessionRegistry connections =
            composition.CreateConnectionSessionRegistry(firstSessions, 4);

        Assert.Throws<ArgumentException>(() =>
        {
            _ = new CredentialAuthenticationService(
                new DenyAllCredentialVerifier(),
                secondSessions,
                connections);
        });
    }

    [Test]
    public void TryAuthenticateConnection_UsesTheActorReturnedForEachBoundConnection()
    {
        var composition = CoreComposition.Create(new MatchId(42));
        SessionRegistry sessions = composition.CreateSessionRegistry(4);
        ISessionLifecycle firstSession = composition.CreateSessionLifecycle(new SessionId(1));
        ISessionLifecycle secondSession = composition.CreateSessionLifecycle(new SessionId(2));
        Assert.That(sessions.Register(firstSession).IsSuccess, Is.True);
        Assert.That(sessions.Register(secondSession).IsSuccess, Is.True);

        IConnectionSessionRegistry connections =
            composition.CreateConnectionSessionRegistry(sessions, 4);
        var firstConnection = new TransportConnectionId(101);
        var secondConnection = new TransportConnectionId(102);
        Assert.That(connections.TryBind(firstConnection, firstSession.SessionId).IsSuccess, Is.True);
        Assert.That(connections.TryBind(secondConnection, secondSession.SessionId).IsSuccess, Is.True);

        var firstActor = new ActorId(9);
        var secondActor = new ActorId(10);
        var verifier = new DelegateCredentialVerifier(request =>
            request.EncryptedPayload.Span[0] == 0x11
                ? new CredentialVerificationResult(true, firstActor, null)
                : new CredentialVerificationResult(true, secondActor, null));
        var service = new CredentialAuthenticationService(verifier, sessions, connections);
        var secondRequest = new CredentialVerificationRequest(
            new MatchId(42),
            new byte[] { 0x22 });

        Result<ActorId> first = service.TryAuthenticateConnection(firstConnection, ValidRequest);
        Result<ActorId> second = service.TryAuthenticateConnection(secondConnection, secondRequest);

        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsSuccess, Is.True);
        Assert.That(firstSession.ActorId, Is.EqualTo(firstActor));
        Assert.That(secondSession.ActorId, Is.EqualTo(secondActor));
    }

    private static TestSetup CreateSetup()
    {
        var composition = CoreComposition.Create(new MatchId(42));
        SessionRegistry sessions = composition.CreateSessionRegistry(4);
        ISessionLifecycle session = composition.CreateSessionLifecycle(new SessionId(5));
        Assert.That(sessions.Register(session).IsSuccess, Is.True);

        IConnectionSessionRegistry connections =
            composition.CreateConnectionSessionRegistry(sessions, 4);
        var connectionId = new TransportConnectionId(50);
        Assert.That(connections.TryBind(connectionId, session.SessionId).IsSuccess, Is.True);

        return new TestSetup(sessions, connections, session, connectionId);
    }

    private sealed class TestSetup
    {
        public TestSetup(
            SessionRegistry sessions,
            IConnectionSessionRegistry connections,
            ISessionLifecycle session,
            TransportConnectionId connectionId)
        {
            Sessions = sessions;
            Connections = connections;
            Session = session;
            ConnectionId = connectionId;
        }

        public SessionRegistry Sessions { get; }
        public IConnectionSessionRegistry Connections { get; }
        public ISessionLifecycle Session { get; }
        public TransportConnectionId ConnectionId { get; }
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
