namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using NUnit.Framework;

    /// <summary>
    /// Deterministic, single-threaded virtual transport for tests. It models latency,
    /// loss, duplication, reordering and bounded in-flight capacity without sockets,
    /// wall-clock sleeps, external services or production dependencies.
    /// </summary>
    internal sealed class DeterministicTransportLink
    {
        private readonly TransportImpairmentProfile _profile;
        private readonly List<Delivery> _pending = new List<Delivery>();
        private uint _randomState;
        private long _nextMessageSequence;
        private long _nextDeliveryOrdinal;
        private long _currentTick;

        public DeterministicTransportLink(TransportImpairmentProfile profile, uint seed)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _randomState = seed == 0 ? 0x6D2B79F5u : seed;
        }

        public int PendingCount => _pending.Count;

        public long CurrentTick => _currentTick;

        public TransportImpairmentScheduleResult Schedule(
            long currentTick,
            ReadOnlyMemory<byte> frame)
        {
            if (currentTick < _currentTick)
                throw new ArgumentOutOfRangeException(nameof(currentTick), "Virtual time cannot move backwards.");
            if (frame.Length > _profile.MaxFrameBytes)
                throw new ArgumentException("Frame exceeds the configured test-link limit.", nameof(frame));

            _currentTick = currentTick;
            bool dropped = NextPermille() < _profile.LossPermille;
            bool duplicated = NextPermille() < _profile.DuplicatePermille;
            int deliveryCount = duplicated ? 2 : 1;

            if (dropped)
                return TransportImpairmentScheduleResult.Dropped;
            if (_pending.Count + deliveryCount > _profile.MaxPendingFrames)
                return TransportImpairmentScheduleResult.Backpressure;

            int latencyRange = _profile.MaxLatencyTicks - _profile.MinLatencyTicks + 1;
            int latency = _profile.MinLatencyTicks + (int)(NextRandom() % (uint)latencyRange);
            long deliveryTick = checked(currentTick + latency);
            long messageSequence = checked(++_nextMessageSequence);
            byte[] ownedFrame = frame.ToArray();

            AddDelivery(messageSequence, deliveryTick, ownedFrame, false);
            if (duplicated)
                AddDelivery(messageSequence, deliveryTick, ownedFrame, true);

            return TransportImpairmentScheduleResult.Scheduled;
        }

        public IReadOnlyList<ScheduledTransportFrame> AdvanceTo(long targetTick)
        {
            if (targetTick < _currentTick)
                throw new ArgumentOutOfRangeException(nameof(targetTick), "Virtual time cannot move backwards.");

            _currentTick = targetTick;
            _pending.Sort(DeliveryComparer.Instance);

            var ready = new List<ScheduledTransportFrame>();
            int delivered = 0;
            while (delivered < _pending.Count && _pending[delivered].DeliveryTick <= targetTick)
            {
                Delivery item = _pending[delivered];
                ready.Add(new ScheduledTransportFrame(
                    item.MessageSequence,
                    item.DeliveryTick,
                    item.Frame,
                    item.IsDuplicate));
                delivered++;
            }

            if (delivered > 0)
                _pending.RemoveRange(0, delivered);

            return ready;
        }

        private void AddDelivery(long messageSequence, long deliveryTick, byte[] frame, bool duplicate)
        {
            _pending.Add(new Delivery(
                messageSequence,
                deliveryTick,
                checked(++_nextDeliveryOrdinal),
                frame,
                duplicate));
        }

        private int NextPermille() => (int)(NextRandom() % 1000u);

        private uint NextRandom()
        {
            // xorshift32: compact, deterministic and intentionally not cryptographic.
            uint value = _randomState;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            _randomState = value;
            return value;
        }

        private sealed class Delivery
        {
            public Delivery(long messageSequence, long deliveryTick, long ordinal, byte[] frame, bool isDuplicate)
            {
                MessageSequence = messageSequence;
                DeliveryTick = deliveryTick;
                Ordinal = ordinal;
                Frame = frame;
                IsDuplicate = isDuplicate;
            }

            public long MessageSequence { get; }
            public long DeliveryTick { get; }
            public long Ordinal { get; }
            public byte[] Frame { get; }
            public bool IsDuplicate { get; }
        }

        private sealed class DeliveryComparer : IComparer<Delivery>
        {
            public static readonly DeliveryComparer Instance = new DeliveryComparer();

            public int Compare(Delivery? left, Delivery? right)
            {
                if (ReferenceEquals(left, right))
                    return 0;
                if (left is null)
                    return -1;
                if (right is null)
                    return 1;

                int byTick = left.DeliveryTick.CompareTo(right.DeliveryTick);
                return byTick != 0 ? byTick : left.Ordinal.CompareTo(right.Ordinal);
            }
        }
    }

    internal enum TransportImpairmentScheduleResult : byte
    {
        Scheduled = 0,
        Dropped = 1,
        Backpressure = 2
    }

    internal sealed class TransportImpairmentProfile
    {
        public TransportImpairmentProfile(
            int minLatencyTicks,
            int maxLatencyTicks,
            int lossPermille,
            int duplicatePermille,
            int maxPendingFrames,
            int maxFrameBytes)
        {
            if (minLatencyTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(minLatencyTicks));
            if (maxLatencyTicks < minLatencyTicks || maxLatencyTicks == int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(maxLatencyTicks));
            if (lossPermille < 0 || lossPermille > 1000)
                throw new ArgumentOutOfRangeException(nameof(lossPermille));
            if (duplicatePermille < 0 || duplicatePermille > 1000)
                throw new ArgumentOutOfRangeException(nameof(duplicatePermille));
            if (maxPendingFrames <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxPendingFrames));
            if (maxFrameBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxFrameBytes));

            MinLatencyTicks = minLatencyTicks;
            MaxLatencyTicks = maxLatencyTicks;
            LossPermille = lossPermille;
            DuplicatePermille = duplicatePermille;
            MaxPendingFrames = maxPendingFrames;
            MaxFrameBytes = maxFrameBytes;
        }

        public int MinLatencyTicks { get; }
        public int MaxLatencyTicks { get; }
        public int LossPermille { get; }
        public int DuplicatePermille { get; }
        public int MaxPendingFrames { get; }
        public int MaxFrameBytes { get; }
    }

    internal sealed class ScheduledTransportFrame
    {
        public ScheduledTransportFrame(long messageSequence, long deliveryTick, byte[] frame, bool isDuplicate)
        {
            MessageSequence = messageSequence;
            DeliveryTick = deliveryTick;
            Frame = frame.ToArray();
            IsDuplicate = isDuplicate;
        }

        public long MessageSequence { get; }
        public long DeliveryTick { get; }
        public byte[] Frame { get; }
        public bool IsDuplicate { get; }
    }

    [TestFixture]
    public sealed class DeterministicTransportLinkTests
    {
        [Test]
        public void Schedule_DropsEveryFrameWhenLossIsOneThousandPermille()
        {
            var link = CreateLink(lossPermille: 1000);

            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Dropped));
            Assert.That(link.PendingCount, Is.Zero);
            Assert.That(link.AdvanceTo(10), Is.Empty);
        }

        [Test]
        public void Schedule_CopiesCallerBufferBeforeDeferredDelivery()
        {
            var link = CreateLink();
            byte[] callerBuffer = { 7, 8 };

            Assert.That(link.Schedule(0, callerBuffer), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            callerBuffer[0] = 99;
            callerBuffer[1] = 100;

            var delivered = link.AdvanceTo(0);
            Assert.That(delivered, Has.Count.EqualTo(1));
            Assert.That(delivered[0].Frame, Is.EqualTo(new byte[] { 7, 8 }));
        }

        [Test]
        public void Schedule_DuplicatesFrameWithStableMessageIdentity()
        {
            var link = CreateLink(duplicatePermille: 1000);

            Assert.That(link.Schedule(0, new byte[] { 7, 8 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            var delivered = link.AdvanceTo(0);

            Assert.That(delivered, Has.Count.EqualTo(2));
            Assert.That(delivered[0].MessageSequence, Is.EqualTo(delivered[1].MessageSequence));
            Assert.That(delivered.Count(frame => frame.IsDuplicate), Is.EqualTo(1));
            Assert.That(delivered[0].Frame, Is.EqualTo(new byte[] { 7, 8 }));
        }

        [Test]
        public void AdvanceTo_ReordersFramesByDeterministicLatency()
        {
            var link = CreateLink(seed: 1, maxLatencyTicks: 3);

            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            Assert.That(link.Schedule(0, new byte[] { 2 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            var delivered = link.AdvanceTo(3);

            Assert.That(delivered.Select(frame => frame.Frame[0]), Is.EqualTo(new byte[] { 2, 1 }));
        }

        [Test]
        public void Schedule_EnforcesBoundedInFlightCapacityWithoutPartialDuplicate()
        {
            var link = CreateLink(duplicatePermille: 1000, maxPendingFrames: 1);

            Assert.That(link.Schedule(0, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Backpressure));
            Assert.That(link.PendingCount, Is.Zero);
        }

        [Test]
        public void Replay_WithSameSeedAndInputsProducesIdenticalDeliveryTrace()
        {
            var first = RunTrace(seed: 73);
            var second = RunTrace(seed: 73);

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void Schedule_RejectsBackwardVirtualTimeAndOversizedFrames()
        {
            var link = CreateLink();

            Assert.That(link.Schedule(5, new byte[] { 1 }), Is.EqualTo(TransportImpairmentScheduleResult.Scheduled));
            Assert.Throws<ArgumentOutOfRangeException>(() => link.Schedule(4, new byte[] { 2 }));
            Assert.Throws<ArgumentException>(() => link.Schedule(5, new byte[65]));
            Assert.Throws<ArgumentOutOfRangeException>(() => link.AdvanceTo(4));
        }

        private static DeterministicTransportLink CreateLink(
            int minLatencyTicks = 0,
            int maxLatencyTicks = 0,
            int lossPermille = 0,
            int duplicatePermille = 0,
            int maxPendingFrames = 16,
            int maxFrameBytes = 64,
            uint seed = 123)
        {
            return new DeterministicTransportLink(
                new TransportImpairmentProfile(
                    minLatencyTicks,
                    maxLatencyTicks,
                    lossPermille,
                    duplicatePermille,
                    maxPendingFrames,
                    maxFrameBytes),
                seed);
        }

        private static string[] RunTrace(uint seed)
        {
            var link = CreateLink(minLatencyTicks: 0, maxLatencyTicks: 5, lossPermille: 180,
                duplicatePermille: 250, maxPendingFrames: 64, seed: seed);
            for (int index = 0; index < 20; index++)
                link.Schedule(0, new byte[] { (byte)index });

            var trace = new List<string>();
            for (int tick = 0; tick <= 5; tick++)
            {
                foreach (ScheduledTransportFrame frame in link.AdvanceTo(tick))
                    trace.Add($"{frame.MessageSequence}:{frame.DeliveryTick}:{frame.Frame[0]}:{frame.IsDuplicate}");
            }

            return trace.ToArray();
        }
    }
}
