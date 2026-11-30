using New_Scripts.Audio;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Peri ve kavanoz sesleri (docs/peri-kavanoz-etkilesim-ses-plani.md B2, B5). Cue'da klip yoksa o ses sessizdir; klipler
    /// FJS2/FJS3'te gelir. 2D/uzam kararı kodda (kritik sesler 2D: kamera z = −10'da 3D ses ≈ −20 dB kısık duyuluyor);
    /// uzamlı cue'ların asset'inde <c>is3D</c> açık, blend ≈ 0.5, minDistance ≈ 10, maxDistance ≈ 30 olmalı.
    /// Değerler başlangıçtır; kulak testi kullanıcının (kural 4).
    /// </summary>
    [CreateAssetMenu(fileName = "FairyJarAudioSettings", menuName = "RockTheGame/Collectible/Fairy Jar Audio Settings")]
    public class FairyJarAudioSettingsSO : ScriptableObject
    {
        [Header("Hak yenilendi (imza, 2D)")]
        [Tooltip("Slingshot hakkı geri gelince: kavanozu dash ile kırmak ve canlı periyi toplamak. Varyasyonsuz, pitch 1–1.")]
        public AudioCueSO slingshotRefillCue;

        [Header("Kavanoz")]
        [Tooltip("Oyuncu kavanozun içinden geçince (uzamlı). Dash karesinde çalmaz.")]
        public AudioCueSO jarTouchCue;
        [Tooltip("Aynı kavanozun iki dokunma sesi arasında en az süre (sn).")]
        [Min(0f)] public float touchCooldown = 0.25f;
        [Tooltip("Bu hızın (birim/sn) altında dokunma sessiz.")]
        [Min(0f)] public float touchMinSpeed = 1.5f;
        [Tooltip("Dokunma sesinin en kısık / en yüksek hızdaki ses çarpanı.")]
        public Vector2 touchVolume = new Vector2(0.6f, 0.9f);
        [Tooltip("Ses çarpanının en yükseğe ulaştığı oyuncu hızı (birim/sn).")]
        [Min(0.01f)] public float touchFullSpeed = 10f;

        [Tooltip("Cam kırılması (çatlak + kırıntı). Dash ile kırılınca 2D, düşüp kırılınca uzamlı.")]
        public AudioCueSO jarBreakCue;
        [Tooltip("Düşen kavanoz yüzeye çarpınca kırılmaya eklenen tok vuruş (uzamlı).")]
        public AudioCueSO jarThumpCue;
        [Tooltip("maxFallDistance sonra havada kırılınca kırılma sesinin çarpanı (thump yok).")]
        [Range(0f, 1f)] public float midAirBreakVolume = 0.6f;
        [Tooltip("Bölge çevrilip zincir kopunca (uzamlı).")]
        public AudioCueSO chainSnapCue;

        [Header("Boncuk tıkı (sallanma, FJS4)")]
        [Tooltip("Sallanan kavanozun ya da sarkan ipin her dönüşünde (uzamlı). Tek klip; perde boncuk rengine göre pentatonik.")]
        public AudioCueSO beadClickCue;
        [Tooltip("Bu tepe hızın (birim/sn) altındaki dönüş sessiz: sallanma durulunca tıklar biter.")]
        [Min(0f)] public float beadMinSpeed = 0.35f;
        [Tooltip("Ses çarpanının 1'e ulaştığı tepe hız (birim/sn).")]
        [Min(0.01f)] public float beadFullSpeed = 3f;
        [Tooltip("Aynı kavanozun iki boncuk tıkı arasında en az süre (sn).")]
        [Min(0f)] public float beadMinInterval = 0.08f;
        [Tooltip("Kavanoz başına aynı anda en fazla boncuk sesi.")]
        [Min(1)] public int beadMaxVoices = 2;
        [Tooltip("Klibin notasına göre üç boncuğun (kırmızı, sarı, mavi) perdesi, yarım ses. Klip C7: A6, C7, E7.")]
        public int[] beadSemitones = { -3, 0, 4 };
        [Tooltip("Kavanozsuz (kırılınca / kopunca sarkan) ipte boncuklara eklenen yarım ses: yük yok, bir derece tiz.")]
        public int looseBeadSemitones = 3;

        [Header("Canlı peri parıltısı (FJS4)")]
        [Tooltip("Canlı, toplanmamış ve ekranda görünen perinin seyrek parıltısı (uzamlı). Tek klip; perde pentatonik yürüyüş.")]
        public AudioCueSO fairyTwinkleCue;
        [Tooltip("İki parıltı arası rastgele süre (sn), en az / en çok.")]
        public Vector2 twinkleInterval = new Vector2(1.5f, 3f);
        [Tooltip("Klibin notasına göre parıltı dereceleri, yarım ses. Klip D7: A6, C7, D7, E7, G7.")]
        public int[] twinkleSemitones = { -5, -2, 0, 2, 5 };
        [Tooltip("Bütün periler için aynı anda en fazla parıltı sesi.")]
        [Min(1)] public int twinkleMaxVoices = 2;

        [Header("Peri")]
        [Tooltip("Yerçekimiyle kırılan kavanozdan canlı peri çıkınca (uzamlı).")]
        public AudioCueSO fairyFreedCue;
        [Tooltip("Canlı peri hedefine varınca (uzamlı, kısık).")]
        public AudioCueSO fairyArriveCue;
        [Tooltip("Dash ile kırılan kavanozun perisi uçup giderken (2D, imzanın altında).")]
        public AudioCueSO fairyFlyAwayCue;
        [Range(0f, 1f)] public float fairyFlyAwayVolume = 0.4f;
        [Tooltip("Canlı peri toplanınca imzaya eklenen küçük 'pop' (2D).")]
        public AudioCueSO fairyCollectPopCue;
        [Tooltip("Toplanan peri yeniden toplanabilir olunca (uzamlı, kısık).")]
        public AudioCueSO fairyRespawnCue;
    }

    /// <summary>
    /// Sallanan bir noktanın yatay dönüşlerini bulur (boncuk tıkı için, saf). Her adımda yatay hız verilir; yön değişince
    /// o yarım salınımın tepe hızını döndürür.
    /// </summary>
    public struct SwingTurnTracker
    {
        private float _lastVx;
        private float _peak;

        /// <summary>Yön döndüyse true; <paramref name="peakSpeed"/> dönüşten önceki en yüksek yatay hız.</summary>
        public bool Step(float vx, out float peakSpeed)
        {
            peakSpeed = 0f;
            _peak = Mathf.Max(_peak, Mathf.Abs(vx));
            bool turned = _lastVx != 0f && vx != 0f && Mathf.Sign(vx) != Mathf.Sign(_lastVx);
            if (vx != 0f) _lastVx = vx;
            if (!turned) return false;
            peakSpeed = _peak;
            _peak = Mathf.Abs(vx);
            return true;
        }

        public void Reset()
        {
            _lastVx = 0f;
            _peak = 0f;
        }
    }

    /// <summary>Peri ve kavanoz seslerinin ortak çalma yolu ve saf hesapları.</summary>
    public static class FairyJarAudio
    {
        /// <summary>
        /// Cue'yu çalar. Klipsiz cue ya da kanal yoksa sessiz (FlowerFeedback koruması). <paramref name="spatial"/> false ise 2D
        /// (cue'nun kendi <c>is3D</c>'si kapalı olmalı, AudioManager ikisini OR'lar).
        /// </summary>
        public static void Play(AudioCuePlayEventChannelSO channel, AudioCueSO cue, Vector3 position, bool spatial, float volume = 1f,
            float pitch = 1f)
        {
            if (channel == null || cue == null || cue.AudioClips == null || cue.AudioClips.Length == 0 || volume <= 0f) return;
            var p = AudioCuePlayParams.Default;
            p.Position = position;
            p.Is3D = spatial;
            p.VolumeMultiplier = volume;
            p.PitchMultiplier = pitch;
            channel.RaisePlayEvent(cue, p);
        }

        /// <summary>Boncuk tıkının ses çarpanı: dönüşten önceki tepe hıza göre; <paramref name="minSpeed"/> altında 0.</summary>
        public static float BeadVolume(float peakSpeed, float minSpeed, float fullSpeed)
        {
            if (peakSpeed < minSpeed) return 0f;
            return fullSpeed > minSpeed ? Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(minSpeed, fullSpeed, peakSpeed)) : 1f;
        }

        /// <summary>Sıradaki boncuğun yarım ses kaydırması: renk sırası döner (kırmızı → sarı → mavi), sarkan ipte tizleşir.</summary>
        public static int BeadSemitone(int clickIndex, int[] semitones, bool loose, int looseShift)
        {
            if (semitones == null || semitones.Length == 0) return 0;
            int i = ((clickIndex % semitones.Length) + semitones.Length) % semitones.Length;
            return semitones[i] + (loose ? looseShift : 0);
        }

        /// <summary>Dokunma sesinin ses çarpanı; <paramref name="minSpeed"/> altında 0, <paramref name="fullSpeed"/>'de en yüksek.</summary>
        public static float TouchVolume(float speed, float minSpeed, float fullSpeed, Vector2 volume)
        {
            if (speed < minSpeed) return 0f;
            float t = fullSpeed > minSpeed ? Mathf.InverseLerp(minSpeed, fullSpeed, speed) : 1f;
            return Mathf.Lerp(volume.x, volume.y, t);
        }
    }
}
