using System;
using System.Collections.Generic;
using System.IO;
using New_Scripts.Multiplayer.Ghost;
using UnityEngine;

namespace New_Scripts.SelfRace
{
    /// <summary>
    /// Kayıt hayaletinin bir örneği: oyuncunun o anki pozu (docs/kendine-karsi-yaris-plani.md, KR1). Konum ve kanca uçları
    /// kaydedilen odanın yerel koordinatında (<see cref="RoomSpace"/>); oda kimliği kaydın doğru odadan geldiğini doğrulamak için.
    /// </summary>
    public struct RecordedFrame
    {
        public int RoomId;
        public Vector2 Position;
        public bool FacingRight;
        public float Speed;
        public bool IsGrounded;
        public float VerticalVelocity;
        public bool IsSwinging;
        public bool IsDashing;
        public bool IsWallClimbing;
        public bool IsWallSliding;
        public byte DashCount;
        /// <summary>Oyuncu ölü (nesnesi kapalı); hayalet gizlenir.</summary>
        public bool IsHidden;
        public Vector2? LeftAnchor;
        public Vector2? RightAnchor;
        /// <summary>Ters yerçekimi (kayıt sürüm 2, HG4).</summary>
        public bool GravityFlipped;
        /// <summary>Dash hakkı bitti, taç gri (sürüm 2).</summary>
        public bool DashExhausted;
        /// <summary>Sapan hakkı bitti (sürüm 2).</summary>
        public bool SlingshotExhausted;
        /// <summary>Gövde ölçeği (esneme ve çömelik duruş, sürüm 3); <see cref="GhostBodyScale"/>.</summary>
        public Vector2 BodyScale;
    }

    /// <summary>
    /// Bir koşunun kaydı: <see cref="FrameInterval"/> saniyede bir örnek. i. kare koşu saatinde i * FrameInterval anındadır;
    /// süre, koşunun bittiği andaki koşu saatidir (son kareden biraz sonra olabilir).
    /// </summary>
    public sealed class GhostRecording
    {
        public float FrameInterval { get; }
        public float Duration { get; set; }
        public List<RecordedFrame> Frames { get; } = new List<RecordedFrame>();

        public GhostRecording(float frameInterval)
        {
            if (frameInterval <= 0f) throw new ArgumentOutOfRangeException(nameof(frameInterval));
            FrameInterval = frameInterval;
        }
    }

    /// <summary>
    /// Koşu boyunca kare toplar. Koşu saati çağıranın işi (ölçekli zaman: pause ve hit-stop kaydı da durdurur).
    /// <see cref="Tick"/> her çağrıda geçen saate kadar eksik kareleri ekler; uzun bir takılmada aynı poz tekrarlanır,
    /// böylece kare indeksi ile zaman hiç kaymaz.
    /// </summary>
    public sealed class GhostRecorder
    {
        public const float DefaultFrameRate = 30f;

        private readonly float _interval;

        public GhostRecording Recording { get; private set; }

        public GhostRecorder(float frameRate = DefaultFrameRate)
        {
            _interval = 1f / frameRate;
            Reset();
        }

        public void Reset() => Recording = new GhostRecording(_interval);

        /// <param name="runTime">Koşu başından beri geçen süre (saniye).</param>
        public void Tick(float runTime, RecordedFrame frame)
        {
            // Kare i, i * aralık anına aittir; runTime'a kadar (dahil) olan bütün kareler yazılır.
            int wanted = Mathf.FloorToInt(runTime / _interval + 1e-4f) + 1;
            while (Recording.Frames.Count < wanted) Recording.Frames.Add(frame);
        }

        /// <summary>
        /// Koşuyu bitirir. Bitiş anına kadar eksik kareler bitiş pozuyla doldurulur; bitiş iki kare arasına düşerse ayrıca
        /// kare eklenmez (kare indeksi ile zaman birebir kalır, fark en fazla bir aralık).
        /// </summary>
        public GhostRecording Finish(float runTime, RecordedFrame frame)
        {
            Tick(runTime, frame);
            Recording.Duration = runTime;
            return Recording;
        }
    }

    /// <summary>Kayıttan, koşu saatinin bir anı için hayalet pozu üretir.</summary>
    public static class GhostRecordingSampler
    {
        /// <summary>İki kare arasında bundan büyük sıçrama ışınlanmadır (respawn): ara değer yok.</summary>
        public const float TeleportDistance = 3f;

