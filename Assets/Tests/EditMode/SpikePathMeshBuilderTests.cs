using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>SZ5: uç başına incelme/kapak bilgisi, iç köşe düzlemleri, yelpaze ölçeği, uç uzatması ve U3 incelme boyu.</summary>
    public class SpikePathMeshBuilderTests
    {
        private const float Half = 0.08f;
        private const float Spike = 1f;

        private static List<Vector2Int> StepCells()
        {
            var cells = new List<Vector2Int>();
            for (int x = 0; x <= 5; x++) cells.Add(new Vector2Int(x, 0));
            cells.Add(new Vector2Int(2, 1));
            cells.Add(new Vector2Int(5, 1));
            cells.Add(new Vector2Int(5, 2));
            return cells;
        }

        private static SubPath Closed(bool forward)
        {
            Assert.IsTrue(SpikeSurfaceCenterline.TryBuild(StepCells(), Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, forward, true, Half, Spike, out var sub));
            return sub;
        }

        private static SubPath Open(Vector2 a, Vector2 b, bool forward)
        {
            Assert.IsTrue(SpikeSurfaceCenterline.TryBuild(StepCells(), Vector2.zero, a, b, forward, false, Half, Spike, out var sub));
            return sub;
        }

        [Test]
        public void EndFlags_ClosedAndWallAreNotOpen_FaceAndOuterCornerAre()
        {
            Assert.That(Closed(false).StartOpen || Closed(false).EndOpen, Is.False, "halkada uç yok");

            var face = Open(new Vector2(0.5f, 1f), new Vector2(1.5f, 1f), true);
            Assert.That(face.StartOpen && face.EndOpen, Is.True, "yüz ortasında biten uç açık");

            var wall = new SubPath { Samples = face.Samples, Length = face.Length, StartEnd = SurfaceEndKind.Wall, EndEnd = SurfaceEndKind.OuterCorner };
            Assert.That(wall.StartOpen, Is.False, "duvara dayanan uç: incelme ve kapak yok");
            Assert.That(wall.EndOpen, Is.True, "dış köşede biten uç açık");

            var arc = SpikePathMath.BuildSubPaths(SpikePathShape.Arc, new Vector2(2f, 2f), 0f, 0f, new List<Vector2> { new(0f, 90f) })[0];
            Assert.That(arc.StartOpen && arc.EndOpen, Is.True, "yay ucu açık (varsayılan)");
        }

        [Test]
        public void KillBand_SharesEndInfoWithMesh_NoTaperAtWallEnd()
        {
            var face = Open(new Vector2(0.5f, 1f), new Vector2(1.5f, 1f), true);
            var wall = new SubPath { Samples = face.Samples, Length = face.Length, StartEnd = SurfaceEndKind.Wall, EndEnd = SurfaceEndKind.Face };

            Assert.That(SpikeKillBand.EdgeDistance(wall, 0.1f), Is.EqualTo(wall.Length - 0.1f).Within(1e-5f), "Wall ucundan ölçülmez");
            Assert.That(SpikeKillBand.EdgeDistance(face, 0.1f), Is.EqualTo(0.1f).Within(1e-5f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CornerPlanes_InnerCornerSamplesSeeTheOtherWallHalfBodyBeyond(bool forward)
        {
            var sub = Closed(forward);
            SpikePathMeshBuilder.CornerPlanes(sub, Half, out var back, out var ahead);

            for (int i = 0; i < sub.Samples.Count; i++)
            {
                if (sub.Samples[i].Slide < 0f) Assert.That(ahead[i], Is.EqualTo(sub.Samples[i].S + Half).Within(1e-4f), "gelen yüz: ön duvar S + halfBody'de");
                if (sub.Samples[i].Slide > 0f) Assert.That(back[i], Is.EqualTo(sub.Samples[i].S - Half).Within(1e-4f), "giden yüz: arka duvar S - halfBody'de");
            }

            // Halkada her örneğin iki yanında bir köşe vardır (adım şeklinde iç köşe var).
            Assert.That(ahead.All(a => a < SpikePathMeshBuilder.NoPlane), Is.True);
            Assert.That(back.All(b => b > -SpikePathMeshBuilder.NoPlane), Is.True);
        }

        [Test]
        public void CornerPlanes_NoInnerCorner_NoLimit()
        {
            var line = SpikePathMath.BuildSubPaths(SpikePathShape.Line, Vector2.zero, 0f, 6f, new List<Vector2>())[0];
            SpikePathMeshBuilder.CornerPlanes(line, Half, out var back, out var ahead);

            Assert.That(back.All(b => b == -SpikePathMeshBuilder.NoPlane), Is.True);
            Assert.That(ahead.All(a => a == SpikePathMeshBuilder.NoPlane), Is.True);
        }

        [Test]
        public void OpenFaceEnds_ExtendedByEndExtension_StripWidthNeverGrows()
        {
            var sub = Open(new Vector2(0.5f, 1f), new Vector2(1.5f, 1f), true);
            var mesh = new Mesh();
            float extentOut = Half + 0.1f + Spike * SpikePathMath.SpikeReach;
            SpikePathMeshBuilder.Build(mesh, new[] { sub }, extentOut, Half, Half);
            var uv = new List<Vector2>();
            mesh.GetUVs(0, uv);
            var v = mesh.vertices;

            Assert.That(v.Length, Is.EqualTo(4), "düz yüz: iki satır");
            Assert.That(uv[0].x, Is.EqualTo(-SpikePathMeshBuilder.EndExtension).Within(1e-4f));
            Assert.That(uv[2].x, Is.EqualTo(sub.Length + SpikePathMeshBuilder.EndExtension).Within(1e-4f));
            for (int row = 0; row < 2; row++)
                Assert.That(Vector3.Distance(v[row * 2], v[row * 2 + 1]), Is.EqualTo(extentOut + Half).Within(1e-4f), "uçta şerit genişlemez, kıvrılmaz");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void WallEnd_IsNotExtended()
        {
            var face = Open(new Vector2(0.5f, 1f), new Vector2(1.5f, 1f), true);
            var wall = new SubPath { Samples = face.Samples, Length = face.Length, StartEnd = SurfaceEndKind.Wall, EndEnd = SurfaceEndKind.Wall };
            var mesh = new Mesh();
            SpikePathMeshBuilder.Build(mesh, new[] { wall }, 1.2f, Half, Half);
            var uv = new List<Vector2>();
            mesh.GetUVs(0, uv);

            Assert.That(uv[0].x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(uv[2].x, Is.EqualTo(wall.Length).Within(1e-4f));
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void FanScale_OnlyOnArcRows_StraightFacesKeepScaleOne()
        {
            var sub = Closed(true);
            var mesh = new Mesh();
            float extentOut = Half + 0.1f + Spike * SpikePathMath.SpikeReach;
            SpikePathMeshBuilder.Build(mesh, new[] { sub }, extentOut, Half, Half);
            var extra = new List<Vector4>();
            mesh.GetUVs(3, extra);

            // Yelpaze: dış satır λ = (Half + extentOut) / FanRef, iç satır (yüzeyde) 0.
            float fan = sub.Samples.First(s => s.FanRef > 0f).FanRef;
            Assert.That(extra.Any(e => Mathf.Abs(e.x - (Half + extentOut) / fan) < 1e-3f), Is.True, "yelpaze dış kenarı");
            Assert.That(extra.Any(e => Mathf.Abs(e.x) < 1e-4f), Is.True, "yelpaze iç kenarı (köşe noktası) 0");

            // Ardışık iki satırın dış λ'sı ya eşit ya da aynı konumda (geçiş çifti): düz yüz kendi ölçeğini korur.
            var v = mesh.vertices;
            for (int r = 0; r + 1 < v.Length / 2; r++)
            {
                bool samePlace = Vector3.Distance(v[r * 2], v[(r + 1) * 2]) < 1e-5f;
                bool sameScale = Mathf.Abs(extra[r * 2].x - extra[(r + 1) * 2].x) < 1e-4f;
                Assert.That(samePlace || sameScale, Is.True, $"satır {r}: λ düz yüz boyunca karışıyor");
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void LateralScale_StraightIsOne_FanGrowsWithRadius()
        {
            Assert.That(SpikePathMeshBuilder.LateralScale(0f, Half, 1f), Is.EqualTo(1f));
            Assert.That(SpikePathMeshBuilder.LateralScale(0.58f, Half, 0.5f), Is.EqualTo((Half + 0.5f) / 0.58f).Within(1e-5f));
            Assert.That(SpikePathMeshBuilder.LateralScale(0.58f, Half, -Half), Is.EqualTo(0f).Within(1e-5f), "köşe noktasında yanal ölçek 0");
        }

        [Test]
        public void SurfaceTaperLength_IsShortAndOnlyForSurface()
        {
            var go = new GameObject("TaperTest");
            var sp = go.AddComponent<SpikePath>();
            sp.taperLength = 3f;
            sp.shape = SpikePathShape.Line;
            Assert.That(sp.EffectiveTaperLength, Is.EqualTo(3f), "çizgide mevcut ayar");
            sp.shape = SpikePathShape.Surface;
            Assert.That(sp.EffectiveTaperLength, Is.EqualTo(0.8f), "Duvar: U3 kısa incelme");
            Object.DestroyImmediate(go);
        }
    }
}
