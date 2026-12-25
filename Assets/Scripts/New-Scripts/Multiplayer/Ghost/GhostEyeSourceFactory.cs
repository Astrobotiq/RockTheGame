using New_Scripts.Player;
using New_Scripts.Player.Visual;
using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>Hayaletin göz, kol ve efekt kaynaklarını oyuncudan okur (yalnız okunur özellikler).</summary>
    public static class GhostEyeSourceFactory
    {
        public static GhostArmSource ArmsFrom(PlayerController player)
        {
            var source = new GhostArmSource();
            foreach (var visual in player.GetComponentsInChildren<ArmVisual>(true))
            {
                bool left = visual.Side == ActiveArm.Left;
                ArmController shoulder = left ? player.LeftArm : player.RightArm;
                var side = new GhostArmSource.Side
                {
                    Visual = visual,
                    ShoulderOffset = shoulder != null ? (Vector2)(shoulder.transform.position - player.transform.position) : Vector2.zero
                };
                var colors = player.ColorController;
                if (colors != null) source.ColorTransitionSeconds = colors.TransitionDuration;
                if (left) source.Left = side; else source.Right = side;
            }
            if (source.Left == null && source.Right == null) return null;

            if (player.GetComponent<Collider2D>() is BoxCollider2D box)
            {
                float scaleY = Mathf.Abs(box.transform.lossyScale.y);
                float center = box.offset.y * scaleY;
                source.BodyBottom = center - box.size.y * scaleY * 0.5f;
                source.BodyTop = center + box.size.y * scaleY * 0.5f;
            }
            if (player.Stats != null)
            {
                source.Gravity = player.Stats.CoreGravity; // tek kanca dünya yerçekimiyle sallanır (S5)
                source.SwingGravity = player.Stats.SwingGravity;
                source.SpringStiffness = player.Stats.DualSpringStiffness;
            }
            return source;
        }

        public static GhostEffectSource DashFrom(PlayerController player)
        {
            var vfx = player.GetComponentInChildren<PlayerVFXManager>(true);
            if (vfx == null) return null;
            var source = new GhostEffectSource { Effects = vfx.Effects, Stats = player.Stats };
            if (player.GetComponent<Collider2D>() is BoxCollider2D box)
            {
                Vector3 scale = box.transform.lossyScale;
                source.BoxCenterY = box.offset.y * Mathf.Abs(scale.y);
                source.BoxHalfWidth = box.size.x * Mathf.Abs(scale.x) * 0.5f;
                source.BoxHeight = box.size.y * Mathf.Abs(scale.y);
            }
            return source;
        }

        public static GhostEyeSource From(PlayerController player)
        {
            var eyes = player.GetComponentInChildren<PlayerEyesController>(true);
            if (eyes == null) return null;

            var source = new GhostEyeSource
            {
                Root = eyes.transform,
                DefaultRootLocalPosition = eyes.DefaultLocalPosition,
                AnimatedAnchor = eyes.AnimatedAnchor,
                DefaultAnchorLocalPosition = eyes.DefaultAnchorLocalPosition,
                VelocitySensitivity = eyes.VelocitySensitivity,
                MaxPupilOffset = eyes.MaxPupilOffset,
                PupilSmoothSpeed = eyes.PupilSmoothSpeed,
                FlipParentTransform = eyes.FlipParentTransform,
                NormalPupil = eyes.NormalPupilSprite,
                BlinkFrames = eyes.BlinkFrames != null ? new System.Collections.Generic.List<Sprite>(eyes.BlinkFrames) : null,
                PingPongBlink = eyes.PingPongBlink,
                BlinkFrameRate = eyes.BlinkFrameRate,
                MinBlinkDelay = eyes.MinBlinkDelay,
                MaxBlinkDelay = eyes.MaxBlinkDelay
            };
            foreach (var eye in eyes.Eyes)
            {
                if (eye == null) continue;
                source.Eyes.Add(new GhostEyeSource.Eye
                {
                    Container = eye.eyeContainer,
                    Background = eye.eyeBgRenderer,
                    Pupil = eye.pupilRenderer,
                    Blink = eye.blinkRenderer,
                    DefaultContainerLocalPosition = eye.defaultContainerLocalPos,
                    DefaultPupilLocalPosition = eye.defaultPupilLocalPosition
                });
            }
            return source;
        }
    }
}
