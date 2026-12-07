using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using New_Scripts.Multiplayer.Messages;
using New_Scripts.Multiplayer.Session;

namespace RockTheGame.Tests.Multiplayer
{
    /// <summary>
    /// 3. bayrakta gönderen öndeyse ceza yerine tuzak hakkı, aynı oda ya da gerideyse bugünkü ceza.
    /// docs/multiplayer-dash-tuzagi-plani.md → "Kurallar".
    /// </summary>
    public class DashTrapRulesTests
    {
        // NewScene'in oda grafiğinden: 11'in yan odası 22.
        private static IEnumerable<int> Neighbors(int roomId)
        {
            if (roomId == 22) return new[] { 11 };
            if (roomId == 11) return new[] { 10, 12, 22 };
            if (roomId == 1) return new[] { 2 };
            return new[] { roomId - 1, roomId + 1 };
        }

        private static RaceSession Race(int localRoom, int opponentRoom)
        {
            var session = new RaceSession(RaceMode.Race) { NeighborRoomsOf = Neighbors };
            session.OnLocalRoomEntered(localRoom);
            session.Receive(new RoomEnteredMessage { RoomId = opponentRoom });
            return session;
        }

        private static IReadOnlyList<IRaceMessage> ThreeFlags(RaceSession session, int firstRoom = 40)
        {
            session.OnLocalFlagReached(firstRoom);
            session.OnLocalFlagReached(firstRoom + 1);
            return session.OnLocalFlagReached(firstRoom + 2);
        }

        [Test]
        public void ProgressRank_MainPath_IsRoomId()
        {
            Assert.AreEqual(12, RaceRules.ProgressRank(12, new[] { 11, 13 }));
            Assert.AreEqual(1, RaceRules.ProgressRank(1, new[] { 2 }));
            Assert.AreEqual(5, RaceRules.ProgressRank(5, null));
        }

        [Test]
        public void ProgressRank_SideRoom_EqualsTheRoomItHangsOff()
        {
            Assert.AreEqual(11, RaceRules.ProgressRank(22, new[] { 11 }));
        }

        [Test]
        public void ThirdFlag_Ahead_GrantsTrapChargeAndSendsNoPenalty()
        {
            var session = Race(localRoom: 8, opponentRoom: 5);

            var sent = ThreeFlags(session);

            Assert.AreEqual(1, session.LocalTrapCharges);
            Assert.IsEmpty(sent.OfType<PenaltyMessage>());
            Assert.AreEqual(3, sent.OfType<FlagCapturedMessage>().Single().NewCount);
            Assert.AreEqual(0, session.LocalFlagCount);
            Assert.IsTrue(session.LocalEarnedTrap);
        }

        [TestCase(5, 5, TestName = "ThirdFlag_SameRoom_SendsPenalty")]
        [TestCase(4, 9, TestName = "ThirdFlag_Behind_SendsPenalty")]
        [TestCase(22, 11, TestName = "ThirdFlag_SideRoomVsItsParent_SendsPenalty")]
        [TestCase(11, 22, TestName = "ThirdFlag_ParentVsItsSideRoom_SendsPenalty")]
        [TestCase(22, 12, TestName = "ThirdFlag_SideRoomBehindNextRoom_SendsPenalty")]
        public void ThirdFlag_NotAhead_SendsPenalty(int localRoom, int opponentRoom)
        {
            var session = Race(localRoom, opponentRoom);

            var sent = ThreeFlags(session);

            Assert.AreEqual(1, sent.OfType<PenaltyMessage>().Count());
            Assert.AreEqual(0, session.LocalTrapCharges);
            Assert.IsFalse(session.LocalEarnedTrap);
        }

        [Test]
        public void ThirdFlag_AheadOfSideRoomPlayer_GrantsTrap()
        {
            var session = Race(localRoom: 12, opponentRoom: 22);

            ThreeFlags(session);

            Assert.AreEqual(1, session.LocalTrapCharges);
        }

        [Test]
        public void ThirdFlag_OpponentRoomUnknown_SendsPenaltyNotTrap()
        {
            var session = new RaceSession(RaceMode.Race) { NeighborRoomsOf = Neighbors };
            session.OnLocalRoomEntered(8);

            var sent = ThreeFlags(session);

            Assert.AreEqual(1, sent.OfType<PenaltyMessage>().Count());
            Assert.AreEqual(0, session.LocalTrapCharges);
        }

        [Test]
        public void TrapCharges_Accumulate()
        {
            var session = Race(localRoom: 8, opponentRoom: 5);

            ThreeFlags(session, 40);
            ThreeFlags(session, 50);

            Assert.AreEqual(2, session.LocalTrapCharges);
        }

        [Test]
        public void ThirdFlag_Coop_GrantsNothing()
        {
            var session = new RaceSession(RaceMode.Coop);
            session.OnLocalRoomEntered(8);
            session.Receive(new RoomEnteredMessage { RoomId = 5 });

            Assert.IsEmpty(ThreeFlags(session));
            Assert.AreEqual(0, session.LocalTrapCharges);
        }

        [Test]
        public void RivalThirdFlag_WithoutPenalty_MeansRivalEarnedTrap_WithPenalty_NotTrap()
        {
            var session = Race(localRoom: 5, opponentRoom: 8);

            session.Receive(new FlagCapturedMessage { RoomId = 7, NewCount = RaceRules.FlagsPerPenalty });
            Assert.IsTrue(session.OpponentEarnedTrap);

            session.Receive(new PenaltyMessage { TargetRoomId = 4 });
            Assert.IsFalse(session.OpponentEarnedTrap);
        }
    }
}
