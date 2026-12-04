namespace CostOfStaying.Server.Runtime
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;

    /// <summary>
    /// Low-cardinality metrics for server runtime admission. Never attach match IDs,
    /// session IDs, connection IDs, player IDs, or payload contents as metric tags.
    /// The host owns and must dispose the telemetry instance during shutdown.
    /// </summary>
    public sealed class ServerRuntimeTelemetry : IDisposable
    {
        public const string MeterName = "CostOfStaying.Server.Runtime";

        private readonly Meter _meter;
        private readonly Counter<long> _commandIngress;
        private readonly Histogram<int> _mailboxPendingDepth;
        private readonly object _gate = new object();
        private bool _disposed;

        public ServerRuntimeTelemetry(string meterVersion = "1.0.0")
        {
            if (string.IsNullOrWhiteSpace(meterVersion))
                throw new ArgumentException("Meter version must not be empty.", nameof(meterVersion));

            _meter = new Meter(MeterName, meterVersion);
            _commandIngress = _meter.CreateCounter<long>(
                "costofstaying.server.ingress.commands",
                unit: "{command}",
                description: "Command ingress attempts by bounded outcome.");
            _mailboxPendingDepth = _meter.CreateHistogram<int>(
                "costofstaying.server.mailbox.pending",
                unit: "{command}",
                description: "Pending commands observed after an ingress attempt.");
        }

        public void RecordCommandIngress(CommandIngressResult result, int pendingCount)
        {
            if (pendingCount < 0)
                throw new ArgumentOutOfRangeException(nameof(pendingCount));

            lock (_gate)
            {
                if (_disposed)
                    throw new ObjectDisposedException(nameof(ServerRuntimeTelemetry));

                KeyValuePair<string, object?> outcomeTag =
                    new KeyValuePair<string, object?>("outcome", result.ToString());

                _commandIngress.Add(1, outcomeTag);
                _mailboxPendingDepth.Record(pendingCount, outcomeTag);
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                    return;

                _disposed = true;
                _meter.Dispose();
            }
        }
    }
}
