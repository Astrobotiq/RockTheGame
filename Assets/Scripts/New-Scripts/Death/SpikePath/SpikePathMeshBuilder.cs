using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Alt yollardan şerit mesh kurar. Shader şekli bilmez, yalnız şunları okur:
    /// UV0 = (s, n), UV1 = (L, kapalı mı, S=0 ucu açık mı, S=L ucu açık mı), UV2 = orta çizginin yerel teğeti,
    /// UV3 = (yanal ölçek λ, arkadaki iç köşe düzleminin S'si, öndeki iç köşe düzleminin S'si).
    /// Duvar şeklinde köşegen birleşimlerinde s, <see cref="PathSample.Slide"/> ile köşe başına kaydırılır.
    /// </summary>
    public static class SpikePathMeshBuilder
    {
        /// <summary>İç köşe düzlemi yok: shader o yönde diken boyunu sınırlamaz.</summary>
        public const float NoPlane = 1e4f;
        /// <summary>Açık uçlarda şeridin uzatıldığı pay: yuvarlak kapağın konturu mesh dışına kesilmesin.</summary>
        public const float EndExtension = 0.2f;

        public static void Build(Mesh mesh, IReadOnlyList<SubPath> paths, float extentOut, float extentIn, float halfBody = 0f)
        {
            var vertices = new List<Vector3>();
            var pathCoords = new List<Vector2>();
            var pathInfo = new List<Vector4>();
            var tangents = new List<Vector2>();
            var extra = new List<Vector4>();
            var triangles = new List<int>();

            foreach (var path in paths)
            {
                var info = new Vector4(path.Length, path.Closed ? 1f : 0f, path.StartOpen ? 1f : 0f, path.EndOpen ? 1f : 0f);
                CornerPlanes(path, halfBody, out float[] back, out float[] ahead);
                int count = path.Samples.Count;
                int rows = 0;

                void Row(int i, float fanRef, float shift)
                {
                    PathSample sample = path.Samples[i];
                    Vector2 position = sample.Position + sample.Tangent * shift;
                    float s = sample.S + shift;
                    vertices.Add(position + sample.Normal * extentOut);
                    vertices.Add(position - sample.Normal * extentIn);
                    pathCoords.Add(new Vector2(s + sample.Slide * extentOut, extentOut));
                    pathCoords.Add(new Vector2(s - sample.Slide * extentIn, -extentIn));
                    pathInfo.Add(info);
                    pathInfo.Add(info);
                    tangents.Add(sample.Tangent);
                    tangents.Add(sample.Tangent);
                    extra.Add(new Vector4(LateralScale(fanRef, halfBody, extentOut), back[i], ahead[i], 0f));
                    extra.Add(new Vector4(LateralScale(fanRef, halfBody, -extentIn), back[i], ahead[i], 0f));
                    if (rows++ > 0)
                    {
                        int a = vertices.Count - 4;
                        triangles.AddRange(new[] { a, a + 2, a + 1, a + 2, a + 3, a + 1 });
                    }
                }

                for (int i = 0; i < count; i++)
                {
                    float fan = path.Samples[i].FanRef;
                    float shift = i == 0 && path.StartOpen ? -EndExtension : i == count - 1 && path.EndOpen ? EndExtension : 0f;
                    if (i > 0)
                    {
                        // Düz yüz ile yelpaze arasında λ köşe köşe karıştırılırsa bütün yüz bozulur: geçişte aynı konuma
                        // iki satır konur, düz yüzün kenarı kendi ölçeğini (1) korur.
                        float prevFan = path.Samples[i - 1].FanRef;
                        if (prevFan <= 0f && fan > 0f) Row(i, 0f, 0f);
                        else if (prevFan > 0f && fan <= 0f) Row(i - 1, 0f, 0f);
                    }
                    Row(i, fan, shift);
                }
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, pathCoords);
            mesh.SetUVs(1, pathInfo);
            mesh.SetUVs(2, tangents);
            mesh.SetUVs(3, extra);
            mesh.SetTriangles(triangles, 0);
        }

        /// <summary>
        /// Yelpazede (dış köşe yayı) S, referans yarıçapla ilerler: merkez çizgisinden <paramref name="offset"/> uzaktaki
        /// bir noktada S'nin bir birimi gerçekte (halfBody + offset) / fanRef birimdir. Düz yüzde 1.
        /// </summary>
        public static float LateralScale(float fanRef, float halfBody, float offset)
        {
            return fanRef > 0f ? Mathf.Max(0f, (halfBody + offset) / fanRef) : 1f;
        }

        /// <summary>
        /// Her örnek için komşu iç köşelerin düzlemleri, o örneğin S ekseninde: arkadaki köşede duvar yüzeyi S - halfBody'de,
        /// öndekinde S + halfBody'dedir (orta çizgi yüzeyden halfBody dışarıda). Yoksa <see cref="NoPlane"/>.
        /// Köşe örnekleri <see cref="PathSample.Slide"/> ≠ 0 olanlardır; aynı köşedeki gelen yüz örneği (Slide &lt; 0) köşeyi
        /// önünde, giden yüz örneği (Slide &gt; 0) arkasında sayar. Kapalı halkada köşeler bir tur öteye de kopyalanır.
        /// </summary>
        public static void CornerPlanes(SubPath path, float halfBody, out float[] back, out float[] ahead)
        {
            var samples = path.Samples;
            back = new float[samples.Count];
            ahead = new float[samples.Count];

            var corners = new List<float>();
            foreach (PathSample sample in samples)
            {
                if (sample.Slide == 0f) continue;
                corners.Add(sample.S);
                if (path.Closed)
                {
                    corners.Add(sample.S - path.Length);
                    corners.Add(sample.S + path.Length);
                }
            }

            for (int i = 0; i < samples.Count; i++)
            {
                float s = samples[i].S;
                float slide = samples[i].Slide;
                float b = -NoPlane, a = NoPlane;
                foreach (float c in corners)
                {
                    if (c < s || (c == s && slide > 0f)) b = Mathf.Max(b, c - halfBody);
                    if (c > s || (c == s && slide < 0f)) a = Mathf.Min(a, c + halfBody);
                }

                back[i] = b;
                ahead[i] = a;
            }
        }
    }
}
