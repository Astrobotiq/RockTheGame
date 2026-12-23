namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Seri zıplama (BA11): bu zıplama seri mi, hangi ayakla. Saf; oyuncu ve hayalet ortak kullanır.
    /// Yerden: önceki zıplamadan sonra yerde en çok <see cref="MaxContactSeconds"/> kalındıysa.
    /// Duvardan: önceki de duvar zıplamasıysa ve arada yere basılmadıysa.
    /// </summary>
    public struct JumpChain
    {
        /// <summary>Yerde (ya da duvara tutunarak) bundan uzun kalınca seri biter. Zıplama tamponu kadar: inişten
        /// 0,1 sn önce de 0,1 sn sonra da basmak seridir.</summary>
        public const float MaxContactSeconds = 0.1f;

        private bool _jumped, _lastWasWall, _touchedGround, _otherFoot;
        private float _contact;

        /// <summary>Zıplamalar arasındaki her karede.</summary>
        /// <param name="holding">Duvara tutunuyor (ClimbState).</param>
        public void Step(bool grounded, bool holding, float dt)
        {
            _touchedGround |= grounded;
            _contact = grounded || holding ? _contact + dt : 0f;
            if (_contact > MaxContactSeconds + 1e-4f) Break();
        }

        /// <summary>Dash, kanca, sapan, launch pad, yerçekimi dönüşü, oda geçişi, respawn: seri ve ayak sırası baştan.</summary>
        public void Break() => this = default;

        /// <returns>0: seri değil; 1: seri zıplama; 2: öbür ayakla seri zıplama.</returns>
        public int Jump(JumpKind kind, bool ducking)
        {
            bool wall = kind == JumpKind.Wall;
            // Tırmanma, hyper, wallbounce ve çömelik zıplama seriye girmez.
            if (ducking || !(wall || kind == JumpKind.Ground || kind == JumpKind.Coyote))
            {
                Break();
                return 0;
            }

            bool series = _jumped && (!wall || (_lastWasWall && !_touchedGround));
            _jumped = true;
            _lastWasWall = wall;
            _touchedGround = false;
            _contact = 0f;
            if (!series) return 0;
            _otherFoot = !_otherFoot;
            return _otherFoot ? 1 : 2;
        }
    }
}
