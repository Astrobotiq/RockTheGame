using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using New_Scripts.Multiplayer.Messages;
using New_Scripts.Multiplayer.Session;
using New_Scripts.Multiplayer.Transport;
using New_Scripts.Multiplayer.Trap;
using UnityEngine;

namespace RockTheGame.Tests.Multiplayer
{
    /// <summary>
    /// Dash'ten tuzak çizgisine: mesajlar, oda sınırına kırpma, kısa çizgi, hak harcama, uçtan uca teslim.
    /// docs/multiplayer-dash-tuzagi-plani.md → "Tuzak".
    /// </summary>
    public class DashTrapRecordTests
    {
        private static readonly Rect Room = new Rect(0f, 0f, 20f, 10f);

        private static T RoundTrip<T>(IRaceMessage message) where T : IRaceMessage
        {
            Assert.IsTrue(RaceMessageCodec.TryDecode(RaceMessageCodec.Encode(message), out var result));
            return (T)result;
        }

        // Öndeyken 3 bayrak: bir tuzak hakkı.
        private static RaceSession SessionWithCharge()
        {
            var session = new RaceSession(RaceMode.Race);
            session.OnLocalRoomEntered(8);
            session.Receive(new RoomEnteredMessage { RoomId = 5 });
            for (int room = 1; room <= 3; room++) session.OnLocalFlagReached(room);
            return session;
        }

        [Test]
        public void DashTrap_RoundTrips()
        {
            var r = RoundTrip<DashTrapMessage>(new DashTrapMessage
                { TrapId = 3, RoomId = 12, Start = new Vector2(-4.5f, 2f), End = new Vector2(0.5f, 7.25f) });

            Assert.AreEqual(3, r.TrapId);
            Assert.AreEqual(12, r.RoomId);
            Assert.AreEqual(new Vector2(-4.5f, 2f), r.Start);
            Assert.AreEqual(new Vector2(0.5f, 7.25f), r.End);
        }

        [Test]
        public void TrapSprung_RoundTrips()
        {
            Assert.AreEqual(7, RoundTrip<TrapSprungMessage>(new TrapSprungMessage { TrapId = 7 }).TrapId);
        }

        [Test]
        public void TrapMessages_Truncated_AreRejected()
        {
            foreach (var message in new IRaceMessage[] { new DashTrapMessage { TrapId = 1 }, new TrapSprungMessage { TrapId = 1 } })
            {
                byte[] full = RaceMessageCodec.Encode(message);
                for (int length = 1; length < full.Length; length++)
                    Assert.IsFalse(RaceMessageCodec.TryDecode(full.Take(length).ToArray(), out _), $"{message.Type} {length}");
            }
        }

        [Test]
        public void Clip_InsideRoom_IsUnchanged()
        {
            Assert.IsTrue(DashTrapMath.TryClip(new Vector2(2f, 2f), new Vector2(7f, 2f), Room, out var a, out var b));
            Assert.AreEqual(new Vector2(2f, 2f), a);
            Assert.AreEqual(new Vector2(7f, 2f), b);
        }

        [Test]
        public void Clip_LeavingRoom_StopsAtBorder()
        {
            Assert.IsTrue(DashTrapMath.TryClip(new Vector2(17f, 5f), new Vector2(22f, 5f), Room, out var a, out var b));
            Assert.AreEqual(17f, a.x, 1e-4f);
            Assert.AreEqual(20f, b.x, 1e-4f);
        }

        [Test]
        public void Clip_Diagonal_KeepsDirection()
        {
            Assert.IsTrue(DashTrapMath.TryClip(new Vector2(1f, 8f), new Vector2(5f, 12f), Room, out _, out var b));
            Assert.AreEqual(3f, b.x, 1e-4f);
            Assert.AreEqual(10f, b.y, 1e-4f);
        }

        [Test]
        public void Clip_ShorterThanTwoUnits_IsNoTrap()
        {
            Assert.IsFalse(DashTrapMath.TryClip(new Vector2(2f, 2f), new Vector2(3.9f, 2f), Room, out _, out _));
            Assert.IsFalse(DashTrapMath.TryClip(new Vector2(18.5f, 5f), new Vector2(23.5f, 5f), Room, out _, out _), "kırpınca kısa");
            Assert.IsFalse(DashTrapMath.TryClip(new Vector2(30f, 5f), new Vector2(35f, 5f), Room, out _, out _), "oda dışında");
        }

        [Test]
        public void Tracker_RecordsStartAndEndOfADash()
        {
            var tracker = new DashTrapTracker();
            var dash = new object();

            Assert.IsFalse(tracker.Step(null, new Vector2(0f, 0f), 1, false, out _));
            Assert.IsFalse(tracker.Step(dash, new Vector2(1f, 0f), 4, false, out _));
            Assert.IsFalse(tracker.Step(dash, new Vector2(3f, 0f), 5, false, out _));
            Assert.IsTrue(tracker.Step(null, new Vector2(6f, 0f), 5, false, out var record));

            Assert.AreEqual(new Vector2(1f, 0f), record.Start);
            Assert.AreEqual(new Vector2(6f, 0f), record.End);
            Assert.AreEqual(4, record.RoomId, "oda dash'in başladığı oda");
        }

