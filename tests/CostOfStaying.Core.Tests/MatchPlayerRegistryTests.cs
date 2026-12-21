namespace CostOfStaying.Core.Tests
{
    using CostOfStaying;
    using CostOfStaying.Core.Contracts;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchPlayerRegistryTests
    {
        [Test]
        public void Constructor_RejectsInvalidMatchId()
        {
            Assert.Throws<System.ArgumentException>(() => new MatchPlayerRegistry(default, 4));
        }

        [Test]
        public void Constructor_RejectsNonPositiveCapacity()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new MatchPlayerRegistry(new MatchId(1), 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new MatchPlayerRegistry(new MatchId(1), -1));
        }

        [Test]
        public void Register_StoresOnlyValidActorIdentity()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 4);
            var actorId = new ActorId(10);

            Assert.That(registry.Register(default).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(registry.Register(actorId).IsSuccess, Is.True);
            Assert.That(registry.Contains(actorId), Is.True);
            Assert.That(registry.Count, Is.EqualTo(1));
        }

        [Test]
        public void Register_RejectsDuplicateActorWithoutChangingMembership()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 4);
            var actorId = new ActorId(10);

            Assert.That(registry.Register(actorId).IsSuccess, Is.True);
            Assert.That(registry.Register(actorId).ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(registry.Contains(actorId), Is.True);
        }

        [Test]
        public void Register_EnforcesConfiguredCapacity()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 1);
            Assert.That(registry.Register(new ActorId(10)).IsSuccess, Is.True);
            Assert.That(registry.Register(new ActorId(20)).ErrorCode, Is.EqualTo(CoreErrorCode.CapacityExceeded));
            Assert.That(registry.Count, Is.EqualTo(1));
        }

        [Test]
        public void Contains_ReportsIdentityMembershipOnly()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 4);
            var actorId = new ActorId(10);

            Assert.That(registry.Contains(default), Is.False);
            Assert.That(registry.Contains(actorId), Is.False);
            Assert.That(registry.Register(actorId).IsSuccess, Is.True);
            Assert.That(registry.Contains(actorId), Is.True);
            Assert.That(registry.Remove(actorId).IsSuccess, Is.True);
            Assert.That(registry.Contains(actorId), Is.False);
        }

        [Test]
        public void Remove_RejectsInvalidAndUnknownActorIds()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 4);
            Assert.That(registry.Remove(default).ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(registry.Remove(new ActorId(99)).ErrorCode, Is.EqualTo(CoreErrorCode.NotFound));
        }

        [Test]
        public void Remove_ReleasesCapacity()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 1);
            Assert.That(registry.Register(new ActorId(10)).IsSuccess, Is.True);
            Assert.That(registry.Remove(new ActorId(10)).IsSuccess, Is.True);
            Assert.That(registry.Register(new ActorId(20)).IsSuccess, Is.True);
        }

        [Test]
        public void Snapshot_PreservesRegistrationOrderAndIsImmutable()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 4);
            registry.Register(new ActorId(20));
            registry.Register(new ActorId(10));

            var snapshot = registry.GetPlayerIdsSnapshot();

            Assert.That(snapshot, Is.EqualTo(new[] { new ActorId(20), new ActorId(10) }));
            Assert.Throws<System.NotSupportedException>(() =>
                ((System.Collections.Generic.IList<ActorId>)snapshot)[0] = new ActorId(99));
            Assert.That(registry.GetPlayerIdsSnapshot()[0], Is.EqualTo(new ActorId(20)));
        }

        [Test]
        public void PublicMembershipContract_ExposesNoVitalityOrLifecycleAccount()
        {
            System.Type contract = typeof(CostOfStaying.Core.Contracts.IMatchPlayerRegistry);

            foreach (System.Reflection.MethodInfo method in contract.GetMethods())
            {
                Assert.That(method.Name, Does.Not.Contain("Vitality"));
                Assert.That(
                    System.Array.Exists(
                        method.GetParameters(),
                        parameter => parameter.ParameterType.Name.Contains("Vitality")),
                    Is.False);
            }
        }

        [Test]
        public void ExclusiveOwnerCapability_BlocksAliasedWritesUntilReleased()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 4);
            var provider = (IMatchMembershipOwnerProvider)registry;
            var actorId = new ActorId(10);
            var secondActorId = new ActorId(20);

            Assert.That(provider.TryAcquireOwner(out IMatchMembershipOwner? owner), Is.True);
            Assert.That(owner, Is.Not.Null);
            IMatchMembershipOwner acquiredOwner = owner!;
            Assert.That(provider.TryAcquireOwner(out IMatchMembershipOwner? secondOwner), Is.False);
            Assert.That(secondOwner, Is.Null);

            Assert.That(registry.Register(actorId).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(acquiredOwner.Register(actorId).IsSuccess, Is.True);
            Assert.That(registry.Contains(actorId), Is.True);
            Assert.That(registry.Remove(actorId).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(registry.Register(secondActorId).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(registry.Count, Is.EqualTo(1));

            acquiredOwner.Dispose();

            Assert.That(acquiredOwner.Register(secondActorId).ErrorCode, Is.EqualTo(CoreErrorCode.Unauthorized));
            Assert.That(registry.Register(secondActorId).IsSuccess, Is.True);
            Assert.That(registry.Count, Is.EqualTo(2));
        }

        [Test]
        public void ExclusiveOwnerCapability_RejectsNonEmptyRegistry()
        {
            var registry = new MatchPlayerRegistry(new MatchId(1), 4);
            var provider = (IMatchMembershipOwnerProvider)registry;
            Assert.That(registry.Register(new ActorId(10)).IsSuccess, Is.True);

            Assert.That(provider.TryAcquireOwner(out IMatchMembershipOwner? owner), Is.False);
            Assert.That(owner, Is.Null);
            Assert.That(registry.Register(new ActorId(20)).IsSuccess, Is.True);
        }

        [Test]
        public void Registries_AreMatchScopedAndIndependent()
        {
            var first = new MatchPlayerRegistry(new MatchId(1), 4);
            var second = new MatchPlayerRegistry(new MatchId(2), 4);
            first.Register(new ActorId(10));

            Assert.That(first.Count, Is.EqualTo(1));
            Assert.That(second.Count, Is.Zero);
            Assert.That(first.MatchId, Is.Not.EqualTo(second.MatchId));
        }
    }
}
