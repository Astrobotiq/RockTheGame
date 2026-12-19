using System.Collections.Generic;
using New_Scripts.Editor;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Hayalet ekranı denetimi (docs/hayalet-ekran-plani.md, HE6).</summary>
    public class GhostScreenAuditTests
    {
        private static readonly Rect[] Rects = { new Rect(0f, 0f, 20f, 10f), new Rect(10f, 10f, 10f, 10f) };

        private static (string, Vector2, bool)[] Node(float x, float y, bool normal = true) =>
            new[] { ("node", new Vector2(x, y), normal) };

        // 1 sn aralıklı kareler: konum x = 2 + i; 2. karede sağ kanca verilen noktada.
        private static GhostRecording Recording(Vector2? rightAnchor = null)
        {
            var r = new GhostRecording(1f) { Duration = 4f };
            for (int i = 0; i <= 4; i++)
                r.Frames.Add(new RecordedFrame
                {
                    Position = new Vector2(2f + i, 3f),
                    RightAnchor = i == 2 ? rightAnchor : null
                });
            return r;
        }

        private static List<string> Check(GhostRecording r, (string, Vector2, bool)[] nodes, float trimStart = 0f,
            float trimEnd = 0f) => GhostScreenAudit.Check(r, trimStart, trimEnd, nodes, Rects);

        [Test]
        public void AnchorOnNode_PathInsidePanel_NoWarnings()
        {
            CollectionAssert.IsEmpty(Check(Recording(new Vector2(8f, 5f)), Node(8.5f, 5f)));
        }

        [Test]
        public void NodeMovedAway_AsksToRecordAgain()
        {
            var warnings = Check(Recording(new Vector2(8f, 5f)), Node(8.7f, 5f));

            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("node oynatılmış, yeniden kaydet", warnings[0]);
        }

        [Test]
        public void OtherNodeType_Warns_EvenWithoutRecording()
        {
            var warnings = Check(null, Node(8f, 5f, normal: false));

            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("Node-Normal değil", warnings[0]);
        }

        [Test]
        public void PathOutsidePanel_WarnsOnce()
        {
            var r = Recording();
            for (int i = 3; i <= 4; i++)
            {
                RecordedFrame f = r.Frames[i];
                f.Position = new Vector2(30f, 3f);
                r.Frames[i] = f;
            }

            var warnings = Check(r, Node(8f, 5f));

            Assert.AreEqual(1, warnings.Count);
            StringAssert.Contains("panonun dışına", warnings[0]);
        }

        [Test]
        public void TrimmedAwayFrames_AreIgnored([Values] bool fromStart)
        {
            var r = Recording(new Vector2(8f, 5f)); // 2. saniyede node'suz tutunma
            RecordedFrame first = r.Frames[0];
            first.Position = new Vector2(-5f, 3f);
            r.Frames[0] = first;

            // Baştan 3 sn: ilk kare ve tutunma dışarıda. Sondan 3 sn: yalnız ilk iki kare kalır (ilk kare dışarıda).
            var warnings = fromStart ? Check(r, Node(50f, 50f), 3f) : Check(r, Node(50f, 50f), 1f, 3f);

            CollectionAssert.IsEmpty(warnings);
        }
    }
}
