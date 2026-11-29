using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Asit köprüsünün saf durumu: açılma, incelme, kopma (AcidReaction sürer, EditMode'da test edilir).
    /// Çekim gücü start'ı geçince açılır, tehlike uzaklaştıkça boyun incelir, breakWidth'in altına inince kopar.
    /// Koptuktan sonra güç start'ın altına inmeden yeniden açılmaz.
    /// </summary>
    public struct AcidBridgeState
    {
        public enum Event { None, Broke }

        [System.Serializable]
        public struct Params
        {
            [Tooltip("Köprü bu çekim gücünde (0..1) açılır.")]
            public float start;
            [Tooltip("Bu uzunluğa kadar boyun tam kalınlıkta (birim).")]
            public float restLength;
            [Tooltip("Tam boyun kalınlığı (birim).")]
            public float neckWidth;
            [Tooltip("Boyun bundan incelince kopar (birim).")]
            public float breakWidth;
            [Tooltip("Boynun 0'dan büyüme süresi (sn).")]
            public float growTime;
            [Tooltip("Tek karede bundan büyük uzunluk sıçraması ışınlanma sayılır: kopmadan kapanır (birim).")]
            public float maxStep;
        }

        private bool _open;
        private bool _spent;
        private float _age;
        private float _length;
        private float _neck;

        public bool IsOpen => _open;
        public float Neck => _neck;

        /// <param name="dt">Hit-stop sırasında 0 verilir: boyun büyümesi donar.</param>
        public Event Tick(float strength, float length, float dt, in Params p)
        {
            float width = AcidImpactMath.BridgeNeckWidth(length, p.restLength, p.neckWidth);

            if (_open)
            {
                if (Mathf.Abs(length - _length) > p.maxStep)
                {
                    Reset();
                    return Event.None;
                }
                if (width < p.breakWidth)
                {
                    Reset();
                    _spent = true;
                    return Event.Broke;
                }
            }
            else
            {
                if (_spent)
                {
                    if (strength < p.start) _spent = false;
                    return Event.None;
                }
                if (strength < p.start || width < p.breakWidth) return Event.None;
                _open = true;
            }

            _length = length;
            _age += dt;
            _neck = width * Mathf.Clamp01(_age / Mathf.Max(p.growTime, 1e-4f));
            return Event.None;
        }

        public void Reset()
        {
            this = default;
        }
    }
}
