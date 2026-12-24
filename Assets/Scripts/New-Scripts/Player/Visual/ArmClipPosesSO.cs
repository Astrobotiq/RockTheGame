using System;
using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Animasyon pozundaki elin biçimi (docs/kol-animasyonlari-plani.md). Sıra serileştirilir.</summary>
    public enum ArmClipHand
    {
        /// <summary>Bu el bu karede pozsuz: kol bugünkü gibi davranır.</summary>
        None,
        /// <summary>Kol yönünde, bugünkü avuç içi/dışı kuralı.</summary>
        Free,
        /// <summary>Parmak yukarı, avuç duvarda.</summary>
        WallFlat,
        /// <summary>Duvara tutunan el.</summary>
        WallGrip,
        /// <summary>Yerde yatık.</summary>
        Ground,
        /// <summary>Kapalı el.</summary>
        Fist
    }

    [Serializable]
    public struct ArmClipHandPose
    {
        [Tooltip("Elin ortası, şerit karesinin pikseli: 64×64 karenin sol altından, sprite sağa bakarken.")]
        public Vector2 Position;
        public ArmClipHand Shape;
        [Tooltip("El gövdenin arkasında çizilir.")]
        public bool Behind;

        public ArmClipHandPose(float x, float y, ArmClipHand shape, bool behind = false)
        {
            Position = new Vector2(x, y);
            Shape = shape;
            Behind = behind;
        }
    }

    [Serializable]
    public struct ArmClipFrame
    {
        /// <summary>Karenin anahtarı: gövdede bu sprite oynarken poz geçerli.</summary>
        public Sprite Sprite;
        /// <summary>Omzu bakılan tarafta olan kol.</summary>
        public ArmClipHandPose Front;
        public ArmClipHandPose Back;

        public ArmClipFrame(Sprite sprite, ArmClipHandPose front, ArmClipHandPose back)
        {
            Sprite = sprite;
            Front = front;
            Back = back;
        }
    }

    [Serializable]
    public struct ArmClip
    {
        public string Name;
        public ArmClipFrame[] Frames;

        public ArmClip(string name, params ArmClipFrame[] frames)
        {
            Name = name;
            Frames = frames;
        }
    }

    /// <summary>
    /// Gövde kliplerinin kare başına el pozları. Oyuncu ve hayalet kolu aynı asset'i (ArmVisualSettings üstünden) okur.
    /// Yalnız görünüm.
    /// </summary>
    [CreateAssetMenu(fileName = "ArmClipPoses", menuName = "Player/Arm Clip Poses")]
    public class ArmClipPosesSO : ScriptableObject
    {
        /// <summary>Şerit karesi 64×64 px, pivot ortada.</summary>
        public const float FrameCenter = 32f;
        public const float PixelsPerUnit = 24f;

        [SerializeField] private ArmClip[] clips = Array.Empty<ArmClip>();

        private Dictionary<Sprite, ArmClipFrame> _lookup;

        public IReadOnlyList<ArmClip> Clips => clips;

        public void SetClips(params ArmClip[] value)
        {
            clips = value ?? Array.Empty<ArmClip>();
            _lookup = null;
        }

        private void OnValidate() => _lookup = null;

        public bool TryGetFrame(Sprite sprite, out ArmClipFrame frame)
        {
            frame = default;
            if (sprite == null) return false;
            if (_lookup == null) BuildLookup();
            return _lookup.TryGetValue(sprite, out frame);
        }

        private void BuildLookup()
        {
            _lookup = new Dictionary<Sprite, ArmClipFrame>();
            foreach (var clip in clips)
            {
                if (clip.Frames == null) continue;
                foreach (var frame in clip.Frames)
                    if (frame.Sprite != null) _lookup[frame.Sprite] = frame;
            }
        }

        /// <summary>Sprite'ın dünyada baktığı yön (±1): flipX ve ters yerçekiminde 180° dönen kök birlikte.</summary>
        public static float WorldFacing(SpriteRenderer body) =>
            body.transform.TransformVector(body.flipX ? Vector3.left : Vector3.right).x < 0f ? -1f : 1f;

        /// <summary>Şerit pikselinin dünyadaki yeri: gövdenin ezme/uzaması, kaydırması ve dönüşü dahil.</summary>
        public static Vector2 ToWorld(SpriteRenderer body, Vector2 pixel)
        {
            Vector2 local = (pixel - new Vector2(FrameCenter, FrameCenter)) / PixelsPerUnit;
            if (body.flipX) local.x = -local.x;
            return body.transform.TransformPoint(local);
        }

        /// <summary>
        /// Oyuncu ve hayaletin ortak yolu: gövdede oynayan sprite'ın bu kola düşen pozunu <paramref name="pose"/>'a yazar.
        /// Poz yoksa alanlar boş kalır. Kanca ve nişan önceliğine <see cref="ArmVisual"/> karar verir.
        /// </summary>
        public static void Apply(ref ArmPose pose, ArmVisualSettingsSO settings, SpriteRenderer body, ActiveArm side)
        {
            pose.ClipTarget = null;
            pose.ClipHand = ArmClipHand.None;
            pose.ClipFacing = 0f;
            pose.ClipBehind = false;
            if (body == null || settings.ClipPoses == null || !settings.ClipPoses.TryGetFrame(body.sprite, out var frame))
                return;

            float facing = WorldFacing(body);
            var hand = (side == ActiveArm.Right) == facing > 0f ? frame.Front : frame.Back;
            if (hand.Shape == ArmClipHand.None) return;

            pose.ClipTarget = ToWorld(body, hand.Position);
            pose.ClipHand = hand.Shape;
            pose.ClipFacing = facing;
            pose.ClipBehind = hand.Behind;
        }
    }
}
