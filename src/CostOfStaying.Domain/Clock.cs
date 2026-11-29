using System;

namespace CostOfStaying.Domain
{
    /// <summary>
    /// Time source injected into the Domain aggregate. A production host should
    /// provide a monotonic clock; this interface does not authenticate a caller
    /// or establish a client/server trust boundary.
    /// </summary>
    public interface IMatchClock
    {
        double NowSeconds { get; }
    }

    /// <summary>Deterministic clock for tests and simulations.</summary>
    public sealed class ManualClock : IMatchClock
    {
        public double NowSeconds { get; private set; }

        public ManualClock(double startSeconds = 0.0)
        {
            if (!IsFinite(startSeconds) || startSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(startSeconds), startSeconds, "Must be finite and non-negative.");

            NowSeconds = startSeconds;
        }

        /// <summary>Advances elapsed time without permitting invalid or backward movement.</summary>
        public void Advance(double deltaSeconds)
        {
            if (!IsFinite(deltaSeconds) || deltaSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and non-negative.");

            double nextSeconds = NowSeconds + deltaSeconds;
            if (!IsFinite(nextSeconds))
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Advance would produce a non-finite clock value.");

            NowSeconds = nextSeconds;
        }

        /// <summary>Sets elapsed time to a finite value that is not earlier than the current time.</summary>
        public void Set(double seconds)
        {
            if (!IsFinite(seconds) || seconds < NowSeconds)
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be finite and monotonic.");

            NowSeconds = seconds;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }

    /// <summary>
    /// Host-agnostic monotonic elapsed-time source. Uses Stopwatch so it is
    /// immune to wall-clock adjustments (NTP, user changes).
    /// </summary>
    public sealed class MonotonicClock : IMatchClock
    {
        private readonly System.Diagnostics.Stopwatch _stopwatch =
            System.Diagnostics.Stopwatch.StartNew();

        public double NowSeconds => _stopwatch.Elapsed.TotalSeconds;
    }
}
