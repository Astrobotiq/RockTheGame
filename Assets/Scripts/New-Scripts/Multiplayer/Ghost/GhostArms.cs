using New_Scripts.Multiplayer.Messages;
using New_Scripts.Player.Visual;
using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>
    /// Hayalet kollarının kaynağı: oyuncunun iki <see cref="ArmVisual"/>'ı (çizgi, kontur, el, ayarlar), omuzların gövdeye
    /// göre yeri, el renkleri ve kol gerilimi için gereken birkaç oyuncu değeri.
    /// </summary>
    public sealed class GhostArmSource
    {
        public sealed class Side
        {
            public ArmVisual Visual;
            /// <summary>Omuzun (ArmController) oyuncu konumuna göre yeri.</summary>
            public Vector2 ShoulderOffset;
            public Color HandColor = Color.white;
            /// <summary>Sapan hakkı bitince elin rengi.</summary>
            public Color ExhaustedHandColor = Color.white;
        }

        public Side Left;
        public Side Right;
        /// <summary>Collider altının ve üstünün oyuncu konumuna göre y'si (yerde sürünen el için).</summary>
        public float BodyBottom = -0.5f;
        public float BodyTop = 0.5f;
        public float Gravity = 30f;
        public float SwingGravity = 30f;
        public float SpringStiffness;
        /// <summary>El rengi geçişi (PlayerColorController ile aynı).</summary>
        public float ColorTransitionSeconds = 0.15f;
    }

    /// <summary>
    /// Hayaletin iki kolu (HG3): oyuncunun kol koduyla (<see cref="ArmVisual"/>) çizilir; poz rakibin snapshot'ından ya da
    /// kayıttan doldurulur. Rakibin nişan yönü gelmez: boştaki kol yalnız hıza göre sarkar.
    /// </summary>
    internal sealed class GhostArms
    {
        private sealed class Arm
        {
            public ArmVisual View;
            public GhostArmSource.Side Source;
            public bool Left;
            // Hareketli node'un yerine geçen anahtar: aynı node'da kaldıkça aynı Transform, yeni node'da öteki.
            // ArmVisual yeni tutunmayı node değişiminden anlar; anchor node'la kayarken her kare "yeni tutunma" olmasın.
            public Transform[] Keys;
            public uint? NodeId;
            public int Key;
            public Color HandColor;
        }

        private GhostArmSource _source;
        private Color _tint;
        private Arm _left;
        private Arm _right;

        public static GhostArms Create(GhostArmSource source, Transform ghostRoot, Color tint, int sortingOrderOffset)
        {
            var arms = new GhostArms { _source = source, _tint = tint };
            arms._left = CreateArm(source.Left, true, ghostRoot, tint, sortingOrderOffset);
            arms._right = CreateArm(source.Right, false, ghostRoot, tint, sortingOrderOffset);
            return arms;
        }

        private static Arm CreateArm(GhostArmSource.Side side, bool left, Transform root, Color tint, int offset)
        {
            if (side?.Visual == null) return null;
            Vector2 shoulder = (Vector2)root.position + side.ShoulderOffset;
            var view = ArmVisual.CreateDetached(side.Visual, root, shoulder, tint, offset);
            var keys = new Transform[2];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = new GameObject("NodeKey").transform;
                keys[i].SetParent(view.transform, false);
            }
            return new Arm { View = view, Source = side, Left = left, Keys = keys, HandColor = side.HandColor * tint };
        }

        public void SetShown(bool shown)
        {
            _left?.View.SetShown(shown);
            _right?.View.SetShown(shown);
        }

        /// <summary>Işınlanmada eller omuza oturur.</summary>
        public void Snap(Vector2 bodyPosition)
        {
            foreach (var arm in new[] { _left, _right })
                if (arm != null) arm.View.Snap(bodyPosition + arm.Source.ShoulderOffset);
        }

        public void Tick(GhostPose pose, bool shown, float deltaTime)
        {
            SetShown(shown);
            if (!shown) return;
            TickArm(_left, pose, deltaTime);
            TickArm(_right, pose, deltaTime);
        }

        private void TickArm(Arm arm, GhostPose pose, float deltaTime)
        {
            if (arm == null) return;
            Transform node = NodeKey(arm, arm.Left ? pose.LeftNode : pose.RightNode);
            arm.View.DrawPose(GhostArmPose.Build(pose, arm.Left, arm.Source.ShoulderOffset, node, _source), deltaTime);

            Color target = (pose.SlingshotExhausted ? arm.Source.ExhaustedHandColor : arm.Source.HandColor) * _tint;
            float step = deltaTime / Mathf.Max(0.01f, _source.ColorTransitionSeconds);
            arm.HandColor = Vector4.MoveTowards(arm.HandColor, target, step);
            arm.View.HandRenderer.color = arm.HandColor;
        }

        private static Transform NodeKey(Arm arm, SurfacePose? node)
        {
            if (!node.HasValue)
            {
                arm.NodeId = null;
                return null;
            }
            if (arm.NodeId != node.Value.Id)
            {
                arm.Key ^= 1;
                arm.NodeId = node.Value.Id;
            }
            return arm.Keys[arm.Key];
        }
    }

    public static class GhostArmPose
    {
        /// <summary>
        /// Hayalet pozundan bir kolun çizim girdisi. Yatay hızın yönü bakış yönünden gelir (Speed mutlak); ters yerçekiminde
        /// gönderenin flipX'i aynalı olduğu için dünya yönü bakışın tersidir. Duvar yönü bakış yönüdür (duvara bakar).
        /// </summary>
        public static ArmPose Build(GhostPose pose, bool left, Vector2 shoulderOffset, Transform node, GhostArmSource source)
        {
            float gravity = pose.GravityFlipped ? -1f : 1f;
            bool worldRight = pose.FacingRight ^ pose.GravityFlipped;
            float facing = worldRight ? 1f : -1f;
            Vector2? anchor = left ? pose.LeftAnchor : pose.RightAnchor;
            bool dual = pose.LeftAnchor.HasValue && pose.RightAnchor.HasValue;
            ArmHold hold = !pose.IsSwinging ? ArmHold.Taut : dual ? ArmHold.Dual : ArmHold.Swing;
            float y = pose.Position.y;

            return new ArmPose
            {
                Shoulder = pose.Position + shoulderOffset,
                BodyPosition = pose.Position,
                GroundY = gravity > 0f ? y + source.BodyBottom : 2f * y - (y + source.BodyTop),
                Anchor = anchor,
                AnchorNode = anchor.HasValue ? node : null,
                AimDirection = Vector2.zero,
                Velocity = new Vector2(facing * pose.Speed, pose.VerticalVelocity),
                IsGrounded = pose.IsGrounded,
                WallDirection = pose.IsWallClimbing || pose.IsWallSliding ? (int)facing : 0,
                IsClimbing = pose.IsWallClimbing,
                GravitySign = gravity,
                Hold = hold,
                TensionGravity = hold == ArmHold.Dual ? source.SwingGravity : Mathf.Abs(source.Gravity),
                RopeLength = 0f, // bilinmiyor: çift kancada gevşeklik sarkması yok
                SpringStiffness = source.SpringStiffness
            };
        }
    }
}
