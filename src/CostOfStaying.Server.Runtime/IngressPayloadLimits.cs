namespace CostOfStaying.Server.Runtime
{
    using System;

    /// <summary>
    /// Explicit ingress byte limits. The transport must enforce the frame limit before
    /// buffering an entire frame and enforce the decoded limit while streaming
    /// decompression, not only after an unbounded expansion has occurred.
    /// </summary>
    public sealed class IngressPayloadLimits
    {
        public IngressPayloadLimits(int maximumFrameBytes, int maximumDecodedPayloadBytes)
        {
            if (maximumFrameBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumFrameBytes), "Maximum frame size must be positive.");
            if (maximumDecodedPayloadBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumDecodedPayloadBytes), "Maximum decoded payload size must be positive.");

            MaximumFrameBytes = maximumFrameBytes;
            MaximumDecodedPayloadBytes = maximumDecodedPayloadBytes;
        }

        public int MaximumFrameBytes { get; }

        public int MaximumDecodedPayloadBytes { get; }

        public bool AllowsFrameLength(int frameBytes)
        {
            return frameBytes >= 0 && frameBytes <= MaximumFrameBytes;
        }

        public bool AllowsDecodedPayloadLength(int decodedPayloadBytes)
        {
            return decodedPayloadBytes >= 0 && decodedPayloadBytes <= MaximumDecodedPayloadBytes;
        }
    }
}
