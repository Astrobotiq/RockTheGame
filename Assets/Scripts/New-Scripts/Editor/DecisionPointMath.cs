using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// "Karar noktası" aracının kadraj hesabı (kamera-yenileme-plani.md KM12): oyuncu bir noktada dururken ya da bir
    /// node'da asılıyken kameranın oturacağı yer. Konumu oyundaki <see cref="CameraRig"/> hesaplar.
    /// </summary>
    public static class DecisionPointMath
    {
        public const float Aspect = 16f / 9f;

        private const float Step = 1f / 60f;
        private const int SettleSteps = 600;

        /// <summary>Node'un altında hareketsiz asılı oyuncu.</summary>
        public static Vector2 HangingPosition(Vector2 node, float ropeLength) => node + Vector2.down * ropeLength;

        public static Rect ViewRect(Vector2 center, float ortho, float aspect)
        {
            var size = new Vector2(ortho * aspect * 2f, ortho * 2f);
            return new Rect(center - size * 0.5f, size);
        }

        /// <summary>Girdi sabit tutulunca rig'in vardığı konum (başlangıç: takip noktası).</summary>
        public static Vector2 Settle(CameraFeelSO feel, CameraRigInput input)
        {
            var rig = new CameraRig(feel);
            rig.Snap(input.FollowPoint);
            for (int i = 0; i < SettleSteps; i++) rig.Step(input, Step);
            return rig.Position;
        }

        /// <summary>
        /// Kamera merkezi ve ortho boyu. <paramref name="settings"/> etkin bölgenin ya da odanın override'ıdır (yoksa
        /// null), eşlemeler CameraController'daki gibidir. <paramref name="player"/> node verilmişse asılı konumdur.
        /// </summary>
        public static (Vector2 center, float ortho) Frame(CameraFeelSO feel, Vector2 player, Vector2? node,
            float ropeLength, float baseOrtho, Rect? room, CameraOverrideSettings settings, Transform frameSpace)
        {
            CameraFocusType focus = settings != null ? settings.focusType : CameraFocusType.Player;

            if (focus == CameraFocusType.FrameArea)
            {
                (Vector2 center, float size) fit = CameraFraming.Fit(
                    CameraFraming.ToWorldRect(frameSpace, settings.frame), Aspect, settings.framePadding);
                return (fit.center, settings.overrideZoom ? settings.cameraSize : fit.size);
            }

            var input = new CameraRigInput
            {
                FollowPoint = player,
                GravitySign = 1,
                OrthoSize = settings != null && settings.overrideZoom ? settings.cameraSize : baseOrtho,
                Aspect = Aspect,
                RoomBounds = room
            };

            if (focus == CameraFocusType.StaticPosition)
            {
                input.FollowPoint = settings.staticFocusPosition;
                input.ExactFocus = true;
            }
            else if (focus == CameraFocusType.TargetTransform && settings.targetFocusTransform != null)
            {
                input.FollowPoint = settings.targetFocusTransform.position;
                input.ExactFocus = true;
            }
            else
            {
                input.NodeA = node;
                input.RopeLength = ropeLength;
                if (focus == CameraFocusType.PlayerAndTransform && settings.targetFocusTransform != null)
                {
                    input.PullPoint = settings.targetFocusTransform.position;
                    input.PullWeight = settings.focusWeight;
                }
            }

            return (Settle(feel, input), input.OrthoSize);
        }
    }
}
