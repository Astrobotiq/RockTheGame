using System.Collections.Generic;
using New_Scripts.Editor;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Yakinsak yercekimi siniri denetiminin geometrisi (docs/yercekimi-sinir-titreme-plani.md GT5).</summary>
    public class GravityBoundaryAuditTests
    {
        private static readonly Rect UpBelow = new Rect(-20f, -40f, 40f, 40f); // ust kenar y = 0

        private static List<UnsupportedEdge> Run(GravityZoneBox[] zones, params Rect[] supports) =>
            GravityBoundaryAudit.UnsupportedConvergentEdges(zones, supports);

        [Test]
        public void UpZone_OpenAbove_NoSupport_Warns()
        {
            var edges = Run(new[] { new GravityZoneBox(UpBelow, true, false) });
            Assert.AreEqual(1, edges.Count);
            Assert.AreEqual(-20f, edges[0].XMin);
            Assert.AreEqual(20f, edges[0].XMax);
            Assert.AreEqual(0f, edges[0].Y);
        }

        [Test]
        public void DownZone_NeverWarns() =>
            Assert.IsEmpty(Run(new[] { new GravityZoneBox(UpBelow, false, false) }));

        [Test]
        public void FullWidthFloorAtEdge_NoWarning() =>
            Assert.IsEmpty(Run(new[] { new GravityZoneBox(UpBelow, true, false) }, new Rect(-30f, -1f, 60f, 1f)));

        [Test]
        public void PartialSupport_ReportsOnlyTheGap()
        {
            var edges = Run(new[] { new GravityZoneBox(UpBelow, true, false) }, new Rect(-20f, -1f, 30f, 1f));
            Assert.AreEqual(1, edges.Count);
            Assert.AreEqual(10f, edges[0].XMin);
            Assert.AreEqual(20f, edges[0].XMax);
        }

        [Test]
        public void SupportFarBelowTheEdge_DoesNotCount() =>
            Assert.AreEqual(1, Run(new[] { new GravityZoneBox(UpBelow, true, false) }, new Rect(-30f, -12f, 60f, 1f)).Count);

        [Test]
        public void UpZoneContinuesAbove_IsNotConvergent()
        {
            // Alttaki bolgenin ustu de Up: sinir yok. (Ustteki bolgenin kendi ust kenari ayri bir sinir.)
            var edges = Run(new[]
            {
                new GravityZoneBox(UpBelow, true, false),
                new GravityZoneBox(new Rect(-20f, 0f, 40f, 10f), true, false),
            });
            Assert.AreEqual(1, edges.Count);
            Assert.AreEqual(1, edges[0].ZoneIndex);
        }

        [Test]
        public void DownZoneAbove_IsConvergent() =>
            Assert.AreEqual(1, Run(new[]
            {
                new GravityZoneBox(UpBelow, true, false),
                new GravityZoneBox(new Rect(-20f, 0f, 40f, 10f), false, false),
            }).Count);

        [Test]
        public void Flippable_ChecksBothDirections()
        {
            // Yazilan Down ama node cevirince Up olur: yalnizca cevrilmis durumda uyarir.
            var edges = Run(new[] { new GravityZoneBox(UpBelow, false, true) });
            Assert.AreEqual(1, edges.Count);
            Assert.IsTrue(edges[0].WhenFlipped);

            // Yazilan Up: ikisi de denetlenir; cevrilince Down olacagi icin yalnizca yazilan durum uyarir.
            edges = Run(new[] { new GravityZoneBox(UpBelow, true, true) });
            Assert.AreEqual(1, edges.Count);
            Assert.IsFalse(edges[0].WhenFlipped);
        }

        [Test]
        public void TinyGap_IsIgnored() =>
            Assert.IsEmpty(Run(new[] { new GravityZoneBox(UpBelow, true, false) },
                new Rect(-20f, -1f, 19.8f, 1f), new Rect(0.2f, -1f, 19.8f, 1f)));
    }
}
