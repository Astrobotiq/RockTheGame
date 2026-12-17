using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Öldürme bandının kesiti ve poligonu (plan docs/spikepath-zemin-uyumu-plani.md §6.1 ve §6.3). Saf mantık.
    /// Bant her açık uca kadar gider, uçlarda yüzeye dik düz kesilir (kısaltma yok). Dikenin incelen kısmında dış kenar
    /// shader'ın diken boyu için kullandığı incelmeyle (<see cref="Taper"/>) daralır ama hiçbir zaman gövdenin/yüzeyin
    /// altına inmez: görünür bir şey olan her yer öldürür, görünmeyen yer öldürmez.
    /// </summary>
    public static class SpikeKillBand
    {
        /// <summary>İncelen kısımda dikenli kenarın merkez çizgisinden (Duvar'da yüzeyden) en az uzaklığı.</summary>
        public const float MinEdge = 0.12f;
        /// <summary>Duvar'da iç kenarın yüzeyin içine girdiği pay: karo ile bant arasında boşluk kalmasın.</summary>
        public const float SurfaceInset = 0.02f;
        /// <summary>İncelen kısımda bant kesitinin ek örnek aralığı (düz yolda yalnız iki örnek var).</summary>
        public const float TaperStep = 0.1f;

        /// <summary>Bir yolun kesit parametreleri; hepsi yerel uzay birimindedir.</summary>
        public struct Profile
        {
            public float HalfCore;
            /// <summary>Dışa (normal yönünde) tam boy öldürme payı: diken boyu × killFraction; yönde diken yoksa 0.</summary>
            public float OutSpike;
            /// <summary>İçe tam boy öldürme payı; yönde diken yoksa 0.</summary>
            public float InSpike;
            public float TaperLength;
            /// <summary>Duvar şekli: orta çizgi yüzeyden HalfCore dışarıda, bant yüzeyin <see cref="SurfaceInset"/> içinden başlar.</summary>
            public bool Surface;
            /// <summary>İç kenarın orta çizgiden en çok uzaklığı (küçük yarıçapta kendini kesmesin); sonsuz = sınırsız.</summary>
            public float InnerLimit;
        }

        /// <summary>Shader'ın <c>taper()</c> fonksiyonu: uçtan <paramref name="edge"/> uzaklıkta diken boyu çarpanı (0..1).</summary>
        public static float Taper(float edge, float length)
        {
            if (length <= 0f) return edge >= 0f ? 1f : 0f;
            float t = Mathf.Clamp01(edge / length);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Yolun S konumunda uca uzaklık. Kapalı yolda ve <see cref="SurfaceEndKind.Wall"/> ucunda incelme yoktur
        /// (sonsuz uzaklık).
        /// </summary>
        public static float EdgeDistance(SubPath path, float s)
        {
            if (path.Closed) return float.PositiveInfinity;
            float fromStart = path.StartEnd == SurfaceEndKind.Wall ? float.PositiveInfinity : s;
            float fromEnd = path.EndEnd == SurfaceEndKind.Wall ? float.PositiveInfinity : path.Length - s;
            return Mathf.Min(fromStart, fromEnd);
        }

        /// <summary>Orta çizgiden normal yönünde işaretli kesit: lo (iç, ≤ 0) ve hi (dış). <paramref name="taper"/> 1 = tam boy.</summary>
        public static void Section(in Profile p, float taper, out float lo, out float hi)
        {
            if (p.Surface)
            {
                lo = -(p.HalfCore + SurfaceInset);
                hi = Mathf.Max(MinEdge, 2f * p.HalfCore + p.OutSpike * taper) - p.HalfCore;
                return;
            }

            hi = p.OutSpike > 0f ? Mathf.Max(MinEdge, p.HalfCore + p.OutSpike * taper) : p.HalfCore;
            float inner = p.InSpike > 0f ? Mathf.Max(MinEdge, p.HalfCore + p.InSpike * taper) : p.HalfCore;
            lo = -Mathf.Min(inner, p.InnerLimit);
        }

        /// <summary>
        /// Alt yolun bant poligonları: açık yolda tek kapalı çevre, kapalı yolda iki halka (dış ve iç; iç delik sayılır).
        /// Geriye çizilebilir bir şey kalmazsa boş liste.
        /// </summary>
        public static List<List<Vector2>> Build(SubPath path, in Profile p)
        {
            var result = new List<List<Vector2>>();
            var samples = path.Samples;
            if (samples == null || samples.Count < 2) return result;

            var outer = new List<Vector2>();
            var inner = new List<Vector2>();
            int last = samples.Count - 1;
            for (int i = 0; i <= last; i++)
            {
                AddPoint(path, p, samples[i].Position, samples[i].Normal, samples[i].S, outer, inner);
                if (i == last) break;

                PathSample a = samples[i];
                PathSample b = samples[i + 1];
                float ds = b.S - a.S;
                if (ds <= 1e-6f || !TaperActive(path, p, a.S, b.S)) continue;

                int steps = Mathf.CeilToInt(ds / TaperStep);
                for (int j = 1; j < steps; j++)
                {
                    float t = (float)j / steps;
                    AddPoint(path, p, Vector2.Lerp(a.Position, b.Position, t), Vector2.Lerp(a.Normal, b.Normal, t),
                        Mathf.Lerp(a.S, b.S, t), outer, inner);
                }
            }

            Dedupe(outer);
            Dedupe(inner);
            if (path.Closed)
            {
                // Son örnek ilkinin kopyası.
                if (outer.Count > 1) outer.RemoveAt(outer.Count - 1);
                if (inner.Count > 1) inner.RemoveAt(inner.Count - 1);
                if (outer.Count >= 3 && inner.Count >= 3)
                {
                    result.Add(outer);
                    result.Add(inner);
                }
                return result;
            }

            inner.Reverse();
            outer.AddRange(inner);
            Dedupe(outer);
            if (outer.Count >= 3) result.Add(outer);
            return result;
        }

        private static bool TaperActive(SubPath path, in Profile p, float s0, float s1)
        {
            if (path.Closed || p.TaperLength <= 0f) return false;
            bool start = path.StartEnd != SurfaceEndKind.Wall && s0 < p.TaperLength;
            bool end = path.EndEnd != SurfaceEndKind.Wall && s1 > path.Length - p.TaperLength;
            return start || end;
        }

        private static void AddPoint(SubPath path, in Profile p, Vector2 position, Vector2 normal, float s,
            List<Vector2> outer, List<Vector2> inner)
        {
            Section(p, Taper(EdgeDistance(path, s), p.TaperLength), out float lo, out float hi);
            outer.Add(position + normal * hi);
            inner.Add(position + normal * lo);
        }

        // İç köşede aynı konumda iki örnek var; sıfır uzunluklu kenar poligonu bozar.
        private static void Dedupe(List<Vector2> points)
        {
            for (int i = points.Count - 1; i > 0; i--)
                if ((points[i] - points[i - 1]).sqrMagnitude < 1e-8f) points.RemoveAt(i);
        }
    }
}
