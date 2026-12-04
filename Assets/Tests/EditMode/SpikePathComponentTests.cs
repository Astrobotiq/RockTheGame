using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class SpikePathComponentTests
    {
        private SpikePath sp;
        private SpikePathSettingsSO settings;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<SpikePathSettingsSO>();
            settings.softKillFraction = 0.35f;
            settings.quartzKillFraction = 0.2f;
            settings.endInset = 0.4f;
            sp = new GameObject("SpikePathTest").AddComponent<SpikePath>();
            sp.settings = settings;
            // Beklenen sayılar bu ölçülere göre; bileşenin varsayılanlarından bağımsız.
            sp.spikeHeight = 0.6f;
            sp.coreThickness = 0.24f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(sp.gameObject);
            Object.DestroyImmediate(settings);
        }

        [Test]
        public void TwoRanges_TwoTriggerEdgeColliders_WithBandRadius()
        {
            // Both, Soft: k = .12 + .6*.35
            sp.visibleRanges = new List<Vector2> { new(0, 90), new(180, 270) };
            sp.Rebuild();

            var cols = sp.GetComponents<EdgeCollider2D>();
            Assert.That(cols.Length, Is.EqualTo(2));
            foreach (var c in cols)
            {
                Assert.That(c.isTrigger, Is.True);
                Assert.That(c.edgeRadius, Is.EqualTo(.33f).Within(1e-4f));
            }
        }

        [Test]
        public void RangeCountShrinks_ExtraCollidersRemoved()
        {
            sp.visibleRanges = new List<Vector2> { new(0, 60), new(120, 180), new(240, 300) };
            sp.Rebuild();
            sp.visibleRanges = new List<Vector2> { new(0, 60) };
            sp.Rebuild();

            Assert.That(sp.GetComponents<EdgeCollider2D>().Length, Is.EqualTo(1));
        }

        [Test]
        public void TinyRange_NoColliderNoException()
        {
            sp.radii = new Vector2(1f, 1f);
            sp.visibleRanges = new List<Vector2> { new(0, 10) };

            Assert.DoesNotThrow(() => sp.Rebuild());
            Assert.That(sp.GetComponents<EdgeCollider2D>().Length, Is.EqualTo(0));
        }

        [Test]
        public void NoValidRange_WithDeathZone_LeavesNoActiveKillArea()
        {
            // DeathZone son Collider2D'nin silinmesine izin vermez: eski öldürme alanı açık kalmamalı.
            sp.Rebuild();
            sp.gameObject.AddComponent<DeathZone>();

            sp.radii = new Vector2(1f, 1f);
            sp.visibleRanges = new List<Vector2> { new(0, 10) };
            sp.Rebuild();
            Assert.That(sp.GetComponents<EdgeCollider2D>().Count(c => c.enabled), Is.EqualTo(0));

            sp.visibleRanges = new List<Vector2>();
            sp.Rebuild();
            Assert.That(sp.GetComponents<EdgeCollider2D>().Count(c => c.enabled), Is.EqualTo(1));
        }

        [Test]
        public void Mesh_HasUvChannels_AndCoversSpikes()
        {
            sp.Rebuild();
            var m = sp.GetComponent<MeshFilter>().sharedMesh;
            var uv = new List<Vector2>();
            m.GetUVs(0, uv);

            Assert.That(m.vertexCount, Is.GreaterThan(0));
            Assert.That(uv.Max(v => v.y), Is.GreaterThanOrEqualTo(.12f + .6f)); // dışa: gövde + diken boyu sığar
        }

        [Test]
        public void SmallRadius_ShortensInnerSpikes()
        {
            sp.radii = new Vector2(1f, 1f);
            sp.Rebuild();
            var uv = new List<Vector2>();
            sp.GetComponent<MeshFilter>().sharedMesh.GetUVs(0, uv);

            Assert.That(sp.InnerExtentClamped, Is.True);
            Assert.That(uv.Min(v => v.y), Is.GreaterThanOrEqualTo(-.9f - 1e-4f)); // 0.9 * yarıçap
            var band = sp.CurrentKillBand;
            Assert.That(band.y - band.x, Is.LessThan(.12f + .6f * .35f)); // iç kenar kısalan dikenle gelir
        }

        [Test]
        public void QuartzStyle_UsesQuartzKillFraction()
        {
            sp.style = SpikeStyle.Quartz;
            sp.Rebuild();

            Assert.That(sp.CurrentKillBand.y, Is.EqualTo(.12f + .6f * .2f).Within(1e-4f));
        }
    }
}
