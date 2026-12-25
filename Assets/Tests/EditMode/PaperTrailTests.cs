using New_Scripts.Player.Visual;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Kâğıt iz: yoldan geçer, ömrü dolunca biter, eski kenarı oyuncu ilerlerken yerinde kalır.</summary>
    public class PaperTrailTests
    {
        private const float Step = 1f / 60f;
        private GameObject _parent;
        private PaperTrail _trail;
        private PaperTrailStyle _style;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("PaperTrailTest");
            _style = new PaperTrailStyle();
            _trail = new PaperTrail(_parent.transform, _style, null, "Default", 0);
        }

        [TearDown]
        public void TearDown()
        {
            _trail.Dispose();
            Object.DestroyImmediate(_parent);
        }

        private Mesh Mesh => _parent.GetComponentInChildren<MeshFilter>().sharedMesh;
        private bool Visible => _parent.GetComponentInChildren<MeshRenderer>().enabled;

        private void Move(int from, int to)
        {
            for (int i = from; i <= to; i++)
            {
                _trail.Add(new Vector2(i * 0.5f, 0f), Step);
                _trail.Age(Step, true);
            }
            _trail.Rebuild();
        }

        [Test]
        public void Trail_CoversPath_WithOutline()
        {
            Move(0, 9);

            Assert.IsTrue(Visible);
            Assert.AreEqual(4.5f + _style.PaperEdge * 2f, Mesh.bounds.max.x, 0.01f);
            Assert.AreEqual(-_style.PaperEdge * 2f, Mesh.bounds.min.x, 0.01f);
            Assert.LessOrEqual(Mesh.bounds.max.y, _style.HalfWidth * 1.15f * _style.Spread + _style.PaperEdge * 2f);
        }

        [Test]
        public void Trail_Disappears_AfterItsLife_AndCanBeReused()
        {
            Move(0, 9);
            for (float t = 0f; t < _style.Seconds + Step; t += Step) _trail.Age(Step);
            _trail.Rebuild();
            Assert.IsFalse(_trail.IsAlive);
            Assert.IsFalse(Visible);

            _trail.Add(new Vector2(50f, 0f), Step);
            _trail.Add(new Vector2(51f, 0f), Step);
            _trail.Rebuild();
            Assert.Greater(Mesh.bounds.min.x, 49f, "eski ize bağlanmaz");
        }

        [TestCase(TrailShape.Ribbon)]
        [TestCase(TrailShape.Brush)]
        public void OtherShapes_StayNearPath_AndFade(TrailShape shape)
        {
            _style.Shape = shape;
            _style.Strands = shape == TrailShape.Brush ? 11 : 3;
            Move(0, 9);

            Assert.IsTrue(Visible);
            Assert.AreEqual(4.5f, Mesh.bounds.max.x, 0.2f);
            Assert.AreEqual(0f, Mesh.bounds.min.x, 0.2f);
            Assert.Less(Mesh.bounds.extents.y, _style.HalfWidth * 1.6f);

            for (float t = 0f; t < _style.Seconds + Step; t += Step) _trail.Age(Step);
            _trail.Rebuild();
            Assert.IsFalse(Visible);
        }

        [Test]
        public void Trail_WithoutMovement_DrawsNothing()
        {
            _trail.Add(Vector2.zero, Step);
            _trail.Add(Vector2.zero, Step);
            _trail.Rebuild();

            Assert.IsFalse(Visible);
        }

        [Test]
        public void ToothPattern_StaysInWorld_WhenPlayerMovesOn()
        {
            Move(0, 6);
            float before = ToothAt(1.35f);
            _trail.Add(new Vector2(3.5f, 0f), Step); // yaşlanmadan uzar: yalnız desenin yeri sınanır
            _trail.Rebuild();

            Assert.AreEqual(before, ToothAt(1.35f), 1e-3f);
        }

        [TestCase(TrailShape.Paper, false)]
        [TestCase(TrailShape.Ribbon, true)]
        [TestCase(TrailShape.Brush, false)]
        public void Flat_DrawsOneTone_FrontFirst_AndLeavesTheOriginalAlone(TrailShape shape, bool hasGaps)
        {
            var original = new PaperTrailStyle { Shape = shape, CopyInterval = 0.1f };
            _style = original.Flat(0.75f, 0.65f);
            _trail.Dispose();
            _trail = new PaperTrail(_parent.transform, _style, null, "Default", 0);
            Mesh mesh = _parent.GetComponentsInChildren<MeshFilter>()[1].sharedMesh;
            Move(0, 9);

            Color[] colors = mesh.colors;
            Assert.IsNotEmpty(colors);
            Assert.AreEqual(1f, colors[0].a, "önde görünen dolu şerit önce çizilir");
            Assert.AreEqual(hasGaps, System.Array.Exists(colors, c => c.a == 0f), "mürekkep çizginin yerinde boşluk");
            foreach (Color c in colors) Assert.AreEqual(Color.white, new Color(c.r, c.g, c.b), "renk malzemeden gelir");

            Assert.IsFalse(original.IsFlat);
            Assert.AreEqual(original.HalfWidth * 0.75f, _style.HalfWidth, 1e-4f);
            Assert.AreEqual(original.Seconds * 0.65f, _style.Seconds, 1e-4f);
            Assert.AreEqual(0f, _style.CopyInterval);
        }

        private float ToothAt(float x)
        {
            float best = float.MaxValue, y = 0f;
            foreach (Vector3 v in Mesh.vertices)
            {
                if (v.y <= 0f || Mathf.Abs(v.x - x) > best) continue;
                if (Mathf.Abs(v.x - x) < best) y = 0f;
                best = Mathf.Abs(v.x - x);
                y = Mathf.Max(y, v.y);
            }
            return y;
        }
    }
}
