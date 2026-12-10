using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Player;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using UnityEngine;

namespace New_Scripts.SelfRace
{
    /// <summary>
    /// Kendine karşı yarış odası (docs/kendine-karsi-yaris-plani.md). Odanın köküne, <see cref="Room"/>'un yanına konur.
    /// <b>Kayıt</b> (oda 24): odaya girişte ve her respawn'da koşu baştan başlar, oyuncunun pozu oda yerel koordinatında
    /// kaydedilir, ölümde ya da bitişsiz çıkışta atılır; oyuncu bitiş tetikleyicisine değince kayıt dosyaya yazılır.
    /// <b>Yarış</b> (oda 25, prefab varyantında seçilir): kayıt varsa odaya girişte ve her respawn'da kayıt hayaleti baştan koşar
    /// (oda yerelinden bu odanın dünyasına çevrilir). Oyuncu bitişe önce varırsa kazanır; hayaletin kaydı önce biterse oda
    /// baştan başlar (ölüm akışı: <see cref="PlayerHealth.Kill"/>). Kayıt yoksa oda normal oda gibi çalışır.
    /// Koşu başında odanın sıfırlanabilir nesneleri (hareketli platformlar) baştan başlatılır: kayıt ve yarış aynı fazdan başlasın.
    /// </summary>
    [RequireComponent(typeof(Room))]
    public sealed class SelfRaceRoom : MonoBehaviour
    {
        public enum RaceMode
        {
            Record,
            Race
        }

        public const string GhostObjectName = "[Self Ghost]";
        /// <summary>Geçici renk (sıcak sarı); son renk ve gösterge KR5/KR7'de.</summary>
        private static readonly Color GhostTint = new Color(1f, 0.85f, 0.4f, 0.55f);

        [SerializeField] private RaceMode mode = RaceMode.Record;
        [Tooltip("Kayıt dosyasının adı; kayıt odası ile yarış odası aynı kimliği kullanır.")]
        [SerializeField] private string courseId = "room24";
        [Tooltip("Oyuncu buna değince koşu biter (odanın çıkışındaki trigger).")]
        [SerializeField] private Collider2D finish;

        private Room _room;
        private PlayerController _player;
        private PlayerHealth _health;
        private bool _playerWasHidden;

        // Kayıt
        private SelfRaceRun _run;
        private byte _dashCount;
        private bool _wasDashing;

        // Yarış
        private GhostRecording _ghostRecording;
        private GhostView _ghost;
        private bool _racing;
        private float _raceTime;

        private void Awake()
        {
            _room = GetComponent<Room>();
            if (finish == null)
            {
                var child = transform.Find("SelfRaceFinish");
                if (child != null) finish = child.GetComponent<Collider2D>();
            }
        }

        private void OnEnable()
        {
            _room.OnRoomEntered.AddListener(HandleRoomEntered);
            _room.OnRoomExited.AddListener(HandleRoomExited);
        }

        private void OnDisable()
        {
            _room.OnRoomEntered.RemoveListener(HandleRoomEntered);
            _room.OnRoomExited.RemoveListener(HandleRoomExited);
            if (_health != null) _health.OnDeath -= HandleDeath;
            _health = null;
            _player = null;
            StopAll();
        }

        private void OnDestroy()
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
        }

        private bool EnsurePlayer()
        {
            if (_player != null) return true;
            _player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (_player == null) return false;
            _health = _player.GetComponent<PlayerHealth>();
            if (_health != null) _health.OnDeath += HandleDeath;
            return true;
        }

        private void HandleRoomEntered()
        {
            if (!EnsurePlayer()) return;
            if (finish == null)
            {
                Debug.LogWarning($"[SelfRace] {name}: bitiş tetikleyicisi yok; kendine karşı yarış kapalı.", this);
                return;
            }

            if (mode == RaceMode.Race)
            {
                // Kayıt her girişte yeniden okunur: oda 24 arada yeniden bitirildiyse yenisi kullanılır.
                new SelfRaceStore().TryLoad(courseId, out _ghostRecording);
                if (_ghostRecording == null) return;
            }
            Begin();
        }

        private void HandleRoomExited() => StopAll();

        private void HandleDeath() => StopAll();

        private void StopAll()
        {
            _run?.Cancel();
            _racing = false;
            if (_ghost != null) _ghost.SetVisible(false);
        }

        /// <summary>Koşu başı: odaya giriş ya da respawn.</summary>
        private void Begin()
        {
            ResetRoomObjects();
            if (mode == RaceMode.Record)
            {
                _run ??= new SelfRaceRun();
                _run.Begin(ReadFrame());
            }
            else if (_ghostRecording != null)
            {
                EnsureGhost();
                _raceTime = 0f;
                _racing = true;
                ApplyGhost();
            }
        }