        [Test]
        public void Tracker_BackToBackDashes_ProduceTwoRecords()
        {
            var tracker = new DashTrapTracker();
            var first = new object();
            var second = new object();
            tracker.Step(first, Vector2.zero, 1, false, out _);

            Assert.IsTrue(tracker.Step(second, new Vector2(5f, 0f), 1, false, out var a));
            Assert.IsTrue(tracker.Step(null, new Vector2(5f, 5f), 1, false, out var b));
            Assert.AreEqual(new Vector2(5f, 0f), a.End);
            Assert.AreEqual(new Vector2(5f, 0f), b.Start);
        }

        [Test]
        public void Tracker_Interrupted_DropsTheDash_AndDoesNotRestartIt()
        {
            // Ölüm ve ceza balonu: state bir süre DashState kalır, konum ışınlanır.
            var tracker = new DashTrapTracker();
            var dash = new object();
            tracker.Step(dash, Vector2.zero, 1, false, out _);

            Assert.IsFalse(tracker.Step(dash, new Vector2(2f, 0f), 1, true, out _));
            Assert.IsFalse(tracker.Step(dash, new Vector2(90f, 0f), 1, false, out _));
            Assert.IsFalse(tracker.Step(null, new Vector2(90f, 0f), 1, false, out _));
        }

        [Test]
        public void Tracker_ChargeEarnedMidDash_AppliesToTheNextDash()
        {
            var tracker = new DashTrapTracker();
            var dash = new object();
            tracker.Step(dash, Vector2.zero, 1, false, out _, armed: false);

            // 3. bayrak dash'in ortasında alındı.
            Assert.IsFalse(tracker.Step(dash, new Vector2(2f, 0f), 1, false, out _, armed: true));
            Assert.IsFalse(tracker.Step(null, new Vector2(5f, 0f), 1, false, out _, armed: true));
        }

        [Test]
        public void CreateDashTrap_SpendsOneCharge_WithIncreasingIds()
        {
            var session = SessionWithCharge();
            for (int room = 4; room <= 6; room++) session.OnLocalFlagReached(room);

            var first = (DashTrapMessage)session.CreateDashTrap(8, Vector2.zero, Vector2.right).Single();
            var second = (DashTrapMessage)session.CreateDashTrap(8, Vector2.zero, Vector2.up).Single();

            Assert.AreEqual(0, session.LocalTrapCharges);
            Assert.Greater(second.TrapId, first.TrapId);
            Assert.AreEqual(8, first.RoomId);
        }

        [Test]
        public void CreateDashTrap_WithoutCharge_SendsNothing()
        {
            Assert.IsEmpty(new RaceSession(RaceMode.Race).CreateDashTrap(1, Vector2.zero, Vector2.right));
        }

        [Test]
        public void ReceivedTrap_IsIgnoredInCoopAndAfterFinish()
        {
            var coop = new RaceSession(RaceMode.Coop);
            var finished = new RaceSession(RaceMode.Race);
            finished.OnLocalFinished(10f);
            int raised = 0;
            coop.TrapReceived += _ => raised++;
            finished.TrapReceived += _ => raised++;

            coop.Receive(new DashTrapMessage());
            finished.Receive(new DashTrapMessage());

            Assert.AreEqual(0, raised);
        }

        [Test]
        public void TwoSessions_TrapAndSprung_TravelOverInMemoryTransport()
        {
            var (host, client) = InMemoryTransport.CreatePair();
            var a = SessionWithCharge();
            var b = new RaceSession(RaceMode.Race);
            Wire(host, a);
            Wire(client, b);
            host.Host();
            client.Join("");
            host.Poll();
            client.Poll();
            DashTrapMessage received = null;
            int sprung = -1;
            b.TrapReceived += trap => received = trap;
            a.OpponentSprungTrap += id => sprung = id;

            Send(host, a.CreateDashTrap(8, new Vector2(1f, 2f), new Vector2(6f, 2f)));
            client.Poll();
            Assert.IsNotNull(received);
            Send(client, new IRaceMessage[] { new TrapSprungMessage { TrapId = received.TrapId } });
            host.Poll();

            Assert.AreEqual(8, received.RoomId);
            Assert.AreEqual(new Vector2(6f, 2f), received.End);
            Assert.AreEqual(received.TrapId, sprung);
            host.Dispose();
            client.Dispose();
        }

        private static void Wire(IRaceTransport transport, RaceSession session) =>
            transport.MessageReceived += bytes =>
            {
                if (RaceMessageCodec.TryDecode(bytes, out IRaceMessage message)) session.Receive(message);
            };

        private static void Send(IRaceTransport transport, IReadOnlyList<IRaceMessage> messages)
        {
            foreach (var message in messages) transport.Send(RaceMessageCodec.Encode(message), reliable: true);
        }
    }
}
