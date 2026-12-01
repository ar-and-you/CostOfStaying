using NUnit.Framework;
using System;
using CostOfStaying.Domain;

namespace CostOfStaying.Domain.Tests
{
    [TestFixture]
    public class ClockTests
    {
        [Test]
        public void ManualClock_Rejects_NonFinite_And_Negative_Initial_Time()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ManualClock(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ManualClock(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ManualClock(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ManualClock(double.NegativeInfinity));
        }

        [Test]
        public void ManualClock_Advance_Rejects_Negative_And_NonFinite_Deltas_Without_Mutation()
        {
            var clock = new ManualClock(5);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(double.NegativeInfinity));

            Assert.That(clock.NowSeconds, Is.EqualTo(5));
        }

        [Test]
        public void ManualClock_Advance_Rejects_NonFinite_Result_Without_Mutation()
        {
            var clock = new ManualClock(double.MaxValue);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(double.MaxValue));

            Assert.That(clock.NowSeconds, Is.EqualTo(double.MaxValue));
        }

        [Test]
        public void ManualClock_Set_Rejects_NonFinite_And_Backward_Time_Without_Mutation()
        {
            var clock = new ManualClock(5);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Set(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Set(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Set(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Set(double.NegativeInfinity));

            Assert.That(clock.NowSeconds, Is.EqualTo(5));
        }

        [Test]
        public void ManualClock_Allows_Zero_Advance_And_Forward_Set()
        {
            var clock = new ManualClock(5);

            clock.Advance(0);
            clock.Set(8);

            Assert.That(clock.NowSeconds, Is.EqualTo(8));
        }
    }
}