        private void ResetRoomObjects()
        {
            foreach (var resettable in GetComponentsInChildren<IResettable>(true))
                resettable.ResetToDefault();
        }

        private void Update()
        {
            if (_player == null || !_room.IsCurrent || finish == null) return;

            bool hidden = !_player.gameObject.activeInHierarchy;
            // Respawn: oyuncu gizliden görünüre geçti, koşu baştan.
            if (_playerWasHidden && !hidden && (mode == RaceMode.Record || _ghostRecording != null)) Begin();
            _playerWasHidden = hidden;
            if (hidden) return;

            bool atFinish = finish.bounds.Intersects(_player.PlayerCollider.bounds);
            if (mode == RaceMode.Record) TickRecord(atFinish);
            else TickRace(atFinish);
        }

        private void TickRecord(bool atFinish)
        {
            if (_run == null || !_run.IsRunning) return;
            RecordedFrame frame = ReadFrame();
            _run.Advance(Time.deltaTime, frame);
            if (atFinish) SaveRun(frame);
        }

        private void TickRace(bool atFinish)
        {
            if (!_racing) return;
            _raceTime += Time.deltaTime;

            switch (SelfRaceRules.Evaluate(_raceTime, _ghostRecording.Duration, atFinish))
            {
                case SelfRaceRules.Outcome.PlayerWon:
                    _racing = false;
                    _ghost.SetVisible(false);
                    Debug.Log($"[SelfRace] {courseId}: hayaleti geçtin, {_raceTime:0.00} sn (hayalet {_ghostRecording.Duration:0.00} sn).", this);
                    break;
                case SelfRaceRules.Outcome.GhostWon:
                    _racing = false;
                    _ghost.SetVisible(false);
                    Debug.Log($"[SelfRace] {courseId}: hayalet önce bitirdi ({_ghostRecording.Duration:0.00} sn); oda baştan.", this);
                    if (_health != null) _health.Kill();
                    break;
                default:
                    ApplyGhost();
                    break;
            }
        }

        private void ApplyGhost()
        {
            if (!GhostRecordingSampler.TrySample(_ghostRecording, _raceTime, out GhostPose pose)) return;
            _ghost.Apply(RoomSpace.ToWorld(transform, pose));
            _ghost.SetVisible(true);
        }

        private void EnsureGhost()
        {
            if (_ghost != null) return;
            var animation = _player.GetComponentInChildren<PlayerAnimationController>(true);
            if (animation == null) return;
            _ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                GhostEyeSourceFactory.From(_player), GhostEyeSourceFactory.ArmsFrom(_player),
                GhostEyeSourceFactory.DashFrom(_player), GhostTint, GhostObjectName, _player.Stats.GravityFlipVisualDuration);
        }

        private void SaveRun(RecordedFrame frame)
        {
            GhostRecording recording = _run.Finish(frame);
            if (recording == null) return;
            new SelfRaceStore().Save(courseId, recording);
            Debug.Log($"[SelfRace] {courseId} kaydedildi: {recording.Duration:0.00} sn, {recording.Frames.Count} kare.", this);
        }

        private RecordedFrame ReadFrame()
        {
            IPlayerState state = _player.CurrentState;
            // Dash sayacı DashState'e her girişte +1; hayalet dash animasyonunu sayaç değişiminden tetikler (GhostView).
            bool dashing = state is DashState;
            if (dashing && !_wasDashing) _dashCount++;
            _wasDashing = dashing;
            SpriteRenderer body = _player.SpriteRenderer;
            var world = new RecordedFrame
            {
                RoomId = _room.RoomId,
                Position = _player.transform.position,
                FacingRight = body == null || !body.flipX,
                Speed = Mathf.Abs(_player.Velocity.x),
                IsGrounded = _player.IsGrounded,
                VerticalVelocity = _player.Velocity.y,
                IsSwinging = state is SwingingState || state is DualSwingingState,
                IsDashing = dashing,
                IsWallClimbing = state is ClimbState,
                IsWallSliding = state is NormalState { IsWallSliding: true },
                DashCount = _dashCount,
                IsHidden = !_player.gameObject.activeInHierarchy,
                LeftAnchor = _player.LeftAnchor,
                RightAnchor = _player.RightAnchor,
                GravityFlipped = _player.GravitySign < 0,
                DashExhausted = _player.ColorController != null && _player.ColorController.DashExhaustedShown,
                SlingshotExhausted = _player.ColorController != null && _player.ColorController.SlingshotExhaustedShown
            };
            return RoomSpace.ToLocal(transform, world);
        }
    }
}
