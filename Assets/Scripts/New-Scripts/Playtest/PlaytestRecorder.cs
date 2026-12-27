using System;
using System.IO;
using New_Scripts.Death;
using New_Scripts.LevelChange;
using New_Scripts.Multiplayer;
using New_Scripts.Player;
using New_Scripts.SelfRace;
using UnityEngine;

namespace New_Scripts.Playtest
{
    /// <summary>
    /// Oyunun açılışından kapanışına kadar oyuncunun hareketini, odaları ve ölümleri dosyaya yazar
    /// (docs/playtest-kaydi-plani.md, PK2). Yalnız playtest build'inde kendini kurar; oyunu yalnız okur.
    /// Oyuncu ölünce kapandığı için ayrı ve sahneler arası yaşayan bir nesnededir.
    /// </summary>
    public sealed class PlaytestRecorder : MonoBehaviour
    {
        public const string FolderName = "PlaytestKayitlari";
        /// <summary>Dosyaya saniyede yazılan kare (kullanıcı kararı); oyuncu yine her karede okunur.</summary>
        public const float FrameRate = 15f;
        private const int FramesPerBlock = 75; // 5 saniye: çökmede en fazla bu kadar hareket kaybolur
        private const float SearchSeconds = 0.5f;

        private PlaytestLogWriter _log;
        private float _clock;
        private float _startedAt;
        private float _nextSearch;

        private PlayerController _player;
        private PlayerHealth _health;
        private RoomManager _rooms;
        private PlayerFrameReader _reader;
        private Room _room;
        private float _roomEnteredAt;
        private float _speed;

        private GhostRecorder _block;
        private float _blockStart;

#if PLAYTEST_LOG && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartSession()
        {
            string besideExe = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", FolderName);
            string fallback = Path.Combine(Application.persistentDataPath, FolderName);
            var log = PlaytestLogWriter.TryCreate(DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss",
                System.Globalization.CultureInfo.InvariantCulture), besideExe, fallback);
            if (log != null) Create(log, PlaytestBuildInfo.ReadBesideExe());
        }
#endif

        /// <summary>Kaydı başlatır; <paramref name="log"/>'u kapatmak artık kaydedicinin işi.</summary>
        /// <param name="build">Hangi build (<see cref="PlaytestBuildInfo"/> JSON'u); oturum olayına olduğu gibi yazılır.</param>
        public static PlaytestRecorder Create(PlaytestLogWriter log, string build)
        {
            var go = new GameObject("[Playtest]");
            DontDestroyOnLoad(go);
            var recorder = go.AddComponent<PlaytestRecorder>();
            recorder._log = log;
            recorder._startedAt = Time.realtimeSinceStartup;
            recorder.Log(new PlaytestEvent
            {
                type = PlaytestEvent.Session, version = PlaytestEvent.FormatVersion,
                sessionId = Guid.NewGuid().ToString("N"), build = build
            });
            return recorder;
        }

        // Oyuncu bu karedeki işini bitirdikten sonra okunur.
        private void LateUpdate()
        {
            if (_log == null || !_log.IsOpen)
            {
                Finish();
                return;
            }

            _clock += Time.deltaTime;
            // Sahne değişince oyuncu ya da oda yöneticisi yok olur; ana menüde ikisi de yoktur.
            if ((_player == null || _rooms == null) && !Bind()) return;
            if (_room == null) return;

            RecordedFrame frame = RoomSpace.ToLocal(_room.transform, _reader.Read(_player, _room.RoomId));
            if (!frame.IsHidden) _speed = _player.Velocity.magnitude;

            if (_block == null)
            {
                _block = new GhostRecorder(FrameRate);
                _blockStart = _clock;
            }
            _block.Tick(_clock - _blockStart, frame);
            if (_block.Recording.Frames.Count >= FramesPerBlock) WriteBlock();
        }

        private bool Bind()
        {
            Unbind();
            if (Time.unscaledTime < _nextSearch) return false;
            _nextSearch = Time.unscaledTime + SearchSeconds;

            var player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            var rooms = FindFirstObjectByType<RoomManager>(FindObjectsInactive.Include);
            if (player == null || rooms == null || !player.TryGetComponent(out PlayerHealth health)) return false;

            _player = player;
            _health = health;
            _rooms = rooms;
            _reader = new PlayerFrameReader();
            _health.OnDeath += OnDeath;
            _rooms.CurrentRoomChanged += OnRoomChanged;

            Log(new PlaytestEvent
            {
                type = PlaytestEvent.Scene, scene = player.gameObject.scene.name,
                mode = MultiplayerSession.Current != null ? "multiplayer" : "single"
            });
            if (_rooms.CurrentRoom != null) OnRoomChanged(_rooms.CurrentRoom);
            return true;
        }

        private void Unbind()
        {
            // Yok edilmiş nesnede de abonelik bırakılır (Unity'nin == null'u burada istenmiyor).
            if (!ReferenceEquals(_health, null)) _health.OnDeath -= OnDeath;
            if (!ReferenceEquals(_rooms, null)) _rooms.CurrentRoomChanged -= OnRoomChanged;
            _player = null;
            _health = null;
            _rooms = null;
            _room = null;
            WriteBlock();
            _block = null;
        }

        private void OnRoomChanged(Room room)
        {
            Log(new PlaytestEvent
            {
                type = PlaytestEvent.Room, roomId = room.RoomId, room = room.name,
                previousRoom = _room != null ? _room.name : ""
            });
            _room = room;
            _roomEnteredAt = _clock;
        }

        private void OnDeath()
        {
            Vector2 position = _health.transform.position;
            if (_room != null) position = RoomSpace.ToLocal(_room.transform, position);
            Transform killer = _health.LastKiller;
            Log(new PlaytestEvent
            {
                type = PlaytestEvent.Death,
                roomId = _room != null ? _room.RoomId : 0,
                room = _room != null ? _room.name : "",
                x = position.x, y = position.y,
                cause = _health.LastCause,
                killer = killer != null ? killer.name : "",
                speed = _speed,
                roomSeconds = _clock - _roomEnteredAt
            });
        }

        private void Log(PlaytestEvent e)
        {
            e.t = _clock;
            e.real = Time.realtimeSinceStartup - _startedAt;
            _log?.Write(e);
        }

        /// <summary>Biriken kareleri yazar; sonraki blok aynı 15 Hz ızgarasından devam eder.</summary>
        private void WriteBlock()
        {
            if (_block == null || _block.Recording.Frames.Count == 0) return;
            GhostRecording recording = _block.Recording;
            recording.Duration = (recording.Frames.Count - 1) * recording.FrameInterval;
            _log?.Write(new PlaytestMoveBlock(_blockStart, recording));
            _blockStart += recording.Frames.Count * recording.FrameInterval;
            _block.Reset();
        }

        private void OnApplicationQuit() => Finish();

        private void OnDestroy() => Finish();

        private void Finish()
        {
            Unbind();
            if (_log != null)
            {
                Log(new PlaytestEvent { type = PlaytestEvent.End });
                _log.Dispose();
                _log = null;
            }
            enabled = false;
        }
    }
}
