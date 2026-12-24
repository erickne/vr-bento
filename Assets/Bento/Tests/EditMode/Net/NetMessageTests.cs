using System;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Formato das mensagens do jogo a dois: ida e volta de cada tipo, mensagem cortada, lixo e versão.</summary>
    public class NetMessageTests
    {
        private static NetMessage RoundTrip(NetMessage original)
        {
            var bytes = original.ToBytes();
            Assert.AreEqual(NetRead.Complete, NetMessage.TryRead(bytes, 0, bytes.Length, out var back, out var used));
            Assert.AreEqual(bytes.Length, used);
            Assert.AreEqual(original.Kind, back.Kind);
            return back;
        }

        [Test]
        public void Hello_RoundTrips()
        {
            var back = RoundTrip(NetMessage.Hello("espaco", 2, "lua-1"));
            Assert.AreEqual(NetMessage.ProtocolVersion, back.Version);
            Assert.AreEqual("espaco", back.Story);
            Assert.AreEqual(2, back.Slot);
            Assert.AreEqual("lua-1", back.Level);
            Assert.IsTrue(back.Compatible);
        }

        [Test]
        public void Pose_RoundTrips()
        {
            var back = RoundTrip(NetMessage.PoseOf(new Vector3(1.5f, -2f, 30.25f), 271f, false));
            Assert.AreEqual(new Vector3(1.5f, -2f, 30.25f), back.Position);
            Assert.AreEqual(271f, back.Yaw);
            Assert.IsFalse(back.Grounded);
        }

        [Test]
        public void WorldEvent_RoundTrips()
        {
            var back = RoundTrip(NetMessage.World("w1", "collect:Nut@2,4#0", "collect", "Nut@2,4#0", "nut", 3, new Vector3(4f, 0.7f, -1f)));
            Assert.AreEqual("w1", back.Level);
            Assert.AreEqual("collect:Nut@2,4#0", back.Key);
            Assert.AreEqual("collect", back.Action);
            Assert.AreEqual("Nut@2,4#0", back.Piece);
            Assert.AreEqual("nut", back.Arg);
            Assert.AreEqual(3, back.Amount);
            Assert.AreEqual(new Vector3(4f, 0.7f, -1f), back.Position);
        }

        [Test]
        public void LevelChange_ByeAndPing_RoundTrip()
        {
            Assert.AreEqual("w3", RoundTrip(NetMessage.LevelChanged("w3")).Level);
            Assert.AreEqual("", RoundTrip(NetMessage.LevelChanged(null)).Level);
            RoundTrip(NetMessage.ByeMessage());
            RoundTrip(NetMessage.PingMessage());
        }

        [Test]
        public void TextWithAccents_Survives()
        {
            Assert.AreEqual("historinha-ção", RoundTrip(NetMessage.Hello("historinha-ção", 0, "")).Story);
        }

        [Test]
        public void CutMessage_AsksForMoreAndConsumesNothing()
        {
            var bytes = NetMessage.World("w1", "k", "collect", "", "nut", 1, Vector3.one).ToBytes();
            for (var cut = 0; cut < bytes.Length; cut++)
            {
                Assert.AreEqual(NetRead.NeedMore, NetMessage.TryRead(bytes, 0, cut, out var m, out var used), "cut " + cut);
                Assert.IsNull(m);
                Assert.AreEqual(0, used);
            }
        }

        [Test]
        public void TwoMessagesInOneBuffer_AreReadOneByOne()
        {
            var a = NetMessage.LevelChanged("a").ToBytes();
            var b = NetMessage.PoseOf(Vector3.up, 10f, true).ToBytes();
            var both = new byte[a.Length + b.Length];
            Buffer.BlockCopy(a, 0, both, 0, a.Length);
            Buffer.BlockCopy(b, 0, both, a.Length, b.Length);
            Assert.AreEqual(NetRead.Complete, NetMessage.TryRead(both, 0, both.Length, out var first, out var used));
            Assert.AreEqual(NetKind.LevelChange, first.Kind);
            Assert.AreEqual(NetRead.Complete, NetMessage.TryRead(both, used, both.Length - used, out var second, out _));
            Assert.AreEqual(NetKind.Pose, second.Kind);
        }

        [Test]
        public void Garbage_IsInvalid()
        {
            // Tamanho absurdo.
            Assert.AreEqual(NetRead.Invalid, NetMessage.TryRead(new byte[] { 255, 255, 255, 127, 1 }, 0, 5, out _, out _));
            // Tamanho zero.
            Assert.AreEqual(NetRead.Invalid, NetMessage.TryRead(new byte[] { 0, 0, 0, 0, 1 }, 0, 5, out _, out _));
            // Tipo desconhecido.
            Assert.AreEqual(NetRead.Invalid, NetMessage.TryRead(new byte[] { 1, 0, 0, 0, 99 }, 0, 5, out _, out _));
            // Corpo que diz ser um Hello mas acaba no meio dos campos.
            Assert.AreEqual(NetRead.Invalid, NetMessage.TryRead(new byte[] { 3, 0, 0, 0, 1, 1, 0 }, 0, 7, out _, out _));
            // Byte sobrando depois dos campos.
            var bye = NetMessage.ByeMessage().ToBytes();
            var extra = new byte[bye.Length + 1];
            Buffer.BlockCopy(bye, 0, extra, 0, bye.Length);
            extra[0] = (byte)(bye.Length - 4 + 1);
            Assert.AreEqual(NetRead.Invalid, NetMessage.TryRead(extra, 0, extra.Length, out _, out _));
        }

        [Test]
        public void NaNPose_IsInvalid()
        {
            var bytes = NetMessage.PoseOf(new Vector3(float.NaN, 0f, 0f), 0f, true).ToBytes();
            Assert.AreEqual(NetRead.Invalid, NetMessage.TryRead(bytes, 0, bytes.Length, out _, out _));
        }

        [Test]
        public void OtherVersion_IsRefused()
        {
            var back = RoundTrip(NetMessage.Hello("s", 0, "", NetMessage.ProtocolVersion + 1));
            Assert.IsFalse(back.Compatible);
            Assert.IsFalse(NetMessage.PingMessage().Compatible);
        }

        [Test]
        public void TooBigMessage_IsNotWritten()
        {
            var huge = NetMessage.LevelChanged(new string('x', NetMessage.MaxBodyBytes + 10));
            Assert.Throws<InvalidOperationException>(() => huge.ToBytes());
        }

        [Test]
        public void PrivateAddresses_AreHomeNetworksOnly()
        {
            Assert.IsTrue(HostFinder.IsPrivate(System.Net.IPAddress.Parse("192.168.0.10")));
            Assert.IsTrue(HostFinder.IsPrivate(System.Net.IPAddress.Parse("10.1.2.3")));
            Assert.IsTrue(HostFinder.IsPrivate(System.Net.IPAddress.Parse("172.20.0.1")));
            Assert.IsFalse(HostFinder.IsPrivate(System.Net.IPAddress.Parse("8.8.8.8")));
            Assert.IsFalse(HostFinder.IsPrivate(System.Net.IPAddress.Parse("127.0.0.1")));
        }
    }
}
