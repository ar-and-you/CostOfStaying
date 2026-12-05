namespace CostOfStaying.Server.Runtime.Tests
{
    using System;
    using CostOfStaying.Core.Domain;
    using NUnit.Framework;

    [TestFixture]
    public sealed class TransportAdapterContractTests
    {
        [Test]
        public void ConnectionEventArguments_RejectDefaultConnectionIdentity()
        {
            Assert.Throws<ArgumentException>(() => new TransportConnectionOpenedEventArgs(default));
            Assert.Throws<ArgumentException>(() =>
                new TransportConnectionClosedEventArgs(default, TransportDisconnectReason.RemoteClosed));
            Assert.Throws<ArgumentException>(() =>
                new TransportFrameReceivedEventArgs(default, new byte[] { 1 }));
        }

        [Test]
        public void ConnectionClosedEventArguments_RejectUnknownDisconnectReason()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TransportConnectionClosedEventArgs(
                    new TransportConnectionId(1),
                    (TransportDisconnectReason)byte.MaxValue));
        }

        [Test]
        public void FrameReceivedEventArguments_CopyCallerBuffer()
        {
            byte[] source = { 1, 2, 3 };
            var args = new TransportFrameReceivedEventArgs(new TransportConnectionId(7), source);

            source[0] = 99;

            Assert.That(args.ConnectionId, Is.EqualTo(new TransportConnectionId(7)));
            Assert.That(args.Frame.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3 }));
        }

        [Test]
        public void FrameReceivedEventArguments_AcceptsEmptyFrameForExplicitIngressRejection()
        {
            var args = new TransportFrameReceivedEventArgs(
                new TransportConnectionId(7),
                ReadOnlyMemory<byte>.Empty);

            Assert.That(args.Frame.Length, Is.Zero);
        }
    }
}
