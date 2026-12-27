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
            float fromStart = path.StartOpen ? s : float.PositiveInfinity;
            float fromEnd = path.EndOpen ? path.Length - s : float.PositiveInfinity;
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
        /// Bandın yol boyunca bir kesiti. <see cref="Build"/> poligonu ve dokunma testi (<see cref="SpikePath"/>) aynı
        /// kesitleri kullanır.
        /// </summary>
        public struct CrossSection
        {
            public Vector2 Position, Outer, Inner;
            /// <summary>Yüzün baktığı yön: bu kesite gelen ve bu kesitten giden dilim için. İç köşe miter'ında yüz normalidir.</summary>
            public Vector2 FacingIn, FacingOut;
            public float S;
            /// <summary>Yol örneğinin <see cref="PathSample.Slide"/> değeri; ara kesitte 0.</summary>
            public float Slide;
        }

        /// <summary>Yolun kesitlerini (incelen kısımdaki ara kesitlerle birlikte) <paramref name="result"/> sonuna ekler.</summary>
        public static void AddCrossSections(SubPath path, in Profile p, List<CrossSection> result)
        {
            var samples = path.Samples;
            if (samples == null || samples.Count < 2) return;

            int last = samples.Count - 1;
            Vector2 facingIn = samples[0].Normal.normalized;
            for (int i = 0; i <= last; i++)
            {
                PathSample a = samples[i];
                PathSample b = i < last ? samples[i + 1] : a;
                Facings(a, b, out Vector2 from, out Vector2 to);
                result.Add(Cross(path, p, a.Position, a.Normal, a.S, a.Slide, facingIn, from));
                if (i == last) break;
                facingIn = to;

                float ds = b.S - a.S;
                if (ds <= 1e-6f || !TaperActive(path, p, a.S, b.S)) continue;

                int steps = Mathf.CeilToInt(ds / TaperStep);
                for (int j = 1; j < steps; j++)
                {
                    float t = (float)j / steps;
                    Vector2 facing = Vector2.Lerp(from, to, t).normalized;
                    result.Add(Cross(path, p, Vector2.Lerp(a.Position, b.Position, t), Vector2.Lerp(a.Normal, b.Normal, t),
                        Mathf.Lerp(a.S, b.S, t), 0f, facing, facing));
                }
            }
        }

        // Miter normali (iki yüzün toplamı) yön olarak kullanılamaz: dilimin öteki ucunun ya da kirişin normali alınır.
        private static void Facings(in PathSample a, in PathSample b, out Vector2 from, out Vector2 to)
        {
            bool miterA = a.Slide != 0f, miterB = b.Slide != 0f;
            from = a.Normal.normalized;
            to = b.Normal.normalized;
            if (miterA && miterB)
            {
                Vector2 chord = (b.Position - a.Position).normalized;
                var perpendicular = new Vector2(-chord.y, chord.x);
                if (perpendicular == Vector2.zero) return; // iç köşenin kendisi: dilim değil
                from = to = Vector2.Dot(perpendicular, a.Normal) >= 0f ? perpendicular : -perpendicular;
            }
            else if (miterA) from = to;
            else if (miterB) to = from;
        }

        private static CrossSection Cross(SubPath path, in Profile p, Vector2 position, Vector2 normal, float s, float slide,
            Vector2 facingIn, Vector2 facingOut)
        {
            Section(p, Taper(EdgeDistance(path, s), p.TaperLength), out float lo, out float hi);
            return new CrossSection
            {
                Position = position, Outer = position + normal * hi, Inner = position + normal * lo,
                FacingIn = facingIn, FacingOut = facingOut, S = s, Slide = slide
            };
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
            var sections = new List<CrossSection>();
            AddCrossSections(path, p, sections);
            foreach (CrossSection c in sections)
            {
                outer.Add(c.Outer);
                inner.Add(c.Inner);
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
            bool start = path.StartOpen && s0 < p.TaperLength;
            bool end = path.EndOpen && s1 > path.Length - p.TaperLength;
            return start || end;
        }

        // İç köşede aynı konumda iki örnek var; sıfır uzunluklu kenar poligonu bozar.
        private static void Dedupe(List<Vector2> points)
        {
            for (int i = points.Count - 1; i > 0; i--)
                if ((points[i] - points[i - 1]).sqrMagnitude < 1e-8f) points.RemoveAt(i);
        }
    }
}
