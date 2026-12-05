namespace CostOfStaying.Core.Tests
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using CostOfStaying;
    using CostOfStaying.Core;
    using CostOfStaying.Core.Domain;
    using CostOfStaying.Core.Services;
    using NUnit.Framework;

    [TestFixture]
    public sealed class MatchExecutionGateTests
    {
        [Test]
        public void CoreComposition_ReturnsOneSharedExecutionGatePerMatchScope()
        {
            CoreComposition composition = CoreComposition.Create(new MatchId(45));

            Assert.That(
                composition.CreateMatchExecutionGate(),
                Is.SameAs(composition.CreateMatchExecutionGate()));
        }

        [Test]
        public void TryExecute_RejectsReentrantEntry()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(41)).CreateMatchExecutionGate();
            Result nested = Result.Success();

            Result outer = gate.TryExecute(() =>
            {
                nested = gate.TryExecute(() => { });
            });

            Assert.That(outer.IsSuccess, Is.True);
            Assert.That(nested.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
            Assert.That(gate.TryExecute(() => { }).IsSuccess, Is.True);
        }

        [Test]
        public void TryExecute_RejectsConcurrentEntryWithoutRunningSecondOperation()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(42)).CreateMatchExecutionGate();
            using (var entered = new ManualResetEventSlim(false))
            using (var release = new ManualResetEventSlim(false))
            {
                Task<Result> first = Task.Run(() => gate.TryExecute(() =>
                {
                    entered.Set();
                    if (!release.Wait(TimeSpan.FromSeconds(5)))
                        throw new TimeoutException("Test did not release the first operation.");
                }));

                Assert.That(entered.Wait(TimeSpan.FromSeconds(5)), Is.True);
                bool secondOperationRan = false;
                Result second = gate.TryExecute(() => secondOperationRan = true);
                release.Set();

                Assert.That(first.GetAwaiter().GetResult().IsSuccess, Is.True);
                Assert.That(second.ErrorCode, Is.EqualTo(CoreErrorCode.Conflict));
                Assert.That(secondOperationRan, Is.False);
            }
        }

        [Test]
        public void TryExecute_MapsHandlerExceptionAndReleasesWriterGuard()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(43)).CreateMatchExecutionGate();

            Result failed = gate.TryExecute(() => throw new InvalidOperationException("injected"));
            Result subsequent = gate.TryExecute(() => { });

            Assert.That(failed.ErrorCode, Is.EqualTo(CoreErrorCode.Unavailable));
            Assert.That(subsequent.IsSuccess, Is.True);
        }

        [Test]
        public void TryExecute_RejectsDefaultAuthenticatedCommandBeforeHandler()
        {
            MatchExecutionGate gate = CoreComposition.Create(new MatchId(44)).CreateMatchExecutionGate();
            bool handlerRan = false;

            Result result = gate.TryExecute(default(AuthenticatedCommand<string>), _ => handlerRan = true);

            Assert.That(result.ErrorCode, Is.EqualTo(CoreErrorCode.InvalidArgument));
            Assert.That(handlerRan, Is.False);
        }
    }
}
