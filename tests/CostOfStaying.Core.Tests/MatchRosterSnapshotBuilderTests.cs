namespace CostOfStaying.Core.Tests
{
    using System;
    using System.Collections.Generic;
    using CostOfStaying.Core;
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchRosterSnapshotBuilderTests
    {
        [Test]
        public void Constructor_RejectsNullDependenciesAndMismatchedMatchIds()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(1));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(1), 4);
            var projection = new TestGameplayProjection(new MatchId(1), MatchPhase.Created);

            Assert.Throws<ArgumentNullException>(() =>
                composition.CreateMatchRosterSnapshotBuilder(null!, projection));
            Assert.Throws<ArgumentNullException>(() =>
                composition.CreateMatchRosterSnapshotBuilder(roster, null!));
            Assert.Throws<ArgumentException>(() =>
                composition.CreateMatchRosterSnapshotBuilder(
                    roster,
                    new TestGameplayProjection(new MatchId(2), MatchPhase.Created)));
        }

        [Test]
        public void Build_ProducesValidEmptySnapshotAndPreservesMetadata()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(1));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(1), 4);
            var projection = new TestGameplayProjection(new MatchId(1), MatchPhase.Created);
            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(roster, projection);

            Result<MatchRosterSnapshot> result = builder.Build(new ServerTick(0), new StateRevision(0));

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.MatchId, Is.EqualTo(new MatchId(1)));
            Assert.That(result.Value.Phase, Is.EqualTo(MatchPhase.Created));
            Assert.That(result.Value.ServerTick, Is.EqualTo(new ServerTick(0)));
            Assert.That(result.Value.Revision, Is.EqualTo(new StateRevision(0)));
            Assert.That(result.Value.PlayerCount, Is.Zero);
        }

        [Test]
        public void Build_PreservesRosterOrderAndCapturesAdr007PlayerStates()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(5));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(5), 4);
            var projection = new TestGameplayProjection(new MatchId(5), MatchPhase.Created);
            Assert.That(roster.Register(new ActorId(20)).IsSuccess, Is.True);
            Assert.That(roster.Register(new ActorId(10)).IsSuccess, Is.True);
            Assert.That(roster.Register(new ActorId(30)).IsSuccess, Is.True);
            projection.Add(new ActorId(20), PlayerLifecycleState.Spirit, 0, 100);
            projection.Add(new ActorId(10), PlayerLifecycleState.Alive, 75, 75);
            projection.Add(new ActorId(30), PlayerLifecycleState.Eliminated, 0, 100);

            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(roster, projection);
            Result<MatchRosterSnapshot> result = builder.Build(new ServerTick(12), new StateRevision(9));

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.PlayerCount, Is.EqualTo(3));
            Assert.That(result.Value.Players[0].ActorId, Is.EqualTo(new ActorId(20)));
            Assert.That(result.Value.Players[0].State, Is.EqualTo(PlayerLifecycleState.Spirit));
            Assert.That(result.Value.Players[0].CurrentVitality, Is.Zero);
            Assert.That(result.Value.Players[1].ActorId, Is.EqualTo(new ActorId(10)));
            Assert.That(result.Value.Players[1].State, Is.EqualTo(PlayerLifecycleState.Alive));
            Assert.That(result.Value.Players[1].CurrentVitality, Is.EqualTo(75u));
            Assert.That(result.Value.Players[1].MaximumVitality, Is.EqualTo(75u));
            Assert.That(result.Value.Players[2].ActorId, Is.EqualTo(new ActorId(30)));
            Assert.That(result.Value.Players[2].State, Is.EqualTo(PlayerLifecycleState.Eliminated));
            Assert.That(result.Value.Phase, Is.EqualTo(MatchPhase.Created));
        }

        [Test]
        public void Build_ReturnsImmutableSnapshotUnaffectedByLaterProjectionMutation()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(7));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(7), 2);
            var projection = new TestGameplayProjection(new MatchId(7), MatchPhase.Running);
            Assert.That(roster.Register(new ActorId(1)).IsSuccess, Is.True);
            projection.Add(new ActorId(1), PlayerLifecycleState.Alive, 100, 100);
            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(roster, projection);

            MatchRosterSnapshot snapshot = builder.Build(new ServerTick(3), new StateRevision(4)).Value;
            projection.Add(new ActorId(1), PlayerLifecycleState.Alive, 75, 100);

            Assert.That(snapshot.Players[0].CurrentVitality, Is.EqualTo(100u));
            Assert.Throws<NotSupportedException>(() =>
                ((IList<PlayerStateSnapshot>)snapshot.Players)[0] = default);
        }

        [Test]
        public void Build_RejectsLifecycleAndVitalityInconsistency()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(8));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(8), 2);
            var projection = new TestGameplayProjection(new MatchId(8), MatchPhase.Running);
            Assert.That(roster.Register(new ActorId(9)).IsSuccess, Is.True);
            projection.Add(new ActorId(9), PlayerLifecycleState.Alive, 0, 100);
            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(roster, projection);

            Result<MatchRosterSnapshot> result = builder.Build(new ServerTick(1), new StateRevision(1));

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
        }

        [Test]
        public void Build_RejectsRosterMemberMissingFromDomainProjection()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(10));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(10), 2);
            var projection = new TestGameplayProjection(new MatchId(10), MatchPhase.Running);
            Assert.That(roster.Register(new ActorId(3)).IsSuccess, Is.True);
            Assert.That(roster.Register(new ActorId(4)).IsSuccess, Is.True);
            projection.Add(new ActorId(3), PlayerLifecycleState.Alive, 80, 80);
            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(roster, projection);

            Result<MatchRosterSnapshot> result = builder.Build(new ServerTick(2), new StateRevision(2));

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
        }

        [Test]
        public void Build_RejectsGameplayProjectionWithExtraPlayerOutsideTechnicalRoster()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(11));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(11), 3);
            var projection = new TestGameplayProjection(new MatchId(11), MatchPhase.Running);
            Assert.That(roster.Register(new ActorId(1)).IsSuccess, Is.True);
            projection.Add(new ActorId(1), PlayerLifecycleState.Alive, 80, 100);
            projection.Add(new ActorId(2), PlayerLifecycleState.Alive, 90, 100);

            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(roster, projection);
            Result<MatchRosterSnapshot> result = builder.Build(new ServerTick(2), new StateRevision(2));

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidState));
        }

        [Test]
        public void Build_RejectsInvalidMatchPhase()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(9));
            var roster = composition.CreateMatchPlayerRegistry(new MatchId(9), 2);
            var projection = new TestGameplayProjection(new MatchId(9), (MatchPhase)999);
            IMatchRosterSnapshotBuilder builder = composition.CreateMatchRosterSnapshotBuilder(roster, projection);

            Assert.That(builder.Build(new ServerTick(0), new StateRevision(0)).ErrorCode,
                Is.EqualTo(CoreErrorCode.InvalidState));
        }

        private sealed class TestGameplayProjection : IMatchGameplayProjection
        {
            private readonly Dictionary<ActorId, PlayerGameplayState> _players =
                new Dictionary<ActorId, PlayerGameplayState>();

            public TestGameplayProjection(MatchId matchId, MatchPhase phase)
            {
                MatchId = matchId;
                Phase = phase;
            }

            public MatchId MatchId { get; }
            public MatchPhase Phase { get; }
            public int PlayerCount => _players.Count;

            public bool TryGet(ActorId actorId, out PlayerGameplayState state)
            {
                return _players.TryGetValue(actorId, out state);
            }

            public void Add(ActorId actorId, PlayerLifecycleState state, uint currentVitality, uint maximumVitality)
            {
                _players[actorId] = new PlayerGameplayState(state, currentVitality, maximumVitality);
            }
        }
    }
}
