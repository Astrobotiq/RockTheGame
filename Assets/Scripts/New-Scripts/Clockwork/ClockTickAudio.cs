using New_Scripts.Audio;
using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Saatin tik-tak sesi: sarkacın her tikinde kendi cue'sunu çalar; sol uç (tak) biraz daha pes.
    /// Ses oyuncunun node'a uzaklığıyla kısılır (menzil içinde tam, uzakta hiç çalmaz), çünkü <see cref="AudioManager"/>'ın
    /// logaritmik 3B sönümü sıfıra inmez ve odadaki bütün saatler üst üste biner. Titreşim yok.
    /// </summary>
    [RequireComponent(typeof(ClockRangePulse))]
    public class ClockTickAudio : MonoBehaviour
    {
        [SerializeField] private ClockPulseSettingsSO settings;
        [SerializeField] private ClockPendulum pendulum;
        [SerializeField] private Transform node;
        [SerializeField] private AudioCueSO tickCue;
        [SerializeField] private AudioCuePlayEventChannelSO sfxChannel;

        private ClockRangePulse _pulse;

        private ClockAcidSink _sink;

        private void Awake()
        {
            _pulse = GetComponent<ClockRangePulse>();
            _sink = GetComponent<ClockAcidSink>();
        }

        private void OnEnable() => pendulum.Ticked += OnTicked;

        private void OnDisable() => pendulum.Ticked -= OnTicked;

        private void OnTicked(int direction) => Play(1f, direction < 0 ? settings.takPitch : 1f);

        /// <summary>Tik cue'sunu mesafe düzeyiyle <paramref name="volume"/> ve <paramref name="pitch"/> çarpanlarıyla çalar.</summary>
        public void Play(float volume, float pitch)
        {
            Transform player = _pulse.Player;
            if (player == null) return;

            float distance = Vector2.Distance(player.position, node.position);
            float level = volume * ClockPulseMath.TickVolume(distance, _pulse.Range, settings.tickSilentDistance);
            if (level <= 0f) return;

            // Node asidin altındaysa tik boğuk duyulur (docs/saat-asit-batis-plani.md A3).
            ClockAcidSink sink = _sink;
            if (sink != null && sink.NodeSubmerged && sink.PlayMuffled(tickCue, level, pitch)) return;

            AudioCuePlayParams playParams = AudioCuePlayParams.Default;
            playParams.Position = node.position;
            playParams.VolumeMultiplier = level;
            playParams.PitchMultiplier = pitch;
            sfxChannel.RaisePlayEvent(tickCue, playParams);
        }
    }
}
