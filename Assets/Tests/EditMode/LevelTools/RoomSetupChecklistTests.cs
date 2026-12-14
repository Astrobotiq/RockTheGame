using System.Collections.Generic;
using System.Linq;
using New_Scripts.Editor;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    public class RoomSetupChecklistTests
    {
        private static RoomSetupFacts Complete() => new RoomSetupFacts
        {
            RoomId = 7,
            RoomTitle = "salıncak",
            HasInitialCheckpoint = true,
            HasRaceFlag = true,
            FlagGroundDistance = 0f,
            Issues = new List<RoomIssue>()
        };

        private static ChecklistItem Row(RoomSetupFacts facts, ChecklistSubject subject) =>
            RoomSetupChecklist.Evaluate(facts).First(i => i.Subject == subject);

        [Test]
        public void CompleteRoom_AllChecksOk_OnlyCameraAndExitsAreInfo()
        {
            var items = RoomSetupChecklist.Evaluate(Complete());

            Assert.That(items.Where(i => i.Status == ChecklistStatus.Warning), Is.Empty);
            Assert.That(items.Where(i => i.Status == ChecklistStatus.Info).Select(i => i.Subject),
                Is.EquivalentTo(new[] { ChecklistSubject.Camera, ChecklistSubject.ExitMarker }));
            Assert.That(items.Where(i => i.Fix != ChecklistFix.None), Is.Empty);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void EmptyTitle_Warns(string title)
        {
            var facts = Complete();
            facts.RoomTitle = title;

            Assert.That(Row(facts, ChecklistSubject.Title).Status, Is.EqualTo(ChecklistStatus.Warning));
        }

        [Test]
        public void MissingInitialCheckpoint_Warns()
        {
            var facts = Complete();
            facts.HasInitialCheckpoint = false;

            Assert.That(Row(facts, ChecklistSubject.Checkpoint).Status, Is.EqualTo(ChecklistStatus.Warning));
        }

        [Test]
        public void FlagThreeUnitsAboveGround_WarnsAndCanBeFixed()
        {
            var facts = Complete();
            facts.FlagGroundDistance = 3f;

            var row = Row(facts, ChecklistSubject.Flag);

            Assert.That(row.Status, Is.EqualTo(ChecklistStatus.Warning));
            Assert.That(row.Fix, Is.EqualTo(ChecklistFix.FlagToGround));
        }

        [Test]
        public void FlagHalfAUnitAboveGround_IsOk()
        {
            var facts = Complete();
            facts.FlagGroundDistance = 0.5f;

            Assert.That(Row(facts, ChecklistSubject.Flag).Status, Is.EqualTo(ChecklistStatus.Ok));
        }

        [Test]
        public void FlagWithoutGroundBelow_WarnsWithoutFix()
        {
            var facts = Complete();
            facts.FlagGroundDistance = null;

            var row = Row(facts, ChecklistSubject.Flag);

            Assert.That(row.Status, Is.EqualTo(ChecklistStatus.Warning));
            Assert.That(row.Fix, Is.EqualTo(ChecklistFix.None));
        }

        [Test]
        public void BuriedFlag_WarnsWithoutFix()
        {
            var facts = Complete();
            facts.FlagBuried = true;
            facts.FlagGroundDistance = null;

            var row = Row(facts, ChecklistSubject.Flag);

            Assert.That(row.Status, Is.EqualTo(ChecklistStatus.Warning));
            Assert.That(row.Fix, Is.EqualTo(ChecklistFix.None));
        }

        [Test]
        public void MissingFlag_WarnsWithoutFix()
        {
            var facts = Complete();
            facts.HasRaceFlag = false;

            var row = Row(facts, ChecklistSubject.Flag);

            Assert.That(row.Status, Is.EqualTo(ChecklistStatus.Warning));
            Assert.That(row.Fix, Is.EqualTo(ChecklistFix.None));
        }

        [TestCase(RoomGraphValidator.DuplicateIdKind)]
        [TestCase(RoomGraphValidator.InvalidIdKind)]
        public void BadRoomId_WarnsOnIdRowOnce_AndCanBeFixed(string kind)
        {
            var facts = Complete();
            facts.Issues = new List<RoomIssue> { new RoomIssue { RoomId = 7, Kind = kind, Message = "x" } };

            var items = RoomSetupChecklist.Evaluate(facts);

            var id = items.Single(i => i.Status == ChecklistStatus.Warning);
            Assert.That(id.Subject, Is.EqualTo(ChecklistSubject.RoomId));
            Assert.That(id.Fix, Is.EqualTo(ChecklistFix.RoomId));
        }

        [Test]
        public void AuditIssues_BecomeRows_KeepingWarningAndInfo()
        {
            var facts = Complete();
            facts.Issues = new List<RoomIssue>
            {
                new RoomIssue { RoomId = 7, Kind = RoomGraphValidator.NodeOutsideKind, Message = "node dışarıda" },
                new RoomIssue { RoomId = 7, Kind = RoomGraphValidator.BrokenMainPathKind, Message = "yol", InfoOnly = true }
            };

            var audit = RoomSetupChecklist.Evaluate(facts).Where(i => i.Subject == ChecklistSubject.Audit).ToList();

            Assert.That(audit.Select(i => i.Status), Is.EqualTo(new[] { ChecklistStatus.Warning, ChecklistStatus.Info }));
            Assert.That(audit[0].Text, Does.Contain(RoomGraphValidator.NodeOutsideKind).And.Contain("node dışarıda"));
        }

        [Test]
        public void IssuesFor_TakesOwnAndBothSidesOfAnOverlap()
        {
            var issues = new List<RoomIssue>
            {
                new RoomIssue { RoomId = 15, OtherRoomId = 16, Kind = RoomGraphValidator.OverlapKind },
                new RoomIssue { RoomId = 3, Kind = RoomGraphValidator.NodeOutsideKind }
            };

            Assert.That(RoomSetupChecklist.IssuesFor(issues, 16).Single().RoomId, Is.EqualTo(15));
            Assert.That(RoomSetupChecklist.IssuesFor(issues, 3).Single().Kind, Is.EqualTo(RoomGraphValidator.NodeOutsideKind));
            Assert.That(RoomSetupChecklist.IssuesFor(issues, 0), Is.Empty);
        }
    }
}
