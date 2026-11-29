namespace CostOfStaying.Core.Tests
{
    using System;
    using System.Reflection;
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class CoreTrustBoundaryHardeningTests
    {
        private sealed class SensitiveTestCommand : IGameplaySensitiveCommand
        {
        }

        private sealed class ExplicitPolicy : IMatchCommandAuthorizationPolicy<SensitiveTestCommand>
        {
            public Result Authorize(MatchCommandAuthorizationContext<SensitiveTestCommand> context)
            {
                return Result.Failure(CoreErrorCode.Unauthorized);
            }
        }

        [Test]
        public void SessionOnlyAdmission_RejectsGameplaySensitiveCommand()
        {
            CoreComposition composition = CoreComposition.Create();
            var sessions = composition.CreateSessionRegistry(4);
            var queue = composition.CreateCommandAdmissionQueue<SensitiveTestCommand>(8, 4, 8);

            Assert.Throws<InvalidOperationException>(() =>
                composition.CreateCommandAdmissionService(sessions, queue));
        }

        [Test]
        public void MembershipOnlyAdmission_RejectsGameplaySensitiveCommand()
        {
            CoreComposition composition = CoreComposition.Create();
            var sessions = composition.CreateSessionRegistry(4);
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(new MatchId(42), 4);
            var queue = composition.CreateCommandAdmissionQueue<SensitiveTestCommand>(8, 4, 8);

            Assert.Throws<InvalidOperationException>(() =>
                composition.CreateMatchCommandAdmissionService(sessions, players, queue));
        }

        [Test]
        public void GameplaySensitiveCommand_CanOnlyConstructThroughExplicitAuthorizationPolicy()
        {
            CoreComposition composition = CoreComposition.Create();
            var sessions = composition.CreateSessionRegistry(4);
            IMatchLifecycle match = composition.CreateMatchLifecycle(new MatchId(42));
            IMatchPlayerRegistry players = composition.CreateMatchPlayerRegistry(match.MatchId, 4);
            var queue = composition.CreateCommandAdmissionQueue<SensitiveTestCommand>(8, 4, 8);

            IMatchCommandAuthorizationService<SensitiveTestCommand> service =
                composition.CreateMatchCommandAuthorizationService(
                    sessions,
                    match,
                    players,
                    queue,
                    new ExplicitPolicy());

            Assert.That(service.MatchId, Is.EqualTo(match.MatchId));
        }

        [Test]
        public void BetrayalLedger_PublicContractIsReadOnly()
        {
            Assert.That(typeof(IBetrayalLedger).GetMethod("TryRecord"), Is.Null);
            Assert.That(
                typeof(BetrayalLedger).GetMethod("TryRecord", BindingFlags.Instance | BindingFlags.Public),
                Is.Null);
            Assert.That(
                typeof(BetrayalLedger).GetMethod("TryRecord", BindingFlags.Instance | BindingFlags.NonPublic),
                Is.Not.Null);
        }

        [Test]
        public void CoreComposition_ExposesOnlyReadOnlyBetrayalLedgerContract()
        {
            CoreComposition composition = CoreComposition.Create();
            Assert.That(composition.BetrayalLedger, Is.Not.Null);
            Assert.That(composition.BetrayalLedger.GetType(), Is.EqualTo(typeof(BetrayalLedger)));
            Assert.That(typeof(IBetrayalLedger).GetMethods(), Has.Length.EqualTo(1));
        }
    }
}