        /// <param name="teleportDistance">30 Hz'den seyrek kayıtta büyütülür: hızlı hareket kareler arasında daha çok yol alır.</param>
        public static bool TrySample(GhostRecording recording, float runTime, out GhostPose pose,
            float teleportDistance = TeleportDistance)
        {
            pose = default;
            if (recording == null || recording.Frames.Count == 0) return false;

            var frames = recording.Frames;
            float index = Mathf.Max(0f, runTime) / recording.FrameInterval;
            int older = Mathf.FloorToInt(index);
            if (older >= frames.Count - 1)
            {
                pose = ToPose(frames[frames.Count - 1]);
                return true;
            }

            RecordedFrame a = frames[older];
            RecordedFrame b = frames[older + 1];
            pose = ToPose(a);

            // Ölüm/respawn ya da büyük sıçrama: hayalet iki nokta arasında kaymaz, eski karede durup yenide belirir.
            if (a.IsHidden != b.IsHidden || Vector2.Distance(a.Position, b.Position) > teleportDistance) return true;

            float t = index - older;
            pose.Position = Vector2.Lerp(a.Position, b.Position, t);
            pose.Speed = Mathf.Lerp(a.Speed, b.Speed, t);
            pose.VerticalVelocity = Mathf.Lerp(a.VerticalVelocity, b.VerticalVelocity, t);
            pose.BodyScale = Vector2.Lerp(GhostBodyScale.Resolve(a.BodyScale), GhostBodyScale.Resolve(b.BodyScale), t);
            pose.LeftAnchor = BlendAnchor(a.LeftAnchor, b.LeftAnchor, t);
            pose.RightAnchor = BlendAnchor(a.RightAnchor, b.RightAnchor, t);
            return true;
        }

        // Kanca bir karede yoksa (yeni atıldı ya da bırakıldı) eski karenin durumu geçerli: ip yarım karede belirmez/kaybolmaz.
        private static Vector2? BlendAnchor(Vector2? older, Vector2? newer, float t)
        {
            if (older.HasValue && newer.HasValue) return Vector2.Lerp(older.Value, newer.Value, t);
            return older;
        }

        private static GhostPose ToPose(RecordedFrame f) => new GhostPose
        {
            Position = f.Position,
            FacingRight = f.FacingRight,
            Speed = f.Speed,
            IsGrounded = f.IsGrounded,
            VerticalVelocity = f.VerticalVelocity,
            IsSwinging = f.IsSwinging,
            IsDashing = f.IsDashing,
            IsWallClimbing = f.IsWallClimbing,
            IsWallSliding = f.IsWallSliding,
            DashCount = f.DashCount,
            IsHidden = f.IsHidden,
            LeftAnchor = f.LeftAnchor,
            RightAnchor = f.RightAnchor,
            GravityFlipped = f.GravityFlipped,
            DashExhausted = f.DashExhausted,
            SlingshotExhausted = f.SlingshotExhausted,
            BodyScale = GhostBodyScale.Resolve(f.BodyScale)
        };
    }

    /// <summary>
    /// Kaydın ikili biçimi: sihirli sayı, sürüm, aralık, süre, kare sayısı, kareler. Okuma bozuk ya da eksik veride
    /// <c>null</c> döner (dosya yarım kaldıysa oyun çökmesin, kayıt yokmuş gibi davranılsın).
    /// </summary>
    public static class GhostRecordingCodec
    {
        private const uint Magic = 0x52545347; // "GSTR"
        /// <summary>2: yerçekimi ve hak bitleri kanca baytında (HG4). 3: gövde ölçeği, yalnız 1'den farklıyken (KH8).
        /// Sürüm 1 ve 2 de okunur; o bitler orada hep 0.</summary>
        public const byte Version = 3;
        private const int MaxFrames = 30 * 60 * 60; // 30 Hz'de bir saat

        private const byte FlagFacingRight = 1 << 0;
        private const byte FlagGrounded = 1 << 1;
        private const byte FlagSwinging = 1 << 2;
        private const byte FlagDashing = 1 << 3;
        private const byte FlagWallClimbing = 1 << 4;
        private const byte FlagWallSliding = 1 << 5;
        private const byte FlagHidden = 1 << 6;
        private const byte FlagLeftAnchor = 1 << 0;
        private const byte FlagRightAnchor = 1 << 1;
        private const byte FlagGravityFlipped = 1 << 2;
        private const byte FlagDashExhausted = 1 << 3;
        private const byte FlagSlingshotExhausted = 1 << 4;
        private const byte FlagBodyScale = 1 << 5;

