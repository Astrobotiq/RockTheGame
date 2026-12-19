using System;
using System.Collections.Generic;
using New_Scripts.SelfRace;
using UnityEngine;

namespace New_Scripts.GhostScreens
{
    public enum GhostInputStep { Jump, GrabRight, GrabLeft, Dash }

    /// <summary>Bir tuşun basıldığı an: kırpılmamış kayıt zamanı (kırpma sonradan değişebilir).</summary>
    [Serializable]
    public struct GhostCue
    {
        public float Time;
        public GhostInputStep Step;
        /// <summary>Tutunmada ve dash'te: atılan yön (derece, +x'ten saat yönünün tersine).</summary>
        public float AimDegrees;
    }

    /// <summary>
    /// Hayalet ekranında oynayan bir gösterim: kayıt (<see cref="GhostRecordingCodec"/> baytları), kırpma, yavaşlama ve iz
    /// zamanları (docs/systems/ghost-screen.md).
    /// </summary>
    [CreateAssetMenu(menuName = "Rock The Game/Ghost Screen/Ghost Demo", fileName = "GhostDemo")]
    public sealed class GhostDemoSO : ScriptableObject
    {
        [Tooltip("Kaydın başından atılan süre (sn)")]
        [Min(0f)] public float trimStart;
        [Tooltip("Kaydın sonundan atılan süre (sn)")]
        [Min(0f)] public float trimEnd;
        [Tooltip("Yavaşlayan aralık, kırpılmış kayıt zamanında; x == y ise yavaşlama yok")]
        public Vector2 slowWindow;
        [Range(0.05f, 1f)] public float slowScale = 0.25f;
        [Tooltip("İz pozları arası (kayıt zamanı)")]
        [Min(0.01f)] public float poseInterval = 0.10f;
        [Tooltip("Bir pozun sönme süresi")]
        [Min(0.01f)] public float poseFade = 0.60f;
        [Tooltip("İki tekrar arası bekleme")]
        [Min(0f)] public float waitSeconds = 1.60f;
        public List<GhostCue> cues = new List<GhostCue>();
        [Tooltip("Sapan hakkının havada yenilendiği anlar (kırpılmamış kayıt zamanı)")]
        public List<float> refillTimes = new List<float>();

        [SerializeField, HideInInspector] private byte[] data;

        // Çözülen bayt dizisi de saklanır: SetRecording diziyi değiştirir, baştan çözülür.
        private byte[] _decodedFrom;
        private GhostRecording _decoded;

        // Undo aynı boydaki diziyi yerinde yazar, referans değişmez: önbellek burada atılır.
        private void OnValidate()
        {
            _decodedFrom = null;
            _decoded = null;
        }

        /// <summary>Kayıt yoksa ya da veri bozuksa <c>null</c>.</summary>
        public GhostRecording Recording
        {
            get
            {
                if (!ReferenceEquals(_decodedFrom, data))
                {
                    _decodedFrom = data;
                    _decoded = GhostRecordingCodec.Decode(data);
                }
                return _decoded;
            }
        }

        /// <summary>Kırpılmış süre (sn); kayıt yoksa 0.</summary>
        public float Length => Recording == null ? 0f : Mathf.Max(0f, Recording.Duration - trimStart - trimEnd);

        public void SetRecording(GhostRecording recording) =>
            data = recording == null ? null : GhostRecordingCodec.Encode(recording);
    }
}
