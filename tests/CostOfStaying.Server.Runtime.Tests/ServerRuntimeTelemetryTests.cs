namespace CostOfStaying.Server.Runtime.Tests
{
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using NUnit.Framework;

    [TestFixture]
    public sealed class ServerRuntimeTelemetryTests
    {
        [Test]
        public void RecordCommandIngress_EmitsLowCardinalityOutcomeAndPendingDepth()
        {
            long commandCount = 0;
            int pendingDepth = -1;
            string? observedOutcome = null;

            using var listener = new MeterListener();
            listener.InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.Meter.Name == ServerRuntimeTelemetry.MeterName)
                    meterListener.EnableMeasurementEvents(instrument);
            };
            listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, _) =>
            {
                if (instrument.Name == "costofstaying.server.ingress.commands")
                {
                    commandCount += measurement;
                    foreach (KeyValuePair<string, object?> tag in tags)
                    {
                        if (tag.Key == "outcome")
                            observedOutcome = tag.Value?.ToString();
                    }
                }
            });
            listener.SetMeasurementEventCallback<int>((instrument, measurement, tags, _) =>
            {
                if (instrument.Name == "costofstaying.server.mailbox.pending")
                    pendingDepth = measurement;
            });

            using var telemetry = new ServerRuntimeTelemetry();
            listener.Start();

            telemetry.RecordCommandIngress(CommandIngressResult.Accepted, 3);

            Assert.That(commandCount, Is.EqualTo(1));
            Assert.That(observedOutcome, Is.EqualTo(nameof(CommandIngressResult.Accepted)));
            Assert.That(pendingDepth, Is.EqualTo(3));
        }

        [Test]
        public void RecordCommandIngress_RejectsUseAfterDispose()
        {
            var telemetry = new ServerRuntimeTelemetry();
            telemetry.Dispose();

            Assert.Throws<System.ObjectDisposedException>(
                () => telemetry.RecordCommandIngress(CommandIngressResult.Accepted, 0));
        }
    }
}
