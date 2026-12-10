using New_Scripts.Multiplayer.Ghost;
using UnityEngine;

namespace New_Scripts.SelfRace
{
    /// <summary>
    /// Kayıt konumlarını odanın yerel koordinatına çevirir: oda 24'te yerel kaydedilir, oda 25'te (oda 24'ün prefab
    /// varyantı, dünyada başka yerde) dünyaya geri çevrilir. Odalar döndürülmüyor; hız ve yön olduğu gibi kalır.
    /// </summary>
    public static class RoomSpace
    {
        public static Vector2 ToLocal(Transform room, Vector2 world) => room.InverseTransformPoint(world);

        public static Vector2 ToWorld(Transform room, Vector2 local) => room.TransformPoint(local);

        /// <summary>Oyuncu pozundan alınan kareyi (dünya) odanın yereline çevirir: konum ve iki kanca ucu.</summary>
        public static RecordedFrame ToLocal(Transform room, RecordedFrame frame)
        {
            frame.Position = ToLocal(room, frame.Position);
            if (frame.LeftAnchor.HasValue) frame.LeftAnchor = ToLocal(room, frame.LeftAnchor.Value);
            if (frame.RightAnchor.HasValue) frame.RightAnchor = ToLocal(room, frame.RightAnchor.Value);
            return frame;
        }

        /// <summary>Kayıttan örneklenen pozu (yerel) yarış odasının dünyasına çevirir.</summary>
        public static GhostPose ToWorld(Transform room, GhostPose pose)
        {
            pose.Position = ToWorld(room, pose.Position);
            if (pose.LeftAnchor.HasValue) pose.LeftAnchor = ToWorld(room, pose.LeftAnchor.Value);
            if (pose.RightAnchor.HasValue) pose.RightAnchor = ToWorld(room, pose.RightAnchor.Value);
            return pose;
        }
    }
}
