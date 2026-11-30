using New_Scripts.Collectible;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>
    /// Kavanoz zinciri level tasarımı için: kavanoz taşınınca zincir onu izler, tavan noktaları yerinde kalır;
    /// "tavana bağla" tavanı bulur (tek zincir düz yukarı, V iki yana).
    /// </summary>
    public class FairyJarChainTests
    {
        private const int GroundLayer = 6;

        private GameObject _room, _jar, _ceiling;
        private FairyJarChain _chain;
        private LineRenderer _line;

        [SetUp]
        public void SetUp()
        {
            _room = new GameObject("Room");
            _room.transform.position = new Vector3(100f, 50f, 0f);

            _ceiling = new GameObject("Ceiling") { layer = GroundLayer };
            _ceiling.transform.SetParent(_room.transform, false);
            _ceiling.transform.localPosition = new Vector3(0f, 8.5f, 0f); // alt yüzü yerel y = 8
            _ceiling.AddComponent<BoxCollider2D>().size = new Vector2(40f, 1f);

            _jar = new GameObject("Jar") { layer = GroundLayer };
            _jar.transform.SetParent(_room.transform, false);
            _jar.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 1f);
            var lineGo = new GameObject("Chain");
            lineGo.transform.SetParent(_jar.transform, false);
            _line = lineGo.AddComponent<LineRenderer>();
            _chain = _jar.AddComponent<FairyJarChain>();
            _chain.Configure(_line, (LayerMask)(1 << GroundLayer), new Vector2(0f, 0.5f));
            Physics2D.SyncTransforms();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_room);

        /// <summary>Çizgi noktası dünya uzayında (çizgi kavanoza göre yerel saklanır).</summary>
        private Vector3 P(int i) => _line.transform.TransformPoint(_line.GetPosition(i));

        private static void AssertV(Vector3 expected, Vector3 actual, string msg)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(1e-3f), msg + $" x; beklenen {expected}, gelen {actual}");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(1e-3f), msg + $" y; beklenen {expected}, gelen {actual}");
        }

        [Test]
        public void SingleAttachHangsStraightUpToCeiling()
        {
            _chain.Layout = FairyJarChainLayout.Single;
            Assert.IsTrue(_chain.AttachToCeiling(), "Tavan bulunmalı");

            Assert.AreEqual(2, _line.positionCount);
            AssertV(new Vector3(100f, 58f), P(0), "tavan ucu");
            AssertV(new Vector3(100f, 50.5f), P(1), "kavanoz ucu");
        }

        [Test]
        public void VAttachIsSymmetricAroundJar()
        {
            _chain.Layout = FairyJarChainLayout.V;
            Assert.IsTrue(_chain.AttachToCeiling());

            Assert.AreEqual(3, _line.positionCount);
            Vector3 left = P(0), mid = P(1), right = P(2);
            AssertV(new Vector3(100f, 50.5f), mid, "orta");
            Assert.That(left.y, Is.EqualTo(58f).Within(1e-3f), "sol tavanda");
            Assert.That(right.y, Is.EqualTo(58f).Within(1e-3f), "sağ tavanda");
            Assert.That(100f - left.x, Is.EqualTo(right.x - 100f).Within(1e-3f), "kavanoz tam ortada");
            Assert.Greater(right.x - 100f, 1f, "iki yana açılmalı");
        }

        [Test]
        public void MovingJarKeepsAnchorsAndChainFollows()
        {
            _chain.Layout = FairyJarChainLayout.Single;
            _chain.AutoAttach = false;
            _chain.AttachToCeiling();

            _jar.transform.position += new Vector3(2f, -1f, 0f);
            _chain.Redraw();

            AssertV(new Vector3(100f, 58f), P(0), "tavan noktası yerinde kalmalı");
            AssertV(new Vector3(102f, 49.5f), P(1), "zincir kavanozu izlemeli");
        }

        [Test]
        public void AutoAttachReattachesWhenJarMoves()
        {
            _chain.Layout = FairyJarChainLayout.Single;
            _chain.AutoAttach = true;
            _chain.AttachToCeiling();

            _jar.transform.position += new Vector3(3f, 0f, 0f);
            Physics2D.SyncTransforms();
            _chain.Refresh();

            AssertV(new Vector3(103f, 58f), P(0), "tavan noktası kavanozun üstüne taşınmalı");
        }

        [Test]
        public void MovingRoomCarriesAnchors()
        {
            _chain.Layout = FairyJarChainLayout.Single;
            _chain.AutoAttach = false;
            _chain.AttachToCeiling();

            _room.transform.position += new Vector3(10f, 0f, 0f);
            _chain.Redraw();

            AssertV(new Vector3(110f, 58f), P(0), "oda taşınınca tavan noktası da gelmeli");
        }

        [Test]
        public void NoCeilingKeepsPreviousAnchors()
        {
            _chain.Layout = FairyJarChainLayout.Single;
            _chain.AttachToCeiling();
            Object.DestroyImmediate(_ceiling);
            Physics2D.SyncTransforms();

            Assert.IsFalse(_chain.AttachToCeiling(), "Tavan yokken bağlanmamalı");
            AssertV(new Vector3(100f, 58f), P(0), "eski nokta korunmalı");
        }
    }
}
