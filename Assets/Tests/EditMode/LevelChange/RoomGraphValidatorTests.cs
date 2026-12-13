using System.Linq;
using New_Scripts.Editor;
using New_Scripts.LevelChange;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class RoomGraphValidatorTests
    {
        private static RoomShape Room(int id, float x, float y, float w, float h) => new RoomShape(id, new[] { new Rect(x, y, w, h) });

        [Test]
        public void Validate_OverlapBeyondTolerance_Warns()
        {
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10), Room(2, 5, 0, 10, 10) });
            Assert.That(issues.Any(i => i.Kind == RoomGraphValidator.OverlapKind));
        }

        [Test]
        public void Validate_SeamOverlapOfTwoUnits_DoesNotWarn()
        {
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10), Room(2, 8, 0, 10, 10) });
            Assert.That(issues.Any(i => i.Kind == RoomGraphValidator.OverlapKind), Is.False);
        }

        [Test]
        public void Validate_NoNeighbors_Warns()
        {
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10), Room(3, 100, 100, 10, 10) });
            var lone = issues.Single(i => i.Kind == RoomGraphValidator.NoNeighborsKind);
            Assert.That(lone.RoomId, Is.EqualTo(3));
        }

        [Test]
        public void Validate_ExpectedLoneRoom_IsIgnored()
        {
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10) }, null, 1);
            Assert.That(issues, Is.Empty);
        }

        [Test]
        public void Validate_DuplicateId_Warns()
        {
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10), Room(1, 10, 0, 10, 10) });
            Assert.That(issues.Any(i => i.Kind == RoomGraphValidator.DuplicateIdKind && i.RoomId == 1));
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void Validate_IdZeroOrBelow_Warns(int id)
        {
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10), Room(id, 10, 0, 10, 10) });
            var issue = issues.Single(i => i.Kind == RoomGraphValidator.InvalidIdKind);
            Assert.That(issue.RoomId, Is.EqualTo(id));
            Assert.That(issue.InfoOnly, Is.False);
        }

        [Test]
        public void Validate_PreviousIdNotNeighbor_Info()
        {
            // 1-2-4 sırayla dizili: 4'ün önceki numarası (3) komşu değil.
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10), Room(4, 20, 0, 10, 10) });
            var issue = issues.Single(i => i.Kind == RoomGraphValidator.BrokenMainPathKind);
            Assert.That(issue.RoomId, Is.EqualTo(4));
            Assert.That(issue.InfoOnly, Is.True);
        }

        [Test]
        public void Validate_PreviousRoomIdSet_NoMainPathLine()
        {
            var rooms = new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10), Room(4, 20, 0, 10, 10) };
            var issues = RoomGraphValidator.Validate(rooms, null, int.MinValue, new[] { 4 });
            Assert.That(issues.Any(i => i.Kind == RoomGraphValidator.BrokenMainPathKind), Is.False);
        }

        [Test]
        public void Validate_RotatedBox_Warns()
        {
            var issues = RoomGraphValidator.Validate(new[] { Room(1, 0, 0, 10, 10), Room(2, 10, 0, 10, 10) }, new[] { 2 });
            Assert.That(issues.Any(i => i.Kind == RoomGraphValidator.RotatedKind && i.RoomId == 2));
        }
    }
}
