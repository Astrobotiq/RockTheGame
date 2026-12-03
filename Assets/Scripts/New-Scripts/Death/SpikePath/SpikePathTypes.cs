using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    public enum SpikePathShape
    {
        Arc,
        RoundedBox,
        Line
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
    }

    /// <summary>Görünür tek bir parça; S her parçada 0'dan başlar.</summary>
    public sealed class SubPath
    {
        public List<PathSample> Samples;
        public float Length;
        /// <summary>Tam halka: son örnek ilkinin konumunu S = Length ile tekrarlar.</summary>
        public bool Closed;
    }
}
