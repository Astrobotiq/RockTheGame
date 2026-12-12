namespace New_Scripts.Player.Visual
{
    /// <summary>Hedef işaretinde hangi tetiğin yanacağı (saf; docs/otomatik-nisan-plani.md §4a).</summary>
    public static class AimMarkerRules
    {
        public readonly struct Sides
        {
            public readonly bool Left;
            public readonly bool Right;
            /// <summary>Sapan adayı: iki etiket birlikte parlar.</summary>
            public readonly bool Sling;

            public Sides(bool left, bool right, bool sling)
            {
                Left = left;
                Right = right;
                Sling = sling;
            }

            public bool Any => Left || Right;
        }

        /// <param name="rightOverride">Sağ stick eğik: sağ kol bu hedefe değil stick yönüne atar (K2).</param>
        /// <param name="targetIsHeld">Hedef, öbür kolun zaten tuttuğu node.</param>
        public static Sides Evaluate(bool leftAttached, bool rightAttached, bool onGround, bool rightOverride,
            bool targetIsHeld, bool canSlingshot)
        {
            bool oneAttached = leftAttached ^ rightAttached;
            if (oneAttached && targetIsHeld && canSlingshot && !(leftAttached && rightOverride))
                return new Sides(true, true, true);

            // Yerde sol tetik kanca atmaz (GDD §5.1).
            bool left = !leftAttached && !(onGround && !rightAttached);
            bool right = !rightAttached && !rightOverride;
            return new Sides(left, right, false);
        }
    }
}
