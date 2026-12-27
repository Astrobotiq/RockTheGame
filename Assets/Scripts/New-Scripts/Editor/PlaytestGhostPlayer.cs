using System;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using New_Scripts.SelfRace;
using UnityEngine;
using Object = UnityEngine.Object;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Kaydı Play Mode'da hayaletle oynatır. Hayaletin saati oyundan bağımsızdır: durdurma ve yavaşlatma oyunu etkilemez.
    /// </summary>
    public sealed class PlaytestGhostPlayer : IDisposable
    {
        public const string ObjectName = "[Playtest Ghost]";
        // Atlayınca bu kadar öncesinden sarılır: animasyon, kollar ve iz o ana kendiliğinden oturur.
        private const float LeadSeconds = 0.4f;
        private const float LeadStep = 1f / 30f;

        private readonly GhostRecording _recording;
        private readonly GhostView _ghost;
        private readonly Animator _animator;

        public float Time { get; private set; }
        public float Duration => _recording.Duration;
        public bool AtEnd => Time >= Duration;
        public bool IsAlive => _ghost != null;
        public Vector2 Position => _ghost.transform.position;

        /// <param name="recording">Dünya koordinatında (<see cref="PlaytestReplay.ToWorld"/>).</param>
        public PlaytestGhostPlayer(GhostRecording recording, PlayerController player)
        {
            _recording = recording;
            var animation = player.GetComponentInChildren<PlayerAnimationController>(true);
            _ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                GhostEyeSourceFactory.From(player), GhostEyeSourceFactory.ArmsFrom(player),
                GhostEyeSourceFactory.DashFrom(player), GhostRole.Recording, ObjectName, player.Stats.GravityFlipVisualDuration,
                withMarker: true, jumpSpeed: player.Stats.JumpSpeed, gravity: player.Stats.CoreGravity, stats: player.Stats);
            _ghost.enabled = false; // kendi LateUpdate'i oyunun saatiyle ilerler; saati Step sürer
            _animator = _ghost.GetComponentInChildren<Animator>(true);
            _animator.speed = 0f;
            Seek(0f);
        }

        /// <summary>Zaman kaydırıcısı: o ana atlar.</summary>
        public void Seek(float time)
        {
            time = Mathf.Clamp(time, 0f, Duration);
            _ghost.ResetHistory();
            Time = Mathf.Max(0f, time - LeadSeconds);
            Advance(0f);
            while (Time < time) Advance(Mathf.Min(LeadStep, time - Time));
        }

        /// <param name="deltaTime">Yavaşlatma uygulanmış geçen süre; 0 = duruyor.</param>
        public void Step(float deltaTime) => Advance(Mathf.Min(deltaTime, Duration - Time));

        private void Advance(float deltaTime)
        {
            Time += deltaTime;
            // Kalan fark kayan nokta hassasiyetinin altındaysa son kareye otur (Seek döngüsü takılmasın).
            if (Duration - Time < 1e-4f) Time = Duration;
            if (PlaytestReplay.TrySample(_recording, Time, out GhostPose pose))
            {
                _ghost.Apply(pose);
                _ghost.SetVisible(true);
            }
            _animator.speed = 1f;
            _animator.Update(deltaTime);
            _animator.speed = 0f;
            _ghost.TickEyes(deltaTime);
            _ghost.TickEffects(deltaTime);
        }

        public void Dispose()
        {
            if (_ghost != null) Object.Destroy(_ghost.gameObject);
        }
    }
}
