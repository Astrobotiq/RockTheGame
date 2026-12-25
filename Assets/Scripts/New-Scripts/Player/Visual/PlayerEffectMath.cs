using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>Efekt prefab'larının yönü. Çizimler sağa ve yukarı bakar: tozların altı yüzeye, patlamaların sağı ileriye denk gelir.</summary>
    public static class PlayerEffectMath
    {
        /// <summary>Yüzeye oturan toz: çizimin yukarısı <paramref name="outward"/>'a (yüzeyden dışarı) bakar.
        /// <paramref name="facingX"/> sıfır değilse çizimin sağı o yatay yöne aynalanır.</summary>
        public static Quaternion OnSurface(Vector2 outward, float facingX = 0f)
        {
            Quaternion rotation = Quaternion.LookRotation(Vector3.forward, outward);
            bool mirror = facingX * (rotation * Vector3.right).x < 0f;
            return mirror ? rotation * Quaternion.Euler(0f, 180f, 0f) : rotation;
        }

        /// <summary>Çizimin sağı <paramref name="direction"/>'a bakar.</summary>
        public static Quaternion Along(Vector2 direction) =>
            Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        /// <summary>Çarpılan yüzeyin yönü (oyuncudan yüzeye): değilenlerden gidişe en yakını; hiçbiri değilse gidişin baskın ekseni.</summary>
        public static Vector2 HitSurface(Vector2 direction, bool left, bool right, bool down, bool up)
        {
            Vector2 best = Vector2.zero;
            float bestDot = 0f;
            void Try(bool touching, Vector2 side)
            {
                float dot = Vector2.Dot(direction, side);
                if (!touching || dot <= bestDot) return;
                bestDot = dot;
                best = side;
            }

            Try(left, Vector2.left);
            Try(right, Vector2.right);
            Try(down, Vector2.down);
            Try(up, Vector2.up);
            if (best != Vector2.zero) return best;
            return Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
                ? new Vector2(Mathf.Sign(direction.x), 0f)
                : new Vector2(0f, Mathf.Sign(direction.y));
        }
    }
}
