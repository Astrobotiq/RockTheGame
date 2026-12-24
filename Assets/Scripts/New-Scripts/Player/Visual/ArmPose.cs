using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Anchor'daki kolun nasıl yüklendiği.</summary>
    public enum ArmHold
    {
        /// <summary>Hep gergin (sapan ve diğer durumlar).</summary>
        Taut,
        /// <summary>Tek kanca sarkacı.</summary>
        Swing,
        /// <summary>Çift kanca: yalnızca uzayınca çeken yay.</summary>
        Dual
    }

    /// <summary>
    /// Bir kolun bir karedeki çizim girdisi. <see cref="ArmVisual"/> hesabını yalnızca bundan yapar:
    /// oyuncu kendi durumundan doldurur, hayalet (HG3) gelen veriden dolduracak.
    /// </summary>
    public struct ArmPose
    {
        public Vector2 Shoulder;
        public Vector2 BodyPosition;
        /// <summary>Ayak altındaki zeminin y'si, yerçekimi uzayında (gövdenin "altında"); yerde sürünen el için.</summary>
        public float GroundY;
        public Vector2? Anchor;
        /// <summary>Anchor'ın izlediği node; sabit anchor'da null.</summary>
        public Transform AnchorNode;
        public Vector2 AimDirection;
        /// <summary>Assisted modda boştaki kolun tutunacağı nokta; el hafifçe oraya uzanır. Yoksa null.</summary>
        public Vector2? HintTarget;
        public Vector2 Velocity;
        public bool IsGrounded;
        /// <summary>Yapışılan duvarın yönü (-1/1), duvarda değilse 0.</summary>
        public int WallDirection;
        public bool IsClimbing;
        public float GravitySign;
        public ArmHold Hold;
        /// <summary>Gerilimin ölçüldüğü yerçekimi büyüklüğü (pozitif).</summary>
        public float TensionGravity;
        /// <summary>Çift kancada ip boyu; bilinmiyorsa 0.</summary>
        public float RopeLength;
        /// <summary>Çift kancada yayın sertliği.</summary>
        public float SpringStiffness;
        /// <summary>Gövdede oynayan karenin bu koldan istediği el yeri (dünya); poz yoksa null.</summary>
        public Vector2? ClipTarget;
        public ArmClipHand ClipHand;
        /// <summary>Pozlu karede sprite'ın dünyada baktığı yön (±1); duvar elleri buna göre döner.</summary>
        public float ClipFacing;
        /// <summary>Pozlu el gövdenin arkasında çizilir.</summary>
        public bool ClipBehind;
    }
}
