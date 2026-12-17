using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    public enum SpikePathShape
    {
        Arc,
        RoundedBox,
        Line,
        /// <summary>Karo dış hattını izleyen duvar dikeni. Serileştirildiği için enum sırası değişmez: yeni şekiller sona eklenir.</summary>
        Surface
    }

    public enum SpikeDirection
    {
        Both,
        Outward,
        Inward
    }

    /// <summary>Sayısal değerler shader'daki _Style ile eşleşir.</summary>
    public enum SpikeStyle
    {
        Soft = 0,
        Quartz = 1
    }

    /// <summary>Orta çizgi üzerinde bir örnek (yerel uzay).</summary>
    public struct PathSample
    {
        public Vector2 Position;
        /// <summary>"Dışa" birim vektör: merkezden uzağa; çizgide +Y.</summary>
        public Vector2 Normal;
        /// <summary>S'nin arttığı yön (birim vektör).</summary>
        public Vector2 Tangent;
        /// <summary>Yol başından itibaren kümülatif kiriş uzunluğu.</summary>
        public float S;
        /// <summary>
        /// Köşegen (miter) birleşimlerinde şeridin iki kenar köşesinin S kayması: köşenin S'si orta çizgi üzerindedir,
        /// ama köşegen üstündeki bir köşe yüz boyunca başka bir S'ye düşer. Mesh köşe başına
        /// S + Slide * e yazar (e: o köşenin orta çizgiden işaretli uzaklığı, dışa +); böylece her yüzün
        /// şeridinde diken çarpılmaz. Diğer şekillerde 0.
        /// </summary>
        public float Slide;
        /// <summary>
        /// Yalnız Duvar dış köşe yayında: S'nin yayda ilerlediği referans yarıçap (0 = düz yüz). Yarıçapı r olan yerde
        /// S bir birim kayınca gerçek yol r / FanRef birim gider; shader bu oranla (<see cref="SpikePathMeshBuilder.LateralScale"/>)
        /// mesafeleri gerçek uzaya çevirir, kontur yelpazede kalınlaşmaz.
        /// </summary>
        public float FanRef;
    }

    /// <summary>Görünür tek bir parça; S her parçada 0'dan başlar.</summary>
    public sealed class SubPath
    {
        public List<PathSample> Samples;
        public float Length;
        /// <summary>Tam halka: son örnek ilkinin konumunu S = Length ile tekrarlar.</summary>
        public bool Closed;
        /// <summary>Yalnız Duvar şeklinde: açık yolun S=0 ve S=Length uçlarının türü (kapalıda None).</summary>
        public SurfaceEndKind StartEnd;
        public SurfaceEndKind EndEnd;

        /// <summary>
        /// S=0 ucu açık mı: dikenler orada incelir ve gövde yuvarlak kapakla biter. Kapalı halkada ve duvara dayanan
        /// (<see cref="SurfaceEndKind.Wall"/>) uçta kapalıdır: orada incelme de kapak da yok. Shader ve öldürme bandı bu bilgiyi paylaşır.
        /// </summary>
        public bool StartOpen => !Closed && StartEnd != SurfaceEndKind.Wall;
        /// <summary>S=Length ucu açık mı; bkz. <see cref="StartOpen"/>.</summary>
        public bool EndOpen => !Closed && EndEnd != SurfaceEndKind.Wall;
    }
}