        public static byte[] Encode(GhostRecording recording)
        {
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream))
            {
                w.Write(Magic);
                w.Write(Version);
                w.Write(recording.FrameInterval);
                w.Write(recording.Duration);
                w.Write(recording.Frames.Count);
                foreach (var f in recording.Frames)
                {
                    w.Write(f.RoomId);
                    w.Write(f.Position.x);
                    w.Write(f.Position.y);
                    w.Write(f.Speed);
                    w.Write(f.VerticalVelocity);
                    w.Write(f.DashCount);
                    byte flags = 0;
                    if (f.FacingRight) flags |= FlagFacingRight;
                    if (f.IsGrounded) flags |= FlagGrounded;
                    if (f.IsSwinging) flags |= FlagSwinging;
                    if (f.IsDashing) flags |= FlagDashing;
                    if (f.IsWallClimbing) flags |= FlagWallClimbing;
                    if (f.IsWallSliding) flags |= FlagWallSliding;
                    if (f.IsHidden) flags |= FlagHidden;
                    w.Write(flags);
                    byte anchors = 0;
                    if (f.LeftAnchor.HasValue) anchors |= FlagLeftAnchor;
                    if (f.RightAnchor.HasValue) anchors |= FlagRightAnchor;
                    if (f.GravityFlipped) anchors |= FlagGravityFlipped;
                    if (f.DashExhausted) anchors |= FlagDashExhausted;
                    if (f.SlingshotExhausted) anchors |= FlagSlingshotExhausted;
                    bool scaled = !GhostBodyScale.IsNeutral(f.BodyScale);
                    if (scaled) anchors |= FlagBodyScale;
                    w.Write(anchors);
                    if (f.LeftAnchor.HasValue) { w.Write(f.LeftAnchor.Value.x); w.Write(f.LeftAnchor.Value.y); }
                    if (f.RightAnchor.HasValue) { w.Write(f.RightAnchor.Value.x); w.Write(f.RightAnchor.Value.y); }
                    if (scaled) { w.Write(GhostBodyScale.Pack(f.BodyScale.x)); w.Write(GhostBodyScale.Pack(f.BodyScale.y)); }
                }
            }
            return stream.ToArray();
        }

        public static GhostRecording Decode(byte[] data)
        {
            if (data == null) return null;
            try
            {
                using var r = new BinaryReader(new MemoryStream(data));
                if (r.ReadUInt32() != Magic) return null;
                byte version = r.ReadByte();
                if (version < 1 || version > Version) return null;
                float interval = r.ReadSingle();
                float duration = r.ReadSingle();
                int count = r.ReadInt32();
                if (!(interval > 0f) || count < 0 || count > MaxFrames || float.IsNaN(duration)) return null;

                var recording = new GhostRecording(interval) { Duration = duration };
                for (int i = 0; i < count; i++)
                {
                    var f = new RecordedFrame
                    {
                        RoomId = r.ReadInt32(),
                        Position = new Vector2(r.ReadSingle(), r.ReadSingle()),
                        Speed = r.ReadSingle(),
                        VerticalVelocity = r.ReadSingle(),
                        DashCount = r.ReadByte()
                    };
                    byte flags = r.ReadByte();
                    f.FacingRight = (flags & FlagFacingRight) != 0;
                    f.IsGrounded = (flags & FlagGrounded) != 0;
                    f.IsSwinging = (flags & FlagSwinging) != 0;
                    f.IsDashing = (flags & FlagDashing) != 0;
                    f.IsWallClimbing = (flags & FlagWallClimbing) != 0;
                    f.IsWallSliding = (flags & FlagWallSliding) != 0;
                    f.IsHidden = (flags & FlagHidden) != 0;
                    byte anchors = r.ReadByte();
                    f.GravityFlipped = (anchors & FlagGravityFlipped) != 0;
                    f.DashExhausted = (anchors & FlagDashExhausted) != 0;
                    f.SlingshotExhausted = (anchors & FlagSlingshotExhausted) != 0;
                    if ((anchors & FlagLeftAnchor) != 0) f.LeftAnchor = new Vector2(r.ReadSingle(), r.ReadSingle());
                    if ((anchors & FlagRightAnchor) != 0) f.RightAnchor = new Vector2(r.ReadSingle(), r.ReadSingle());
                    if ((anchors & FlagBodyScale) != 0)
                        f.BodyScale = new Vector2(GhostBodyScale.Unpack(r.ReadByte()), GhostBodyScale.Unpack(r.ReadByte()));
                    recording.Frames.Add(f);
                }
                return recording;
            }
            catch (EndOfStreamException)
            {
                return null;
            }
        }
    }
}
